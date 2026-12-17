import { HttpErrorResponse } from '@angular/common/http';
import { DATO_ILEGIBLE, mensajeDeError } from '../../nucleo/api';
import { CampoFormulario } from './formulario';

export interface ErroresServidor {
  porCampo: Record<string, string>;
  general: string | null;
}

/**
 * Reparte una respuesta de error de la API entre los campos y el mensaje general: los `errors`
 * de un 400 de validación van a su campo por el nombre de la propiedad; el `detail` de un
 * ProblemDetails, al general. No interpreta el texto de ningún mensaje.
 */
export function erroresDelServidor(error: unknown, campos: readonly CampoFormulario[]): ErroresServidor {
  const errores = error instanceof HttpErrorResponse ? (error.error?.errors as Record<string, string[]> | undefined) : undefined;
  if (!errores) return { porCampo: {}, general: mensajeDeError(error) };

  // Con un dato ilegible, ASP.NET suma «The <parámetro> field is required.»: tampoco es para el usuario.
  const ilegible = Object.keys(errores).some(c => c.startsWith('$'));
  const porCampo: Record<string, string> = {};
  const sueltos: string[] = [];
  for (const [clave, recibidos] of Object.entries(errores)) {
    // "CodigosProveedor[0].Codigo" o "$.nombre": cuenta la propiedad raíz, sin distinguir mayúsculas.
    const raiz = clave.replace(/^\$\./, '').split(/[.[]/)[0].toLowerCase();
    const campo = campos.find(c => c.nombre.toLowerCase() === raiz);
    // «$…» es la lectura del JSON: su texto es técnico y en inglés (HU-UI-13 CA-001).
    const mensajes = clave.startsWith('$') ? [DATO_ILEGIBLE] : recibidos;
    if (campo) porCampo[campo.nombre] = [porCampo[campo.nombre], ...mensajes].filter(Boolean).join(' ');
    else sueltos.push(...(ilegible ? [DATO_ILEGIBLE] : mensajes));
  }
  return { porCampo, general: sueltos.length ? [...new Set(sueltos)].join(' ') : null };
}
