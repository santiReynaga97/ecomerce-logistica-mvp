# 04 — Arquitectura y módulos

## La decisión de fondo

Un **monolito modular** (una sola aplicación desplegable, dividida en módulos con límites reales) más
un **worker** (proceso en segundo plano) que consume una bandeja de entrada guardada en la misma base
de datos.

No hay microservicios, no hay broker de mensajes, no hay bus de eventos. Un equipo de una persona,
un cliente por instancia y menos de 500 pedidos diarios no justifican ninguna de esas tres cosas. El
razonamiento completo está en [ADR-0001](adr/0001-monolito-modular-con-worker.md).

## Qué obliga a que haya un worker

Tiendanube corta el webhook a los 3 segundos. Procesar el pedido dentro del request implica llamar a
la API de Tiendanube, validar y escribir, todo bajo ese techo y sujeto al límite de 2 llamadas por
segundo. No entra de forma confiable.

Entonces el request hace lo mínimo verificable y el resto ocurre después:

```
                    ┌─────────────────────────────────────────┐
   Tiendanube ─────▶│  POST /webhooks/tiendanube              │
    (webhook)       │                                          │
                    │  1. Verificar firma HMAC-SHA256          │
                    │  2. Guardar el evento crudo              │
                    │  3. Responder 200                        │   < 500 ms
                    └──────────────────┬──────────────────────┘
                                       │
                              ┌────────▼─────────┐
                              │ bandeja_de_entrada│  (tabla PostgreSQL)
                              └────────┬─────────┘
                                       │  toma con SKIP LOCKED
                    ┌──────────────────▼──────────────────────┐
                    │  Worker                                  │
                    │                                          │
                    │  AbrirDespacho ──▶ API Tiendanube        │
                    │       │                                  │
                    │       └──▶ ValidarDatosDeEnvio           │
                    │                                          │
                    │  EvaluarVigilancia    (cada 15 min)      │
                    │  ReconciliarPedidos   (cada hora)        │
                    └──────────────────┬──────────────────────┘
                                       │
                              ┌────────▼─────────┐
                              │    despachos     │
                              └────────┬─────────┘
                                       │
                    ┌──────────────────▼──────────────────────┐
                    │  API del tablero  ◀──────  React (SPA)   │
                    └─────────────────────────────────────────┘
```

La cola vive en PostgreSQL con `SELECT … FOR UPDATE SKIP LOCKED`. Es una tabla, se inspecciona con
SQL, se respalda con el resto de los datos y no agrega un servicio más para operar.
Ver [ADR-0003](adr/0003-bandeja-de-entrada-en-postgresql.md).

---

## Proyectos

```
src/
  IntegraLog.Dominio/          Entidades, value objects y reglas. Sin dependencias externas.
  IntegraLog.Aplicacion/       Casos de uso y puertos (interfaces).
  IntegraLog.Tiendanube/       Adaptador HTTP, OAuth y verificación de firma.
  IntegraLog.Persistencia/     EF Core, PostgreSQL, migraciones.
  IntegraLog.Api/              Minimal APIs: webhook, OAuth y tablero.
  IntegraLog.Worker/           Procesamiento de la bandeja y tareas periódicas.
  integralog.web/              React + TypeScript + Vite.

tests/
  IntegraLog.Dominio.Tests/       Reglas puras. Sin base de datos.
  IntegraLog.Aplicacion.Tests/    Casos de uso contra dobles de prueba.
  IntegraLog.Integracion.Tests/   PostgreSQL real vía Testcontainers.
  IntegraLog.Convenciones.Tests/  Nombres prohibidos y deriva entre la especificación y los tests.
```

### Dirección de las dependencias

```
Api ──┐
      ├──▶ Aplicacion ──▶ Dominio
Worker┘         ▲
                │
    Tiendanube ─┤   (implementan los puertos que define Aplicacion)
   Persistencia ┘
```

Las reglas no negociables:

- `Dominio` **no referencia nada**. Ni EF Core, ni `HttpClient`, ni ASP.NET. Si necesita saber la hora,
  la recibe.
- `Aplicacion` referencia sólo a `Dominio`. Define los puertos como interfaces; no sabe quién los
  implementa.
- `Tiendanube` y `Persistencia` **implementan** puertos de `Aplicacion`. Nadie los referencia hacia
  adentro; se conectan por inyección de dependencias en el arranque.
- `Api` y `Worker` sólo orquestan: reciben una entrada, invocan un caso de uso, devuelven una
  respuesta. No contienen reglas de negocio.

