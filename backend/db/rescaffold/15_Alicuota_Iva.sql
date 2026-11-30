-- =====================================================================================
-- 15_Alicuota_Iva.sql
-- La Central · 30/11/2026 · 058 (#194): IVA por alícuota (D-S7-02, D-S7-27, D-S7-29)
--
-- QUÉ HACE
-- 1. articulo.alicuota_iva: la alícuota por defecto del artículo, en porcentaje (21.00,
--    10.50, o la que pase Sergio). Se propone en cada línea de compra y se puede cambiar
--    (058 CA-002, CA-003). Los artículos existentes quedan en 21 %, como hasta hoy.
-- 2. factura_compra_detalle.alicuota_iva: la alícuota de la línea, la elegida al registrar.
--    Cambiar después la del artículo no la toca (CA-008). Las líneas existentes, 21 %.
-- 3. nota_credito_compra_detalle.alicuota_iva: en una devolución, cada línea hereda la de
--    la línea de la factura (CA-005, D-S7-27). Una bonificación va siempre al 21 %
--    (D-S7-27) y no tiene líneas. Las líneas existentes, 21 %.
--
-- POR QUÉ COLUMNAS Y NO UN CATÁLOGO (D-S7-29, decisión técnica, 30/11/2026)
-- Las pruebas clonan public y abortan si public tiene una TABLA que el modelo no conoce:
-- un catálogo nuevo dejaría sin pruebas PostgreSQL a toda rama sin el re-scaffold del 15.
-- Por la misma razón las columnas admiten NULL (las siembras de esas ramas no las llenan):
-- NULL es «sin dato» y se lee como 21 %, la tasa única anterior al 15. Las alícuotas que se
-- ofrecen salen de la configuración (Iva:Alicuotas), así que una nueva no cambia código
-- (CA-001). 0 es una alícuota real (exento), distinta de NULL.
--
-- CÓMO SE APLICA
-- Una transacción. Idempotente: cada paso se salta si ya está, el completado de las filas
-- en NULL y la verificación corren siempre. Lo aplica Santi en lacentral_test (public),
-- después en lacentral_demo, y en lacentral (con backup) cuando se mergee el PR. Después:
-- re-scaffold.
-- =====================================================================================

ROLLBACK;
BEGIN;

-- Esqueleto: todavía no aplica nada.

DO $verif$
DECLARE
    v_esquema regnamespace := current_schema()::regnamespace;
BEGIN
    IF (SELECT count(*) FROM information_schema.columns WHERE table_schema = current_schema()
        AND column_name = 'alicuota_iva'
        AND table_name IN ('articulo', 'factura_compra_detalle', 'nota_credito_compra_detalle')) <> 3 THEN
        RAISE EXCEPTION '15: falta alguna columna alicuota_iva.';
    END IF;
    IF (SELECT count(*) FROM pg_constraint WHERE connamespace = v_esquema
        AND conname IN ('articulo_alicuota_iva_rango', 'fcd_alicuota_iva_rango', 'nccd_alicuota_iva_rango')) <> 3 THEN
        RAISE EXCEPTION '15: falta algún CHECK de rango de alicuota_iva.';
    END IF;
    IF EXISTS (SELECT 1 FROM articulo WHERE alicuota_iva IS NULL)
       OR EXISTS (SELECT 1 FROM factura_compra_detalle WHERE alicuota_iva IS NULL)
       OR EXISTS (SELECT 1 FROM nota_credito_compra_detalle WHERE alicuota_iva IS NULL) THEN
        RAISE EXCEPTION '15: quedaron filas sin alícuota.';
    END IF;
    RAISE NOTICE '15: TODO OK.';
END $verif$;

COMMIT;
