-- =====================================================================================
-- 19_Codigo_Original_Marca.sql
-- La Central · 13/12/2026 · C4 (D-S8-01, opción A), para la 046 (HU-UI-08).
--
-- QUÉ HACE
-- 1. articulo.codigo_original (VARCHAR(60), NULL): el código original del repuesto (el del
--    fabricante; Sergio, 19/10/2026 y D-S6-06: «se obtiene del código de barras»). Se guarda
--    normalizado como los códigos de proveedor: sin espacios en los extremos y en mayúsculas
--    (NormalizacionArticulo.Codigo). NULL = todavía no se cargó (los 2644 originales desde el
--    código de barras quedan fuera, riesgo R2).
-- 2. articulo.marca (VARCHAR(60), NULL): la marca, que distingue dos artículos con el mismo
--    original. Se guarda como se escribió, sin espacios en los extremos.
-- 3. CHECK articulo_codigo_original_no_vacio y articulo_marca_no_vacia: NULL o con texto.
--    Una cadena vacía o solo con espacios no es un dato: se guarda NULL.
--
-- QUÉ NO HACE (D-S8-01)
-- No toca el código interno (LC-xxxxxx) ni su regla, ni reabre la 011 y la 013. No hay
-- unicidad: el mismo original puede estar en dos artículos (la marca los distingue) y la
-- regla de duplicados, si hace falta, la decide el equipo. Largo 60: el de
-- articulo_codigo_alternativo.codigo; es un supuesto, revisable.
--
-- REQUISITO
-- articulo existe (base_completa). El script es idempotente.
--
-- CÓMO SE APLICA
-- Una transacción. Lo aplica Santi, primero en lacentral_test (public), después en
-- lacentral_demo y en lacentral (con backup). Después: re-scaffold.
-- =====================================================================================
ROLLBACK;
BEGIN;

DO $aplicar$
DECLARE
    v_esquema regnamespace := current_schema()::regnamespace;
BEGIN
    IF NOT EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = current_schema()
                   AND table_name = 'articulo') THEN
        RAISE EXCEPTION '19: falta la tabla articulo.';
    END IF;

    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_schema = current_schema()
                   AND table_name = 'articulo' AND column_name = 'codigo_original') THEN
        ALTER TABLE articulo ADD COLUMN codigo_original VARCHAR(60);
        COMMENT ON COLUMN articulo.codigo_original IS
            'Código original del repuesto (C4, D-S8-01, 12/12/2026). Normalizado: sin espacios en los extremos y en mayúsculas. NULL = no cargado. Sin unicidad: la marca distingue dos artículos con el mismo original.';
        RAISE NOTICE '19: articulo.codigo_original agregada.';
    END IF;

    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_schema = current_schema()
                   AND table_name = 'articulo' AND column_name = 'marca') THEN
        ALTER TABLE articulo ADD COLUMN marca VARCHAR(60);
        COMMENT ON COLUMN articulo.marca IS
            'Marca del repuesto (C4, D-S8-01, 12/12/2026), como se escribió, sin espacios en los extremos. NULL = no cargada.';
        RAISE NOTICE '19: articulo.marca agregada.';
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE connamespace = v_esquema
                   AND conname = 'articulo_codigo_original_no_vacio') THEN
        ALTER TABLE articulo
            ADD CONSTRAINT articulo_codigo_original_no_vacio CHECK (codigo_original IS NULL OR btrim(codigo_original) <> '');
        RAISE NOTICE '19: CHECK articulo_codigo_original_no_vacio agregado.';
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE connamespace = v_esquema
                   AND conname = 'articulo_marca_no_vacia') THEN
        ALTER TABLE articulo
            ADD CONSTRAINT articulo_marca_no_vacia CHECK (marca IS NULL OR btrim(marca) <> '');
        RAISE NOTICE '19: CHECK articulo_marca_no_vacia agregado.';
    END IF;
END $aplicar$;

DO $verif$
DECLARE
    v_esquema regnamespace := current_schema()::regnamespace;
BEGIN
    IF (SELECT count(*) FROM information_schema.columns WHERE table_schema = current_schema()
        AND table_name = 'articulo' AND column_name IN ('codigo_original', 'marca')
        AND data_type = 'character varying' AND character_maximum_length = 60 AND is_nullable = 'YES') <> 2 THEN
        RAISE EXCEPTION '19: faltan articulo.codigo_original y articulo.marca VARCHAR(60) NULL.';
    END IF;
    -- Por la regla, no solo por el nombre: un CHECK con el mismo nombre y otra regla no pasa.
    IF (SELECT count(*) FROM pg_constraint WHERE connamespace = v_esquema AND contype = 'c'
        AND ((conname = 'articulo_codigo_original_no_vacio' AND pg_get_constraintdef(oid) =
                'CHECK (((codigo_original IS NULL) OR (btrim((codigo_original)::text) <> ''''::text)))')
          OR (conname = 'articulo_marca_no_vacia' AND pg_get_constraintdef(oid) =
                'CHECK (((marca IS NULL) OR (btrim((marca)::text) <> ''''::text)))'))) <> 2 THEN
        RAISE EXCEPTION '19: faltan los CHECK de texto no vacío.';
    END IF;
    RAISE NOTICE '19: TODO OK.';
END $verif$;

COMMIT;
