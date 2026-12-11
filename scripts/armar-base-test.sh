#!/usr/bin/env bash
# Arma desde cero el esquema vigente en una base de PRUEBAS vacía: parte A de
# backend/db/base_completa.sql + los scripts de backend/db/rescaffold en orden.
# Lo usa la CI (.github/workflows/pruebas.yml); sirve igual en una máquina propia.
#
# Uso, desde la raíz del repo, con las variables de libpq (PGHOST, PGUSER, PGPASSWORD...):
#   PGDATABASE=la_central_test scripts/armar-base-test.sh
#
# Se saltean:
#   03 · limpia columnas que solo existían en la lacentral_test vieja (deriva); en una base limpia corta a propósito.
#   05 · crea el rol de la suite; no es esquema de public.
#   *_deshacer · reversión, no se aplica.
set -euo pipefail
cd "$(dirname "$0")/.."

: "${PGDATABASE:?Falta PGDATABASE (tiene que ser test_* o *_test).}"
# Misma regla que PostgreSqlSeguridadTests: la parte A borra el esquema public entero.
if ! [[ "$PGDATABASE" =~ ^test_ || "$PGDATABASE" =~ _test$ ]] || [[ "$PGDATABASE" =~ principal|prod ]]; then
  echo "PGDATABASE=$PGDATABASE no es una base de pruebas. No arranco." >&2
  exit 1
fi

psql_() { psql -v ON_ERROR_STOP=1 -q -X "$@"; }

# Corre psql y muestra su salida sin los NOTICE; si psql falla, corta con todo lo que dijo.
aplicar() {
  local salida
  if ! salida=$(psql_ "$@" 2>&1); then
    echo "$salida" >&2
    exit 1
  fi
  grep -vE '(NOTICE|WARNING: +there is no transaction)' <<<"$salida" || true
}

base=backend/db/base_completa.sql
# El cartel aparece también en el encabezado: vale la última línea que empieza con él.
fin=$(grep -n '^-- FIN DE LA PARTE A' "$base" | tail -1 | cut -d: -f1)
[ -n "$fin" ] || { echo "No encuentro el fin de la parte A en $base." >&2; exit 1; }
echo "· $base (parte A, líneas 1 a $fin)"
aplicar -c "$(head -n "$fin" "$base")"

for script in backend/db/rescaffold/[0-9]*.sql; do
  case "$(basename "$script")" in
    03_*|05_*|*_deshacer.sql) echo "· $script (salteado)"; continue ;;
  esac
  echo "· $script"
  aplicar -f "$script"
done

tablas=$(psql_ -At -c "SELECT count(*) FROM information_schema.tables WHERE table_schema = 'public'")
echo "Esquema armado: $tablas tablas en public."
