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