Esta dirección se verifica con una prueba automatizada, no con disciplina. Si alguien agrega un
`using Microsoft.EntityFrameworkCore` en `Dominio`, falla el build.

---

## Módulos dentro del dominio

Cuatro carpetas, cada una con su lenguaje y su responsabilidad:

| Módulo | Responsabilidad | Tipos principales |
|---|---|---|
| `Tiendas` | Ciclo de vida de la conexión con una tienda. | `TiendaConectada`, `EstadoDeConexion`, `TokenDeAcceso` |
| `Ingesta` | Recepción y estado de los eventos entrantes. | `EventoDeTienda`, `EstadoDelEvento` |
| `Despachos` | El corazón: el trabajo de sacar un pedido. | `Despacho`, `EstadoDeDespacho`, `Bloqueo`, `DireccionDeEntrega`, `Bulto`, `Comprador`, `Seguimiento` |
| `Vigilancia` | Decidir qué necesita atención. | `NivelDeAtencion`, `ReglaDeVigilancia`, `Vigilancia` |

`Despachos` es el único módulo que otro módulo puede necesitar leer. Las referencias entre módulos se
hacen por identificador (`TiendaId`), no por navegación de objetos, para que el límite sea real.

---

## El agregado `Despacho`

`Despacho` es la raíz: todo cambio de estado pasa por sus métodos, nunca por asignación directa a
propiedades desde afuera.

```
Despacho                         (raíz)
├── DespachoId
├── TiendaId
├── PedidoExternoId              ← id en Tiendanube
├── NumeroDePedido               ← lo que dice el cliente por teléfono
├── EstadoDeDespacho
├── Comprador                    (value object)
├── DireccionDeEntrega           (value object)
├── Bulto                        (value object)
├── Seguimiento                  (value object, opcional)
├── Bloqueo[]                    (colección propia)
├── NivelDeAtencion + MotivoDeAtencion + EvaluadoEl
└── ActualizadoEnLaTiendaEl      ← marca de agua contra eventos fuera de orden
```

Los value objects son inmutables y se comparan por valor. `DireccionDeEntrega` sabe si está completa;
esa pregunta no vive en un servicio externo.

### Invariantes que protege

1. Un despacho está `Bloqueado` **si y sólo si** tiene al menos un bloqueo sin resolver.
2. No se puede pasar a `Despachado` sin `Seguimiento`.
3. `Entregado` y `Cancelado` son terminales.
4. Un snapshot con `ActualizadoEnLaTiendaEl` anterior al guardado se rechaza.

Que estén como invariantes del agregado significa que **no se pueden violar desde ningún lugar del
sistema**, ni siquiera por un caso de uso mal escrito.

---

## Cómo se ejecuta cada caso de uso

Un caso de uso es una clase con un solo método público. Sin capa de mediación, sin pipeline de
comportamientos, sin registro por reflexión: se inyecta y se llama.

```
AbrirDespacho
  ├─ depende de: IPedidosDeLaTienda, IRepositorioDeDespachos, IRelojDelSistema
  └─ Ejecutar(TiendaId, PedidoExternoId) → ResultadoDeApertura
```

Se lee la dependencia y se sabe exactamente qué toca. Una clase que aparezca con siete dependencias
está haciendo demasiado y hay que partirla.

---

## Resiliencia

| Riesgo | Qué se hace |
|---|---|
| Tiendanube responde `429` | `LimitadorPorTienda` mantiene el ritmo por debajo de 2 req/s y respeta `x-rate-limit-reset`. |
| Tiendanube no responde | Reintento con espera creciente; el evento queda en la bandeja. |
| Token inválido (`401`) | La tienda pasa a `Revocada`. No se reintenta contra una puerta cerrada. |
| Worker se cae | Los eventos tomados y no confirmados se liberan por vencimiento y otro los toma. |
| Webhook perdido | `ReconciliarPedidos` lo detecta dentro de la hora. |
| Evento venenoso | Tras 5 intentos queda marcado como fallido, con su error, sin frenar la cola. |

---

## Qué se agrega recién cuando haya evidencia

| Complejidad | Señal que la justificaría |
|---|---|
| Broker de mensajes | Que la bandeja en PostgreSQL sea un cuello de botella medido, no supuesto. |
| Servicio separado de ingesta | Que webhook y tablero necesiten escalar o desplegarse por separado. |
| Caché | Que el tablero pase de 800 ms en p95 con volumen real. |
| Base multi-tienda compartida | Que operar una instancia por cliente cueste más que el ahorro de compartirla. |

Ninguna de estas entra al MVP. Están escritas para que quede claro que fueron consideradas y
descartadas por falta de evidencia, no por desconocimiento.
