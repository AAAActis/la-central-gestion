-- =====================================================================================
--  sembrar_comparador_demo.sql  ·  SOLO lacentral_demo (nunca lacentral ni lacentral_test)
--  La Central · 04/12/2026 · T1 de SPEC-FIXES-AUDITORIA-2026-12-04
--
--  QUÉ HACE
--    Carga filas de catálogo inventadas para los proveedores DEMO-01 a DEMO-05 (los de
--    sembrar_demo.cs), así el comparador tiene qué mostrar para los artículos sembrados:
--      - una corrida SUCCESS por proveedor, con su historial (cantidad_items = historial);
--      - una fila de proveedor_articulo por cada código vigente de DEMO-01 a 05, salvo los
--        del «Sensor de oxígeno (sonda lambda)», los de LC-000017 y los de cualquier
--        artículo que ya tenga vinculada una fila de un catálogo real (n8n);
--      - los casos de la tabla del spec (ver el NOTICE del final);
--      - url_referencia https://example.com/… en DEMO-01 a 04 si está NULL.
--    No toca proveedores que scrapea n8n: su próximo cierre de corrida marcaría vencidas
--    las filas mockeadas.
--
--  CÓMO SE APLICA
--    Lo aplica Javi o Santi con el rol dueño, DESPUÉS de sembrar_demo.cs y con los scripts
--    12, 15, 16 y 17 aplicados. La app necesita SELECT en proveedor_articulo y
--    scrape_corrida (ver README, sección 5). Una transacción, idempotente: la segunda
--    corrida no inserta ni cambia nada. Se corta sin cambiar nada si la base no es
--    lacentral_demo, si falta un proveedor, un artículo o admin.demo, o si algún caso no
--    queda como corresponde.
-- =====================================================================================

ROLLBACK;

BEGIN;

DO $guarda$
BEGIN
    IF current_database() <> 'lacentral_demo' THEN
        RAISE EXCEPTION 'sembrar_comparador_demo: solo corre en lacentral_demo (esta es %).', current_database();
    END IF;
END $guarda$;

-- Factor distinto por proveedor sobre el costo del artículo: netos distintos entre proveedores.
CREATE TEMP TABLE cmp_proveedor (codigo text PRIMARY KEY, factor numeric NOT NULL, id int, corrida_id int) ON COMMIT DROP;
INSERT INTO cmp_proveedor (codigo, factor) VALUES
    ('DEMO-01', 1.02), ('DEMO-02', 0.97), ('DEMO-03', 1.05), ('DEMO-04', 0.99), ('DEMO-05', 1.08);
UPDATE cmp_proveedor c SET id = p.id FROM proveedor p WHERE p.codigo = c.codigo AND p.activo;

CREATE TEMP TABLE cmp_caso (clave text PRIMARY KEY, nombre text NOT NULL, caso text NOT NULL, id int, codigo_interno text) ON COMMIT DROP;
INSERT INTO cmp_caso (clave, nombre, caso) VALUES
    ('combustible', 'Filtro de combustible diésel en línea',    '030 CA-002 / 032: DEMO-02 a 05 con netos distintos y estados HAY, NO_HAY, A_CONFIRMAR y sin informar; orden por neto, diferencia, último comprado'),
    ('aire',        'Filtro de aire panel rectangular',         '032 CA-004: DEMO-05 sin precio bonificado, va al final'),
    ('bujia',       'Bujía de encendido níquel (juego x4)',     'D-S7-10: la fila de DEMO-02 está vencida y es la más barata; no aparece'),
    ('habitaculo',  'Filtro de habitáculo con carbón activado', '054 CA4: dos códigos de DEMO-04 con otra marca y otro stock; stock del proveedor = el máximo'),
    ('pastillas',   'Pastillas de freno delanteras',            'D-S7-25: código extra de DEMO-02 retirado, con fila barata; no aparece'),
    ('sensor',      'Sensor de oxígeno (sonda lambda)',         '030 CA-004: sin filas de catálogo, «Sin proveedores»');
UPDATE cmp_caso k SET id = a.id, codigo_interno = a.codigo_interno FROM articulo a WHERE a.nombre = k.nombre;

DO $buscar$
DECLARE
    v_texto text;
