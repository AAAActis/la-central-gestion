-- =====================================================================================
-- 18_Url_Producto_Catalogo.sql
-- La Central · 11/12/2026 · 034 v1.1 (CA-004, D-S7-34): «Abrir sitio» lleva a la ficha
-- del artículo en el portal del proveedor, no a la portada.
--
-- QUÉ HACE
-- 1. proveedor_articulo.url_producto (VARCHAR(1000), NULL): la URL del artículo en el
--    sitio del proveedor, tal como la trae el scrape. La escribe n8n con la sentencia b)
--    de docs/sprint07/CONTRATO-N8N.md ($20). NULL = el scrape no la informó; el
--    comparador cae a proveedor.url_referencia.
-- 2. CHECK proveedor_articulo_url_producto_http: NULL o http/https (sin distinguir
--    mayúsculas), igual que F6 con url_referencia. b) ya guarda NULL lo que no es
--    http/https; esta restricción es la última barrera para un INSERT escrito a mano.
--
-- PERMISOS
-- lacentral_n8n tiene INSERT y UPDATE sobre toda la tabla (script 12): no hace falta
-- otro GRANT para la columna nueva.
--
-- REQUISITO
-- El script 12 aplicado (proveedor_articulo existe). Si no, se corta sin tocar nada.
--
-- CÓMO SE APLICA
-- Una transacción. Es idempotente: el paso se salta si ya está, y la verificación del
-- final corre siempre. Lo aplica Santi, primero en lacentral_test (public), después en
-- lacentral_demo y en lacentral (con backup). Después: re-scaffold. Los workflows de n8n
-- que sigan con la b) de 19 parámetros funcionan igual y no tocan la columna.
-- =====================================================================================
ROLLBACK;
BEGIN;

DO $aplicar$
DECLARE
    v_esquema regnamespace := current_schema()::regnamespace;
BEGIN
    IF NOT EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = current_schema()
                   AND table_name = 'proveedor_articulo') THEN
        RAISE EXCEPTION '18: falta proveedor_articulo (script 12). Aplicá el 12 primero.';
    END IF;

    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_schema = current_schema()
                   AND table_name = 'proveedor_articulo' AND column_name = 'url_producto') THEN
        ALTER TABLE proveedor_articulo ADD COLUMN url_producto VARCHAR(1000);
        COMMENT ON COLUMN proveedor_articulo.url_producto IS
            'URL del artículo en el sitio del proveedor, como la trae el scrape (034 CA-004, D-S7-34, 11/12/2026). La escribe n8n con b) ($20). NULL = no informada: el comparador usa proveedor.url_referencia. Solo http/https (proveedor_articulo_url_producto_http).';
        RAISE NOTICE '18: proveedor_articulo.url_producto agregada.';
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE connamespace = v_esquema
                   AND conname = 'proveedor_articulo_url_producto_http') THEN
        ALTER TABLE proveedor_articulo
            ADD CONSTRAINT proveedor_articulo_url_producto_http CHECK (url_producto IS NULL OR url_producto ~* '^https?://');
        RAISE NOTICE '18: CHECK proveedor_articulo_url_producto_http agregado.';
    END IF;
END $aplicar$;

DO $verif$
DECLARE
    v_esquema regnamespace := current_schema()::regnamespace;
BEGIN
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_schema = current_schema()
                   AND table_name = 'proveedor_articulo' AND column_name = 'url_producto'
                   AND data_type = 'character varying' AND character_maximum_length = 1000 AND is_nullable = 'YES') THEN
        RAISE EXCEPTION '18: falta proveedor_articulo.url_producto VARCHAR(1000) NULL.';
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE connamespace = v_esquema
                   AND conname = 'proveedor_articulo_url_producto_http' AND contype = 'c'
                   -- La regla exacta, como la imprime PostgreSQL: otro CHECK con el mismo nombre no pasa.
                   AND pg_get_constraintdef(oid) = 'CHECK (((url_producto IS NULL) OR ((url_producto)::text ~* ''^https?://''::text)))') THEN
        RAISE EXCEPTION '18: falta el CHECK proveedor_articulo_url_producto_http.';
    END IF;
    RAISE NOTICE '18: TODO OK.';
END $verif$;

COMMIT;
