-- =====================================================================================
-- 17_Retiro_Codigo_Y_Copia_Proveedor.sql
-- La Central · 29/11/2026 · 054b (#127): desvincular, retiro y copia del proveedor (D-S7-25)
--
-- QUÉ HACE
-- 1. articulo_codigo_alternativo.fecha_retiro (TIMESTAMPTZ) y usuario_retiro_id (FK a
--    usuario): un código que figura en una factura de compra no se borra al desvincularlo,
--    se marca retirado (054 CA8). Los dos o ninguno (aca_retiro_coherente). La unicidad
--    (proveedor_id, codigo) del 16 queda como está: un código retirado no se vuelve a
--    vincular a otro artículo (PS-02, Santi, 29/11/2026).
-- 2. factura_compra.proveedor_razon_social y proveedor_codigo: copia del proveedor tal
--    como estaba al registrar la compra (054 CA9). Las facturas existentes se completan
--    desde proveedor. Las llena el registro de la factura (FacturaCompraRepositorio).
--    Quedan NULL-ables a propósito: los esquemas de prueba se clonan con LIKE, que no
--    copia triggers, y un NOT NULL rompería las siembras de las ramas que todavía no
--    tienen el código del 17. El historial muestra la copia y, si falta, el proveedor.
-- 3. factura_compra_detalle.codigo_proveedor: el código del proveedor con que se compró
--    la línea. Lo escribe el registro (pantalla y PDF). Con él, «el código figura en una
--    factura» (054 CA7/CA8) es exacto; las líneas de antes del 17 quedan en NULL y usan la
--    regla aproximada (una línea de ese artículo en una factura de ese proveedor).
--
-- REQUISITO
-- El script 16 aplicado (aca_vinculacion_coherente existe). Si no, se corta sin tocar nada.
--
-- CÓMO SE APLICA
-- Una transacción. Es idempotente: cada paso se salta si ya está, y la verificación del
-- final corre siempre. Lo aplica Santi, primero en lacentral_test (public), después en
-- lacentral_demo y en lacentral (con backup). Después: re-scaffold.
-- =====================================================================================

ROLLBACK;
BEGIN;

DO $aplicar$
DECLARE
    v_esquema regnamespace := current_schema()::regnamespace;
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE connamespace = v_esquema AND conname = 'aca_vinculacion_coherente') THEN
        RAISE EXCEPTION '17: falta el script 16 (aca_vinculacion_coherente). Aplicá el 16 primero.';
    END IF;

    -- 1 · Retiro del código (054 CA8)
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_schema = current_schema()
                   AND table_name = 'articulo_codigo_alternativo' AND column_name = 'fecha_retiro') THEN
        ALTER TABLE articulo_codigo_alternativo
            ADD COLUMN fecha_retiro TIMESTAMPTZ,
            ADD COLUMN usuario_retiro_id INTEGER REFERENCES usuario(id),
            ADD CONSTRAINT aca_retiro_coherente CHECK ((fecha_retiro IS NULL) = (usuario_retiro_id IS NULL));
        COMMENT ON COLUMN articulo_codigo_alternativo.fecha_retiro IS
            'Cuándo se retiró el código al desvincularlo porque figura en una factura de compra (054 CA8). NULL = vigente. Un código retirado no aparece en búsquedas, comparador, candidatos ni compras nuevas, y no se vuelve a vincular (PS-02, 29/11/2026).';
        COMMENT ON COLUMN articulo_codigo_alternativo.usuario_retiro_id IS
            'Quién retiró el código. NULL si y solo si fecha_retiro es NULL (aca_retiro_coherente).';
        RAISE NOTICE '17: fecha_retiro y usuario_retiro_id agregados.';
    END IF;

    -- 2 · Copia del proveedor en la factura (054 CA9)
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_schema = current_schema()
                   AND table_name = 'factura_compra' AND column_name = 'proveedor_razon_social') THEN
        ALTER TABLE factura_compra
            ADD COLUMN proveedor_razon_social VARCHAR(120),
            ADD COLUMN proveedor_codigo VARCHAR(20);
        COMMENT ON COLUMN factura_compra.proveedor_razon_social IS
            'Razón social del proveedor tal como estaba al registrar la compra (054 CA9, D-S7-25). La escribe el registro; las de antes del 17 se completaron con la del 29/11/2026.';
        COMMENT ON COLUMN factura_compra.proveedor_codigo IS
            'Código del proveedor tal como estaba al registrar la compra (054 CA9, D-S7-25). Lo escribe el registro.';
        RAISE NOTICE '17: proveedor_razon_social y proveedor_codigo agregados.';
    END IF;

    -- 3 · Código del proveedor por línea (054 CA7/CA8)
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_schema = current_schema()
                   AND table_name = 'factura_compra_detalle' AND column_name = 'codigo_proveedor') THEN
        ALTER TABLE factura_compra_detalle ADD COLUMN codigo_proveedor VARCHAR(60);
        COMMENT ON COLUMN factura_compra_detalle.codigo_proveedor IS
            'Código del proveedor con que se compró la línea, normalizado como en articulo_codigo_alternativo (054 CA7/CA8, 29/11/2026). NULL en las líneas de antes del 17 y en las cargadas sin código.';
        CREATE INDEX ix_fcd_codigo_proveedor ON factura_compra_detalle (codigo_proveedor) WHERE codigo_proveedor IS NOT NULL;
        RAISE NOTICE '17: factura_compra_detalle.codigo_proveedor agregado.';
    END IF;

    -- Completa las facturas sin copia (las de antes del 17). Corre siempre: solo toca las NULL.
    UPDATE factura_compra f
       SET proveedor_razon_social = coalesce(f.proveedor_razon_social, p.razon_social),
           proveedor_codigo = coalesce(f.proveedor_codigo, p.codigo)
      FROM proveedor p
     WHERE p.id = f.proveedor_id
       AND (f.proveedor_razon_social IS NULL OR f.proveedor_codigo IS NULL);
END $aplicar$;

DO $verif$
DECLARE
    v_esquema regnamespace := current_schema()::regnamespace;
BEGIN
    IF (SELECT count(*) FROM information_schema.columns WHERE table_schema = current_schema()
        AND table_name = 'articulo_codigo_alternativo' AND column_name IN ('fecha_retiro', 'usuario_retiro_id')) <> 2
       OR NOT EXISTS (SELECT 1 FROM pg_constraint WHERE connamespace = v_esquema AND conname = 'aca_retiro_coherente') THEN
        RAISE EXCEPTION '17: faltan fecha_retiro, usuario_retiro_id o aca_retiro_coherente.';
    END IF;
    IF (SELECT count(*) FROM information_schema.columns WHERE table_schema = current_schema()
        AND table_name = 'factura_compra' AND column_name IN ('proveedor_razon_social', 'proveedor_codigo')) <> 2 THEN
        RAISE EXCEPTION '17: faltan proveedor_razon_social o proveedor_codigo en factura_compra.';
    END IF;
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_schema = current_schema()
                   AND table_name = 'factura_compra_detalle' AND column_name = 'codigo_proveedor') THEN
        RAISE EXCEPTION '17: falta factura_compra_detalle.codigo_proveedor.';
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE connamespace = v_esquema AND conname = 'codigo_alt_proveedor_codigo_unico') THEN
        RAISE EXCEPTION '17: falta la unicidad del 16 (codigo_alt_proveedor_codigo_unico).';
    END IF;
    RAISE NOTICE '17: TODO OK.';
END $verif$;

COMMIT;
