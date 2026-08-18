import { useEffect, useState } from 'react'
import type { ConsultaDeSalud } from './SaludDelSistema'
import { leerSaludDelSistema } from './leerSaludDelSistema'

const cadaCuantoSeRefresca = 15_000

export function useSaludDelSistema(): ConsultaDeSalud {
  const [consulta, setConsulta] = useState<ConsultaDeSalud>({ situacion: 'consultando' })

  useEffect(() => {
    let enCurso: AbortController | undefined

    async function consultar() {
      // Se aborta la anterior antes de empezar: si la API tarda más que el refresco,
      // una respuesta vieja no puede pisar a una nueva.
      enCurso?.abort()
      enCurso = new AbortController()

      const resultado = await leerSaludDelSistema(enCurso.signal)

      if (resultado) setConsulta(resultado)
    }

    void consultar()
    const repeticion = setInterval(() => void consultar(), cadaCuantoSeRefresca)

    return () => {
      clearInterval(repeticion)
      enCurso?.abort()
    }
  }, [])

  return consulta
}
