import { useEffect, useState } from 'react'
import type { ConsultaDeSalud, SaludDelSistema } from './SaludDelSistema'

const cadaCuantoSeRefresca = 15_000

export function useSaludDelSistema(): ConsultaDeSalud {
  const [consulta, setConsulta] = useState<ConsultaDeSalud>({ situacion: 'consultando' })

  useEffect(() => {
    let sigueMontado = true

    // /api/salud responde 503 cuando la base no contesta: es una respuesta esperada
    // del contrato, no un error de red, y por eso no se mira response.ok.
    async function consultar() {
      try {
        const respuesta = await fetch('/api/salud')
        const salud: SaludDelSistema = await respuesta.json()

        if (sigueMontado) setConsulta({ situacion: 'respondio', salud })
      } catch {
        if (sigueMontado) setConsulta({ situacion: 'inalcanzable' })
      }
    }

    consultar()
    const repeticion = setInterval(consultar, cadaCuantoSeRefresca)

    return () => {
      sigueMontado = false
      clearInterval(repeticion)
    }
  }, [])

  return consulta
}
