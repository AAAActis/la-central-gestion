-- =====================================================================================
--  medir_comparador_demo.sql  ·  SOLO LECTURA · lacentral_demo
--  La Central · 04/12/2026 · T1 de SPEC-FIXES-AUDITORIA-2026-12-04
--
--  Mide la consulta del comparador (ComparadorRepositorio.ObtenerAsync) sobre LC-000017, que
--  está vinculado a los catálogos grandes. Es la forma de la consulta, no el texto exacto de EF:
--  el join aplica upper(trim(...)) sobre proveedor_articulo.codigo y puede recorrer los ~100.000
--  renglones de cada proveedor. Si es lento, se reporta: un índice por expresión es cambio de
--  esquema y lo decide el equipo. No escribe nada (termina en ROLLBACK).
-- =====================================================================================

BEGIN READ ONLY;

EXPLAIN (ANALYZE, BUFFERS)
SELECT pa.proveedor_id, p.razon_social, pa.codigo, pa.precio_neto,
       (SELECT sc.estado FROM scrape_corrida sc
         WHERE sc.proveedor_id = pa.proveedor_id AND sc.estado <> 'RUNNING'
         ORDER BY sc.inicio DESC LIMIT 1) = 'FAILED' AS fallo
  FROM articulo_codigo_alternativo c
  JOIN proveedor_articulo pa ON pa.proveedor_id = c.proveedor_id AND upper(btrim(pa.codigo, ' ')) = c.codigo
  JOIN proveedor p ON p.id = pa.proveedor_id
 WHERE c.articulo_id = (SELECT id FROM articulo WHERE codigo_interno = 'LC-000017')
   AND c.fecha_retiro IS NULL AND p.activo AND NOT pa.vencido;

ROLLBACK;