BEGIN
    SELECT string_agg(codigo, ', ') INTO v_texto FROM cmp_proveedor WHERE id IS NULL;
    IF v_texto IS NOT NULL THEN
        RAISE EXCEPTION 'sembrar_comparador_demo: no hay proveedor activo con código %. Falta sembrar_demo.cs.', v_texto;
    END IF;
    SELECT string_agg(k.nombre, ', ') INTO v_texto FROM cmp_caso k
     WHERE (SELECT count(*) FROM articulo a WHERE a.nombre = k.nombre) <> 1;
    IF v_texto IS NOT NULL THEN
        RAISE EXCEPTION 'sembrar_comparador_demo: cada artículo tiene que existir una sola vez por nombre: %.', v_texto;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM usuario WHERE nombre_usuario = 'admin.demo') THEN
        RAISE EXCEPTION 'sembrar_comparador_demo: falta el usuario admin.demo.';
    END IF;
END $buscar$;

-- Excluidos: el sensor, LC-000017 y todo artículo con una fila de un catálogo real vinculada.
-- Mismo cruce que el comparador (ComparadorRepositorio): upper(trim) del código del catálogo.
CREATE TEMP TABLE cmp_excluido ON COMMIT DROP AS
SELECT a.id FROM articulo a
 WHERE a.nombre = 'Sensor de oxígeno (sonda lambda)'
    OR a.codigo_interno = 'LC-000017'
    OR EXISTS (SELECT 1 FROM articulo_codigo_alternativo c
                 JOIN proveedor_articulo pa ON pa.proveedor_id = c.proveedor_id AND upper(btrim(pa.codigo, ' ')) = c.codigo
                WHERE c.articulo_id = a.id
                  AND c.proveedor_id NOT IN (SELECT id FROM cmp_proveedor));

DO $exclusiones$
DECLARE
    v_texto text;
BEGIN
    IF EXISTS (SELECT 1 FROM articulo_codigo_alternativo c
                 JOIN proveedor_articulo pa ON pa.proveedor_id = c.proveedor_id AND upper(btrim(pa.codigo, ' ')) = c.codigo
                 JOIN cmp_caso k ON k.id = c.articulo_id AND k.clave = 'sensor') THEN
        RAISE EXCEPTION 'sembrar_comparador_demo: alguien vinculó el sensor de oxígeno a un catálogo; el caso «Sin proveedores» no se puede armar.';
    END IF;
    SELECT string_agg(k.nombre, ', ') INTO v_texto FROM cmp_caso k
     WHERE k.clave <> 'sensor' AND k.id IN (SELECT id FROM cmp_excluido);
    IF v_texto IS NOT NULL THEN
        RAISE EXCEPTION 'sembrar_comparador_demo: % ya tiene vinculada una fila de un catálogo real; su caso no se puede armar.', v_texto;
    END IF;
END $exclusiones$;

-- Códigos extra, derivados del código que sembró sembrar_demo.cs (el primero por id).
CREATE TEMP TABLE cmp_extra (clave text PRIMARY KEY, articulo_id int, proveedor_id int, codigo text) ON COMMIT DROP;
INSERT INTO cmp_extra (clave, articulo_id, proveedor_id, codigo)
SELECT x.clave, k.id, p.id,
       (SELECT c.codigo FROM articulo_codigo_alternativo c
         WHERE c.articulo_id = k.id AND c.proveedor_id = p.id ORDER BY c.id LIMIT 1) || x.sufijo
  FROM (VALUES ('habitaculo', 'DEMO-04', '-2'), ('pastillas', 'DEMO-02', '-R')) AS x (clave, proveedor, sufijo)
  JOIN cmp_caso k ON k.clave = x.clave
  JOIN cmp_proveedor p ON p.codigo = x.proveedor;

DO $extra$
BEGIN
    IF EXISTS (SELECT 1 FROM cmp_extra WHERE codigo IS NULL) THEN
        RAISE EXCEPTION 'sembrar_comparador_demo: el habitáculo no tiene código en DEMO-04 o las pastillas delanteras no lo tienen en DEMO-02.';
    END IF;
END $extra$;

