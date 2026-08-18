// Los campos son los que devuelve GET /api/salud, en snake_case y con las mismas
// palabras que el dominio y la base. Ver docs/06-contratos.md.
export type SaludDelSistema = {
  base_de_datos_responde: boolean
  consultada_el: string
  esta_sano: boolean
}

export type ConsultaDeSalud =
  | { situacion: 'consultando' }
  | { situacion: 'respondio'; salud: SaludDelSistema }
  | { situacion: 'inalcanzable' }
  | { situacion: 'ilegible' }

// Los tipos se borran al ejecutar: lo que llega por la red se verifica, no se afirma.
export function esSaludDelSistema(cuerpo: unknown): cuerpo is SaludDelSistema {
  return typeof cuerpo === 'object'
    && cuerpo !== null
    && 'base_de_datos_responde' in cuerpo && typeof cuerpo.base_de_datos_responde === 'boolean'
    && 'consultada_el' in cuerpo && typeof cuerpo.consultada_el === 'string'
    && 'esta_sano' in cuerpo && typeof cuerpo.esta_sano === 'boolean'
}
