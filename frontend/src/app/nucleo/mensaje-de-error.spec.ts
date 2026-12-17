import { HttpErrorResponse } from '@angular/common/http';
import { mensajeDeError } from './api';

/** 040 · CA-003: lo que dicen las pantallas cuando la respuesta no explica nada. */
describe('mensajeDeError · sin detalle de la API', () => {
  const SIN_CONEXION = 'No hay conexión con el servidor. Probá de nuevo.';
  const SERVIDOR = 'El servidor no pudo completar la operación. Probá de nuevo.';

  for (const [status, texto] of [
    [0, SIN_CONEXION], [502, SIN_CONEXION], [503, SIN_CONEXION], [504, SIN_CONEXION],
    [500, SERVIDOR], [501, SERVIDOR], [418, 'Error 418.'],
  ] as const) {
    it(`estado ${status}: «${texto}»`, () => {
      expect(mensajeDeError(new HttpErrorResponse({ status }))).toBe(texto);
    });
  }
});