-- Segundo código vigente del habitáculo en DEMO-04, y código retirado de las pastillas en DEMO-02.
INSERT INTO articulo_codigo_alternativo (articulo_id, proveedor_id, codigo, usuario_id, fecha_vinculacion, fecha_retiro, usuario_retiro_id)
SELECT e.articulo_id, e.proveedor_id, e.codigo, u.id, now() - interval '5 days',
       CASE WHEN e.clave = 'pastillas' THEN now() - interval '4 days' END,
       CASE WHEN e.clave = 'pastillas' THEN u.id END
  FROM cmp_extra e
 CROSS JOIN (SELECT id FROM usuario WHERE nombre_usuario = 'admin.demo') u
 WHERE NOT EXISTS (SELECT 1 FROM articulo_codigo_alternativo c
                    WHERE c.proveedor_id = e.proveedor_id AND c.codigo = e.codigo);

-- Corridas. La marca en ejecucion_n8n las identifica en la segunda corrida del script.
DO $corridas$
DECLARE
    r       record;
    v_id    int;
    v_inicio timestamptz;
BEGIN
    FOR r IN SELECT codigo, id FROM cmp_proveedor LOOP
        SELECT id, inicio INTO v_id, v_inicio FROM scrape_corrida
         WHERE proveedor_id = r.id AND ejecucion_n8n = 'demo-comparador';
        IF v_id IS NULL THEN
            v_inicio := date_trunc('minute', now()) - interval '3 days';
            -- cantidad_items se ajusta al historial más abajo.
            INSERT INTO scrape_corrida (proveedor_id, estado, inicio, fin, cantidad_items, ejecucion_n8n)
            VALUES (r.id, 'SUCCESS', v_inicio, v_inicio + interval '4 minutes', 0, 'demo-comparador')
            RETURNING id INTO v_id;
        END IF;
        UPDATE cmp_proveedor SET corrida_id = v_id WHERE id = r.id;

        IF r.codigo = 'DEMO-03' AND NOT EXISTS (SELECT 1 FROM scrape_corrida
                                                 WHERE proveedor_id = r.id AND ejecucion_n8n = 'demo-comparador-falla') THEN
            INSERT INTO scrape_corrida (proveedor_id, estado, inicio, fin, cantidad_items, ejecucion_n8n, mensaje_error)
            VALUES (r.id, 'FAILED', v_inicio + interval '1 day', v_inicio + interval '1 day 1 minute', 0,
                    'demo-comparador-falla', 'Corrida simulada (demo): el sitio del proveedor no respondió.');
        END IF;
        -- A lo sumo una RUNNING por proveedor (ux_scrape_corrida_en_curso).
        IF r.codigo = 'DEMO-04' AND NOT EXISTS (SELECT 1 FROM scrape_corrida
                                                 WHERE proveedor_id = r.id AND estado = 'RUNNING') THEN
            INSERT INTO scrape_corrida (proveedor_id, estado, inicio, ejecucion_n8n)
            VALUES (r.id, 'RUNNING', v_inicio + interval '1 day', 'demo-comparador-en-curso');
        END IF;
    END LOOP;
END $corridas$;

-- Filas de catálogo: copia del código vigente tal cual, más el código retirado de las pastillas.
INSERT INTO proveedor_articulo (proveedor_id, codigo, nombre, marca, precio_neto, precio_lista,
                                estado_stock, stock, ultima_lectura, fecha_origen, vencido, ultima_corrida_id)
SELECT c.proveedor_id, c.codigo, a.nombre || ' (demo)',
       CASE WHEN e.clave = 'habitaculo' THEN 'Marca Alternativa (demo)'
            ELSE 'Marca ' || right(p.codigo, 2) || ' (demo)' END,
       CASE WHEN k.clave = 'aire' AND p.codigo = 'DEMO-05' THEN NULL
            WHEN k.clave = 'bujia' AND p.codigo = 'DEMO-02' THEN round(b.base * 0.80, 2)
            WHEN e.clave = 'pastillas' THEN round(b.base * 0.50, 2)
            WHEN e.clave = 'habitaculo' THEN round(b.base * p.factor * 1.03, 2)
            ELSE round(b.base * p.factor, 2) END,
       round(b.base * p.factor * 1.40, 2),
       CASE WHEN k.clave = 'combustible' THEN
                CASE p.codigo WHEN 'DEMO-03' THEN 'NO_HAY' WHEN 'DEMO-04' THEN 'A_CONFIRMAR'
                              WHEN 'DEMO-05' THEN NULL ELSE 'HAY' END
            ELSE 'HAY' END,
       CASE WHEN k.clave = 'habitaculo' AND p.codigo = 'DEMO-04' THEN
                CASE WHEN e.clave = 'habitaculo' THEN 7 ELSE 4 END END,
       sc.fin, sc.fin,
       COALESCE(k.clave = 'bujia' AND p.codigo = 'DEMO-02', false),
       p.corrida_id
  FROM articulo_codigo_alternativo c
  JOIN articulo a ON a.id = c.articulo_id
  JOIN cmp_proveedor p ON p.id = c.proveedor_id
  JOIN scrape_corrida sc ON sc.id = p.corrida_id
  LEFT JOIN cmp_caso k ON k.id = a.id
  LEFT JOIN cmp_extra e ON e.proveedor_id = c.proveedor_id AND e.codigo = c.codigo
 CROSS JOIN LATERAL (SELECT COALESCE(a.precio_costo, 10000) AS base) b
 WHERE (c.fecha_retiro IS NULL OR e.clave = 'pastillas')
   AND a.id NOT IN (SELECT id FROM cmp_excluido)
