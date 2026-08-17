# 03 — Especificación funcional

Cada caso de uso está escrito con criterios de aceptación verificables. La regla del proyecto es que
**cada criterio se convierte en una prueba automatizada con el mismo nombre**, para que la
especificación y la suite de pruebas no puedan divergir en silencio.

Los nombres que aparecen acá son los definidos en
[02 — Lenguaje del dominio](02-lenguaje-del-dominio.md) y no se traducen al implementar.

---

## CU-01 · Conectar tienda

**Como** dueño de la tienda, **quiero** autorizar a IntegraLog a leer mis pedidos **para** empezar a
verlos en el tablero.

**Disparador:** el usuario abre el link de instalación y acepta los permisos en Tiendanube.

### Criterios de aceptación

- **Dado** un código de autorización válido, **cuando** se completa el intercambio, **entonces** queda
  una `TiendaConectada` en estado `Activa` con su token cifrado.
- **Dado** un código ya usado o vencido, **cuando** se intenta el intercambio, **entonces** la conexión
  no se crea y el usuario ve un mensaje que le indica reintentar la instalación.
- **Dado** que la tienda ya estaba conectada, **cuando** se vuelve a instalar, **entonces** se reemplaza
  el token y **no** se duplica la tienda ni se pierden los despachos existentes.
- **Cuando** la conexión queda activa, **entonces** se registran los webhooks de `order/paid`,
  `order/updated`, `order/cancelled`, `order/fulfilled` y `app/uninstalled`.
- El token **nunca** aparece en logs, respuestas de la API ni mensajes de error.

---

## CU-02 · Registrar evento de tienda

**Como** sistema, **quiero** aceptar los avisos de Tiendanube en menos de 3 segundos **para** que la
plataforma no los reintente ni los descarte.

**Disparador:** Tiendanube hace `POST` al endpoint de webhooks.

### Criterios de aceptación

- **Dado** un evento con firma HMAC-SHA256 válida en `x-linkedstore-hmac-sha256`, **cuando** se recibe,
  **entonces** se guarda en la bandeja de entrada y se responde `200` **sin haber consultado la API de
  Tiendanube**.
- **Dado** un evento con firma inválida o ausente, **cuando** se recibe, **entonces** se responde `401`,
  no se guarda nada y se registra el intento.
- **Dado** que la base de datos no responde, **cuando** llega un evento, **entonces** se responde `503`
  para que Tiendanube reintente. Nunca se responde `200` sin haber persistido el evento.
- **Dado** un evento de una tienda cuya conexión está `Revocada`, **cuando** se recibe, **entonces** se
  descarta con `200` y sin trabajo adicional.
- La verificación de firma es de tiempo constante, para no filtrar información por diferencia de
  tiempos de respuesta.

> **Presupuesto de tiempo:** el endpoint debe responder en menos de 500 ms en el percentil 99. Los 3
> segundos son el límite duro de la plataforma, no el objetivo.

---

## CU-03 · Abrir despacho

**Como** sistema, **quiero** transformar un evento en un despacho **para** que la operación tenga una
unidad de trabajo sobre la cual actuar.

**Disparador:** el worker toma un evento pendiente de la bandeja de entrada.

### Criterios de aceptación

- **Dado** un evento de un pedido que no tiene despacho, **cuando** se procesa, **entonces** se consulta
  el pedido completo en la API y se crea un `Despacho` en estado `Recibido`.
- **Dado** un evento de un pedido que ya tiene despacho, **cuando** se procesa, **entonces** se
  actualiza el despacho existente. **No** se crea uno nuevo.
- **Dado** el mismo evento entregado varias veces, **cuando** se procesa cada copia, **entonces** el
  resultado es idéntico al de procesarlo una sola vez.
- **Dado** un snapshot del pedido más viejo que el ya guardado, **cuando** se procesa, **entonces** se
  descarta y se deja el despacho como estaba.
- **Dado** un despacho en estado `Entregado` o `Cancelado`, **cuando** llega un evento posterior,
  **entonces** el estado no cambia.
- **Dado** que la API devuelve `429`, **cuando** se procesa, **entonces** el evento vuelve a la bandeja
  con espera creciente y no se pierde.
- **Dado** que la API devuelve `401`, **cuando** se procesa, **entonces** la tienda pasa a `Revocada` y
  se deja de consultar.
- Tras 5 intentos fallidos, el evento queda marcado como fallido con su último error, visible para
  diagnóstico. No se reintenta indefinidamente.

---

## CU-04 · Validar datos de envío

**Como** operador, **quiero** saber qué le falta a un pedido **para** corregirlo antes de que el
operador logístico lo rechace.

**Disparador:** ocurre siempre al abrir o actualizar un despacho.

### Criterios de aceptación

- **Cuando** se valida un despacho, **entonces** se evalúan **todas** las reglas y se registran **todos**
  los motivos que apliquen, no sólo el primero.
- **Dado** un despacho con al menos un motivo, **entonces** queda en estado `Bloqueado`.
- **Dado** un despacho sin motivos, **entonces** queda en estado `ListoParaDespachar`.
- **Dado** un despacho bloqueado que se corrige en la tienda, **cuando** llega el `order/updated`,
  **entonces** los motivos resueltos desaparecen y quedan sólo los que siguen aplicando.
- **Cuando** un motivo se resuelve, **entonces** se conserva cuándo se detectó y cuándo se resolvió,
  para poder medir cuánto tarda la corrección.

### Reglas de validación

