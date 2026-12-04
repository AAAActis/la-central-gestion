# fix: la URL de referencia del proveedor solo admite http y https (F6)

Base: `develop`. Spec: `SPEC-FIXES-AUDITORIA-2026-12-04.md`, F6 (BAJO), segundo punto.

## CA
- Alta y modificación de proveedor rechazan con `Invalido` una URI absoluta que no sea http/https (`javascript:`, `file:`, `ftp:`). Angular ya la neutralizaba en el `href`; ahora la API tampoco la guarda.
- http y https (también en mayúsculas) siguen pasando; vacía sigue siendo válida.
- Rojo: `c6234e3` (6 unitarias de los casos de uso). Arreglo: `01d6dff` (`Proveedor.EsUrlReferenciaValida`).

## Pruebas
- Filtradas: `Base!=PostgreSQL&Proveedor` 144/144. Suite completa: pendiente (Arch offline).

## Fuera de alcance
- Las URLs ya guardadas no se revisan ni se corrigen.