ON CONFLICT (proveedor_id, codigo) DO NOTHING;

-- Historial de la corrida: lo que vino en ella (la fila vencida no vino).
INSERT INTO proveedor_articulo_historial (proveedor_articulo_id, corrida_id, proveedor_id,
                                          precio_neto, precio_lista, estado_stock, stock, fecha_lectura)
SELECT pa.id, p.corrida_id, pa.proveedor_id, pa.precio_neto, pa.precio_lista, pa.estado_stock, pa.stock, pa.ultima_lectura
  FROM proveedor_articulo pa
  JOIN cmp_proveedor p ON p.id = pa.proveedor_id AND p.corrida_id = pa.ultima_corrida_id
 WHERE NOT pa.vencido
ON CONFLICT (proveedor_articulo_id, corrida_id) DO NOTHING;

UPDATE scrape_corrida sc
   SET cantidad_items = h.cantidad
  FROM (SELECT p.corrida_id, count(pah.proveedor_articulo_id)::int AS cantidad
          FROM cmp_proveedor p
          LEFT JOIN proveedor_articulo_historial pah ON pah.corrida_id = p.corrida_id
         GROUP BY p.corrida_id) h
 WHERE sc.id = h.corrida_id AND sc.cantidad_items IS DISTINCT FROM h.cantidad;

UPDATE proveedor
   SET url_referencia = 'https://example.com/' || lower(codigo)
 WHERE codigo IN ('DEMO-01', 'DEMO-02', 'DEMO-03', 'DEMO-04') AND url_referencia IS NULL;

-- Lo que ve el comparador (ComparadorRepositorio.ObtenerAsync): código vigente, proveedor activo, fila no vencida.
CREATE TEMP VIEW cmp_visible AS
SELECT c.articulo_id, pa.proveedor_id, pa.codigo, pa.precio_neto, pa.estado_stock, pa.stock, pa.marca
  FROM articulo_codigo_alternativo c
  JOIN proveedor_articulo pa ON pa.proveedor_id = c.proveedor_id AND upper(btrim(pa.codigo, ' ')) = c.codigo
  JOIN proveedor p ON p.id = pa.proveedor_id
 WHERE c.fecha_retiro IS NULL AND p.activo AND NOT pa.vencido;

DO $verif$
DECLARE
    v_id   int;
    v_prov int;
    v_n    int;
    r      record;
