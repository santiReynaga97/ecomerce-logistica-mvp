import { esSaludDelSistema, type ConsultaDeSalud } from './SaludDelSistema'

export const rutaDeLaSalud = '/api/salud'

// Devuelve undefined cuando la consulta fue cancelada: no hay nada nuevo que mostrar
// y la respuesta que venía en camino ya no le interesa a nadie.
export async function leerSaludDelSistema(
  cancelacion: AbortSignal,
): Promise<ConsultaDeSalud | undefined> {
  try {
    // 503 es una respuesta esperada del contrato, no un error de red, y por eso
    // no se mira respuesta.ok: el cuerpo trae el detalle en los dos casos.
    const respuesta = await fetch(rutaDeLaSalud, { signal: cancelacion })
    const cuerpo: unknown = await respuesta.json()

    return esSaludDelSistema(cuerpo)
      ? { situacion: 'respondio', salud: cuerpo }
      : { situacion: 'ilegible' }
  } catch {
    return cancelacion.aborted ? undefined : { situacion: 'inalcanzable' }
  }
}
