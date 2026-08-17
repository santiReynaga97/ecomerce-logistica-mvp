# 05 — Modelo de datos

PostgreSQL. Los nombres de tablas y columnas son los mismos términos del
[lenguaje del dominio](02-lenguaje-del-dominio.md), en `snake_case`, para que una consulta SQL escrita
a las tres de la mañana se lea igual que el código.

---

## Tablas

### `tiendas_conectadas`

| Columna | Tipo | Notas |
|---|---|---|
| `id` | `uuid` | PK |
| `tienda_externa_id` | `text` | `user_id` que devuelve el OAuth de Tiendanube. **Único.** |
| `nombre` | `text` | Para mostrar en pantalla. |
| `token_de_acceso_cifrado` | `bytea` | Nunca en texto plano. Nunca se lee fuera de `IProtectorDeSecretos`. |
| `estado` | `text` | `activa` \| `revocada` |
| `conectada_el` | `timestamptz` | |
| `revocada_el` | `timestamptz?` | |
| `reconciliada_hasta` | `timestamptz?` | Marca de agua de `ReconciliarPedidos`. |

- `UNIQUE (tienda_externa_id)` — reinstalar actualiza el token, no duplica la tienda (CU-01).

### `eventos_de_tienda` — la bandeja de entrada

| Columna | Tipo | Notas |
|---|---|---|
| `id` | `uuid` | PK |
| `tienda_id` | `uuid` | FK |
| `tipo` | `text` | `order/paid`, `order/updated`, … |
| `pedido_externo_id` | `text?` | Extraído del cuerpo para poder agrupar. |
| `cuerpo` | `jsonb` | El payload crudo, tal como llegó. |
| `recibido_el` | `timestamptz` | |
| `estado` | `text` | `pendiente` \| `en_proceso` \| `procesado` \| `fallido` |
| `tomado_hasta` | `timestamptz?` | Vence si el worker se cae con el evento tomado. |
| `intentos` | `int` | |
| `ultimo_error` | `text?` | |
| `procesado_el` | `timestamptz?` | |

Índices:

- `(estado, recibido_el) WHERE estado = 'pendiente'` — el índice parcial que usa la toma de trabajo.
- `(tienda_id, pedido_externo_id)` — para diagnóstico: "qué pasó con el pedido 1042".

Se guarda el cuerpo crudo porque permite reprocesar sin volver a pedirle nada a Tiendanube, y porque
cuando algo sale mal la primera pregunta siempre es "¿qué nos mandaron exactamente?".

### `despachos`

| Columna | Tipo | Notas |
|---|---|---|
| `id` | `uuid` | PK |
| `tienda_id` | `uuid` | FK |
| `pedido_externo_id` | `text` | |
| `numero_de_pedido` | `text` | Lo que dice el cliente por teléfono. |
| `estado` | `text` | `recibido` \| `bloqueado` \| `listo_para_despachar` \| `despachado` \| `entregado` \| `cancelado` |
| `comprador_nombre` | `text` | |
| `comprador_telefono` | `text?` | |
| `comprador_email` | `text?` | |
| `destino_calle` | `text?` | |
| `destino_altura` | `text?` | |
| `destino_localidad` | `text?` | |
| `destino_provincia` | `text?` | |
| `destino_codigo_postal` | `text?` | |
| `bulto_peso_gramos` | `int?` | |
| `bulto_alto_cm` / `_ancho_cm` / `_largo_cm` | `int?` | |
| `seguimiento_codigo` | `text?` | |
| `seguimiento_url` | `text?` | |
| `seguimiento_ultimo_movimiento_el` | `timestamptz?` | |
| `nivel_de_atencion` | `text` | `normal` \| `requiere_atencion` \| `critico` |
| `motivo_de_atencion` | `text?` | |
| `vigilancia_evaluada_el` | `timestamptz?` | |
| `fecha_prometida` | `timestamptz?` | |
| `actualizado_en_la_tienda_el` | `timestamptz` | **Marca de agua** contra eventos fuera de orden. |
| `creado_el` / `actualizado_el` | `timestamptz` | |

Índices:

