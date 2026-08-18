import { useSaludDelSistema } from './salud/useSaludDelSistema'
import type { ConsultaDeSalud } from './salud/SaludDelSistema'

export default function App() {
  const consulta = useSaludDelSistema()

  return (
    <main className="tablero">
      <header>
        <h1>IntegraLog</h1>
        <p className="bajada">Torre de control de despachos</p>
      </header>

      <section className="salud" aria-live="polite">
        <span className={`semaforo ${colorDelSemaforo(consulta)}`} aria-hidden="true" />
        <p>{queEstaPasando(consulta)}</p>
      </section>

      <footer>
        <p>La lista de despachos llega en V1.c, cuando haya pedidos que mostrar.</p>
      </footer>
    </main>
  )
}

function colorDelSemaforo(consulta: ConsultaDeSalud) {
  if (consulta.situacion === 'consultando') return 'consultando'

  return consulta.situacion === 'respondio' && consulta.salud.esta_sano ? 'sano' : 'caido'
}

function queEstaPasando(consulta: ConsultaDeSalud) {
  switch (consulta.situacion) {
    case 'consultando':
      return 'Consultando el estado del sistema…'
    case 'inalcanzable':
      return 'No se pudo contactar a la API. ¿Está corriendo IntegraLog.Api?'
    case 'respondio':
      return consulta.salud.esta_sano
        ? 'El sistema responde y la base de datos está disponible.'
        : 'La API responde, pero la base de datos no contesta.'
  }
}