BEGIN
    -- Combustible: DEMO-02 a 05, cuatro netos distintos y los cuatro estados.
    SELECT id INTO v_id FROM cmp_caso WHERE clave = 'combustible';
    IF (SELECT count(DISTINCT v.precio_neto) FROM cmp_visible v JOIN cmp_proveedor p ON p.id = v.proveedor_id
         WHERE v.articulo_id = v_id AND p.codigo IN ('DEMO-02', 'DEMO-03', 'DEMO-04', 'DEMO-05')) <> 4
       OR (SELECT count(DISTINCT COALESCE(v.estado_stock, 'SIN')) FROM cmp_visible v WHERE v.articulo_id = v_id) <> 4 THEN
        RAISE EXCEPTION 'sembrar_comparador_demo: el filtro de combustible no quedó con cuatro netos y cuatro estados distintos.';
    END IF;
    IF NOT EXISTS (SELECT 1 FROM articulo a JOIN cmp_proveedor p ON p.id = a.ultimo_proveedor_id
                    WHERE a.id = v_id AND p.codigo IN ('DEMO-02', 'DEMO-03', 'DEMO-04', 'DEMO-05')) THEN
        -- No corta: depende de las compras cargadas en la demo, no de este script.
        RAISE WARNING 'sembrar_comparador_demo: el último proveedor del filtro de combustible no es uno de DEMO-02 a 05; «Último comprado» no se va a ver.';
    END IF;

    -- Aire: la fila de DEMO-05 sin neto.
    SELECT id INTO v_id FROM cmp_caso WHERE clave = 'aire';
    IF NOT EXISTS (SELECT 1 FROM cmp_visible v JOIN cmp_proveedor p ON p.id = v.proveedor_id
                    WHERE v.articulo_id = v_id AND p.codigo = 'DEMO-05' AND v.precio_neto IS NULL) THEN
        RAISE EXCEPTION 'sembrar_comparador_demo: el filtro de aire no tiene la fila de DEMO-05 sin neto.';
    END IF;

    -- Bujía: DEMO-02 vencida, más barata que todo lo visible, y fuera del comparador.
    SELECT id INTO v_id FROM cmp_caso WHERE clave = 'bujia';
    SELECT id INTO v_prov FROM cmp_proveedor WHERE codigo = 'DEMO-02';
    IF EXISTS (SELECT 1 FROM cmp_visible WHERE articulo_id = v_id AND proveedor_id = v_prov)
       OR NOT EXISTS (SELECT 1 FROM articulo_codigo_alternativo c
                        JOIN proveedor_articulo pa ON pa.proveedor_id = c.proveedor_id AND pa.codigo = c.codigo
                       WHERE c.articulo_id = v_id AND c.proveedor_id = v_prov AND pa.vencido
                         AND pa.precio_neto < (SELECT min(precio_neto) FROM cmp_visible WHERE articulo_id = v_id)) THEN
        RAISE EXCEPTION 'sembrar_comparador_demo: la bujía no tiene la fila vencida más barata de DEMO-02, o se ve en el comparador.';
    END IF;

    -- Habitáculo: dos filas visibles de DEMO-04 con otra marca y otro stock.
    SELECT id INTO v_id FROM cmp_caso WHERE clave = 'habitaculo';
    SELECT id INTO v_prov FROM cmp_proveedor WHERE codigo = 'DEMO-04';
    IF (SELECT count(*) FROM cmp_visible WHERE articulo_id = v_id AND proveedor_id = v_prov) <> 2
       OR (SELECT count(DISTINCT marca) FROM cmp_visible WHERE articulo_id = v_id AND proveedor_id = v_prov) <> 2
       OR (SELECT count(DISTINCT stock) FROM cmp_visible WHERE articulo_id = v_id AND proveedor_id = v_prov) <> 2 THEN
        RAISE EXCEPTION 'sembrar_comparador_demo: el habitáculo no tiene dos filas de DEMO-04 con marcas y stocks distintos.';
    END IF;

    -- Pastillas: el código retirado tiene fila barata y no se ve.
    SELECT id INTO v_id FROM cmp_caso WHERE clave = 'pastillas';
    IF NOT EXISTS (SELECT 1 FROM cmp_extra e
                     JOIN articulo_codigo_alternativo c ON c.proveedor_id = e.proveedor_id AND c.codigo = e.codigo
                     JOIN proveedor_articulo pa ON pa.proveedor_id = e.proveedor_id AND pa.codigo = e.codigo
                    WHERE e.clave = 'pastillas' AND c.fecha_retiro IS NOT NULL
                      AND c.usuario_retiro_id = (SELECT id FROM usuario WHERE nombre_usuario = 'admin.demo')
                      AND pa.precio_neto < (SELECT min(precio_neto) FROM cmp_visible WHERE articulo_id = v_id))
       OR EXISTS (SELECT 1 FROM cmp_visible v JOIN cmp_extra e ON e.clave = 'pastillas' AND e.codigo = v.codigo
                   WHERE v.articulo_id = v_id) THEN
        RAISE EXCEPTION 'sembrar_comparador_demo: las pastillas no tienen el código retirado con fila barata, o se ve en el comparador.';
    END IF;

    -- Sensor y LC-000017: ninguna fila de DEMO-01 a 05.
    IF EXISTS (SELECT 1 FROM articulo a
                 JOIN articulo_codigo_alternativo c ON c.articulo_id = a.id
                 JOIN proveedor_articulo pa ON pa.proveedor_id = c.proveedor_id AND upper(btrim(pa.codigo, ' ')) = c.codigo
                WHERE (a.codigo_interno = 'LC-000017' OR a.nombre = 'Sensor de oxígeno (sonda lambda)')
                  AND pa.proveedor_id IN (SELECT id FROM cmp_proveedor)) THEN
        RAISE EXCEPTION 'sembrar_comparador_demo: LC-000017 o el sensor de oxígeno quedaron con filas de DEMO-0x.';
    END IF;
    SELECT id INTO v_id FROM cmp_caso WHERE clave = 'sensor';
    IF EXISTS (SELECT 1 FROM cmp_visible WHERE articulo_id = v_id) THEN
        RAISE EXCEPTION 'sembrar_comparador_demo: el sensor de oxígeno tiene filas en el comparador.';
    END IF;

    -- Corridas: DEMO-03 con la última cerrada en FAILED; DEMO-04 con una RUNNING y la última cerrada en SUCCESS.
    FOR r IN SELECT codigo, id FROM cmp_proveedor LOOP
        IF (SELECT estado FROM scrape_corrida WHERE proveedor_id = r.id AND estado <> 'RUNNING'
             ORDER BY inicio DESC LIMIT 1) IS DISTINCT FROM (CASE WHEN r.codigo = 'DEMO-03' THEN 'FAILED' ELSE 'SUCCESS' END) THEN
            RAISE EXCEPTION 'sembrar_comparador_demo: la última corrida cerrada de % no es la esperada.', r.codigo;
        END IF;
    END LOOP;
    IF NOT EXISTS (SELECT 1 FROM scrape_corrida sc JOIN cmp_proveedor p ON p.id = sc.proveedor_id
                    WHERE p.codigo = 'DEMO-04' AND sc.estado = 'RUNNING'
                      AND sc.inicio > (SELECT inicio FROM scrape_corrida WHERE id = p.corrida_id)) THEN
        RAISE EXCEPTION 'sembrar_comparador_demo: DEMO-04 no tiene una corrida RUNNING posterior a la SUCCESS.';
    END IF;
    IF EXISTS (SELECT 1 FROM cmp_proveedor p JOIN scrape_corrida sc ON sc.id = p.corrida_id
                WHERE sc.cantidad_items <> (SELECT count(*) FROM proveedor_articulo_historial h WHERE h.corrida_id = sc.id)) THEN
        RAISE EXCEPTION 'sembrar_comparador_demo: cantidad_items de alguna corrida no coincide con su historial.';
    END IF;

    -- URL: DEMO-01 a 04 con URL, DEMO-05 sin.
    IF EXISTS (SELECT 1 FROM proveedor WHERE codigo IN ('DEMO-01', 'DEMO-02', 'DEMO-03', 'DEMO-04') AND url_referencia IS NULL)
       OR EXISTS (SELECT 1 FROM proveedor WHERE codigo = 'DEMO-05' AND url_referencia IS NOT NULL) THEN
        RAISE EXCEPTION 'sembrar_comparador_demo: DEMO-01 a 04 tienen que tener URL y DEMO-05 no.';
    END IF;

    SELECT count(*) INTO v_n FROM proveedor_articulo WHERE proveedor_id IN (SELECT id FROM cmp_proveedor);
    RAISE NOTICE 'sembrar_comparador_demo: TODO OK. % filas de catálogo en DEMO-01 a 05.', v_n;
    FOR r IN SELECT nombre, codigo_interno, caso FROM cmp_caso ORDER BY clave LOOP
        RAISE NOTICE '  % · % · %', r.codigo_interno, r.nombre, r.caso;
    END LOOP;
    RAISE NOTICE '  DEMO-03 (todas sus filas) · 050 CA-003: última corrida FAILED, «Falló la última consulta: precio del dd/mm/aaaa»';
    RAISE NOTICE '  DEMO-04 (todas sus filas) · 050 CA-003: corrida RUNNING posterior a la SUCCESS, sin aviso de falla';
    RAISE NOTICE '  DEMO-01 a 04 con «Abrir sitio» (https://example.com/…); DEMO-05 sin URL · 034';
END $verif$;

DROP VIEW cmp_visible;

COMMIT;