- `UNIQUE (tienda_id, pedido_externo_id)` — **la garantía de idempotencia**. Es lo que hace que
  procesar el mismo evento diez veces produzca un solo despacho (CU-03).
- `(tienda_id, nivel_de_atencion DESC, creado_el)` — el orden por defecto del tablero (CU-06).
- `(tienda_id, numero_de_pedido)` — la búsqueda que hace el operador cuando suena el teléfono.
- `(tienda_id, estado) WHERE estado NOT IN ('entregado','cancelado')` — el conjunto que recorre la
  vigilancia. Parcial, porque los terminales son la mayoría con el tiempo y no interesan.

Los value objects se guardan aplanados en columnas (`destino_*`, `bulto_*`) en lugar de en `jsonb`.
Son campos que se filtran y se muestran; en columnas son consultables e indexables, y las migraciones
son explícitas.

### `bloqueos`

| Columna | Tipo | Notas |
|---|---|---|
| `id` | `uuid` | PK |
| `despacho_id` | `uuid` | FK, `ON DELETE CASCADE` |
| `motivo` | `text` | `direccion_incompleta`, `codigo_postal_invalido`, … |
| `detectado_el` | `timestamptz` | |
| `resuelto_el` | `timestamptz?` | `NULL` = sigue activo |

- `UNIQUE (despacho_id, motivo) WHERE resuelto_el IS NULL` — no puede haber dos bloqueos activos por
  el mismo motivo. La invariante vive en la base, no sólo en el código.

Los bloqueos resueltos **no se borran**: `detectado_el` y `resuelto_el` son lo que permite responder
"cuánto tardamos en corregir los datos", que es una de las métricas de valor del piloto.

---

## Invariantes y dónde se hacen cumplir

| Invariante | Dominio | Base de datos |
|---|---|---|
| Un pedido produce un solo despacho | `AbrirDespacho` busca antes de crear | `UNIQUE (tienda_id, pedido_externo_id)` |
| Bloqueado ⟺ tiene bloqueos activos | Métodos `Bloquear` / `ResolverBloqueo` | — |
| No hay dos bloqueos activos del mismo motivo | `Bloquear` es idempotente | Índice único parcial |
| No se despacha sin seguimiento | `MarcarDespachado` lo exige | — |
| No se aplica un snapshot viejo | Comparación contra `actualizado_en_la_tienda_el` | — |

Las que se pueden expresar en la base, se expresan también en la base. Una restricción de integridad
sobrevive a un bug de aplicación; una validación en C#, no.

---

## Concurrencia

Dos eventos del mismo pedido pueden procesarse a la vez. La defensa es en capas:

1. La toma de trabajo usa `SELECT … FOR UPDATE SKIP LOCKED`: dos workers nunca toman el mismo evento.
2. El índice único convierte una carrera en un error de clave duplicada, que se atrapa y se reintenta
   como actualización.
3. La marca de agua `actualizado_en_la_tienda_el` descarta el snapshot más viejo gane quien gane.

No hace falta bloqueo optimista con columna de versión: la marca de agua ya resuelve el conflicto real,
que es de orden de llegada, no de escritura simultánea.

---

## Retención y datos personales

Se guardan nombre, teléfono, correo y dirección del comprador porque **sin eso no se puede despachar**.
No se guarda ningún dato de pago.

| Dato | Retención |
|---|---|
| `eventos_de_tienda` procesados | 30 días. Después se purgan; el despacho ya tiene el resultado. |
| `eventos_de_tienda` fallidos | 90 días, para diagnóstico. |
| `despachos` y `bloqueos` | Mientras dure la relación comercial. |
| Al desconectar una tienda | Se borra el token. Los despachos se conservan por si reinstala (CU-08). |

---

## Migraciones

- Migraciones de EF Core versionadas en el repositorio, aplicadas al arrancar en desarrollo y con un
  paso explícito en producción.
- Toda migración es compatible hacia atrás: primero se agrega la columna, después se llena, después se
  usa. Nunca un cambio que rompa la versión anterior mientras esté corriendo.
- Cada migración se nombra en lenguaje de dominio: `AgregarMotivoDeAtencionADespachos`, no `Migration_003`.