| Regla | Condición que produce el bloqueo | Motivo |
|---|---|---|
| `LaDireccionTieneCalleYAltura` | Falta la calle o falta la altura. | `DireccionIncompleta` |
| `ElCodigoPostalEsArgentinoValido` | No es de 4 dígitos ni cumple el formato CPA `A1234BCD`. | `CodigoPostalInvalido` |
| `ElCodigoPostalCorrespondeALaProvincia` | El rango del CP no pertenece a la provincia declarada. | `LocalidadNoCoincideConCodigoPostal` |
| `HayTelefonoDeContacto` | No hay teléfono, o no tiene largo plausible. | `SinTelefonoDeContacto` |
| `ElBultoTienePesoDeclarado` | El peso es cero o nulo y no puede deducirse de los productos. | `PesoNoDeclarado` |
| `ElBultoEntraEnElLimiteDelOperador` | Excede peso o dimensiones configuradas. | `MedidasFueraDeRango` |

Cada regla es una clase con una única responsabilidad y su propio archivo de pruebas. Agregar una
regla nueva no obliga a modificar las existentes.

---

## CU-05 · Evaluar vigilancia

**Como** dueño, **quiero** que el sistema me marque solo lo que necesita atención **para** no tener que
revisar cien pedidos todos los días.

**Disparador:** tarea periódica, cada 15 minutos.

### Criterios de aceptación

- **Cuando** corre la vigilancia, **entonces** cada despacho no terminal queda con un `NivelDeAtencion`
  y un `MotivoDeAtencion` textual.
- **Dado** que varias reglas aplican al mismo despacho, **entonces** prevalece el nivel más alto y el
  motivo corresponde a la regla que lo produjo.
- **Dado** un despacho `Entregado` o `Cancelado`, **entonces** la vigilancia lo ignora.
- **Cuando** ningún criterio aplica, **entonces** el nivel es `Normal`.
- La evaluación de una tienda con 5.000 despachos abiertos termina en menos de 10 segundos.
- Los umbrales son configurables por tienda; los valores por defecto son los de la tabla de reglas del
  [lenguaje del dominio](02-lenguaje-del-dominio.md#regladevigilancia).

> Todas las reglas dependen de `IRelojDelSistema`, nunca de `DateTime.UtcNow` directo. Es lo que
> permite probar "sin movimiento hace dos días" en milisegundos.

---

## CU-06 · Ver el tablero

**Como** operador, **quiero** abrir una pantalla y saber qué hacer hoy **para** empezar a trabajar sin
armar una planilla.

### Criterios de aceptación

- La pantalla inicial muestra los despachos **ordenados por nivel de atención descendente** y, dentro
  del mismo nivel, por antigüedad. Lo más urgente y más viejo queda arriba.
- Cada fila muestra número de pedido, comprador, destino, estado, nivel de atención y el motivo en
  texto legible.
- Se puede filtrar por estado, por nivel de atención y por motivo de bloqueo.
- Se puede buscar por número de pedido y encontrar el resultado en menos de 1 segundo.
- Los contadores por nivel (`Normal`, `RequiereAtencion`, `Critico`) son visibles sin desplazarse.
- **Dado** un despacho bloqueado, **cuando** se lo abre, **entonces** se ven todos sus motivos y un
  enlace directo al pedido en el panel de Tiendanube para corregirlo.
- La lista se pagina; nunca se traen todos los despachos de una tienda en una sola respuesta.

---

## CU-07 · Reconciliar pedidos

**Como** sistema, **quiero** detectar pedidos que nunca llegaron por webhook **para** que el tablero no
mienta.

**Disparador:** tarea periódica, cada hora.

### Criterios de aceptación

- **Cuando** corre la reconciliación, **entonces** se listan los pedidos de la tienda modificados desde
  la última corrida y se abre despacho para los que falten.
- **Dado** que todos los pedidos ya tienen despacho, **entonces** no se produce ningún cambio.
- La reconciliación respeta el límite de llamadas de Tiendanube y no interfiere con el procesamiento
  de eventos en vivo.
- **Cuando** encuentra pedidos faltantes, **entonces** lo registra como métrica. Un número que sube de
  forma sostenida indica que la ingesta por webhook está fallando.

---

## CU-08 · Desconectar tienda

**Disparador:** webhook `app/uninstalled`, o la API responde `401`.

### Criterios de aceptación

- **Cuando** se recibe la desinstalación, **entonces** la conexión pasa a `Revocada` y se borra el
  token.
- **Dado** una tienda revocada, **entonces** no se hacen más llamadas a la API ni corre la vigilancia
  sobre sus despachos.
- Los despachos históricos **se conservan**: si el cliente reinstala, recupera su información.

---

## Requisitos que valen para todo el sistema

| Requisito | Criterio verificable |
|---|---|
| Tiempo de respuesta del webhook | p99 < 500 ms |
| Tiempo de respuesta del tablero | p95 < 800 ms con 10.000 despachos |
| Pérdida de eventos | Cero. Todo evento con firma válida se persiste antes de responder `200`. |
| Recuperación tras caída del worker | Al reiniciar, retoma la bandeja de entrada sin intervención manual. |
| Datos personales | Nombre, dirección y teléfono del comprador se guardan porque son necesarios para despachar. No se exportan a terceros. |
| Secretos | Token de acceso y secreto de la app nunca en el repositorio, en logs ni en respuestas. |
| Zona horaria | Se persiste en UTC; se muestra en `America/Argentina/Buenos_Aires`. |
