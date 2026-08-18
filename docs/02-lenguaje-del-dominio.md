# 02 — Lenguaje del dominio

Este es el documento que gobierna a todos los demás. Define **una palabra por concepto**, y esa
palabra se usa igual en la conversación con el cliente, en la especificación, en el código, en la
base de datos, en la API y en la pantalla.

La regla que evita la mayor cantidad de errores en este proyecto es esta:

> Si el cliente lo llama "despacho", el código lo llama `Despacho`. No `Shipment`, no `OrderDto`,
> no `FulfillmentEntity`.

Cada traducción entre el idioma del negocio y el idioma del código es una oportunidad de introducir
un malentendido, y esos malentendidos son los que después aparecen como bugs caros.

---

## Por qué los nombres del dominio están en español

El dominio de esta aplicación es logística de e-commerce argentino. Los términos que usa el cliente
—despacho, bulto, código postal, remito, comprador— **no tienen un equivalente en inglés que
signifique exactamente lo mismo**. `Package` no es `Bulto`. `Address` no distingue entre domicilio de
facturación y domicilio de entrega como sí lo hace la conversación real.

La convención adoptada es:

| Qué se nombra | Idioma | Ejemplo |
|---|---|---|
| Conceptos del negocio | Español | `Despacho`, `MotivoDeBloqueo`, `NivelDeAtencion` |
| Andamiaje técnico universal | Inglés | `DbContext`, `IHostedService`, `Repository`, `Handler` |
| Identificadores de terceros | Como los publica el tercero | `access_token`, `store_id`, `x-linkedstore-hmac-sha256` |

La justificación completa y la señal que obligaría a revisar esta decisión están en
[ADR-0002](adr/0002-nombres-de-dominio-en-espanol.md).

---

## Glosario

### Conceptos centrales

| Término | Qué significa para el cliente | Cómo se llama en el código |
|---|---|---|
| **Tienda conectada** | Una tienda de Tiendanube que autorizó a IntegraLog a leer sus pedidos. | `TiendaConectada` |
| **Evento de tienda** | Un aviso que manda Tiendanube cuando algo pasó: se pagó un pedido, se canceló, se editó. | `EventoDeTienda` |
| **Despacho** | El trabajo de sacar un pedido de la tienda y hacerlo llegar al comprador. Es la unidad de trabajo de la operación. | `Despacho` |
| **Bloqueo** | Una razón concreta por la que un despacho todavía no puede salir. | `Bloqueo` |
| **Seguimiento** | El código y el estado de viaje que informa el operador logístico. | `Seguimiento` |
| **Nivel de atención** | Cuánta urgencia requiere un despacho hoy. Es el semáforo de la torre de control. | `NivelDeAtencion` |
| **Vigilancia** | El proceso que revisa todos los despachos y decide cuáles necesitan atención. | `Vigilancia` |

### Por qué `Despacho` y no `Pedido`

Un **pedido** es un hecho comercial que pertenece a Tiendanube: alguien compró y pagó. IntegraLog no
lo crea, no lo modifica y no manda sobre él.

Un **despacho** es el trabajo operativo que IntegraLog sí posee: verificar que los datos alcancen
para enviar, decidir qué falta, avisar cuando algo se está demorando.

Usar la misma palabra para las dos cosas obligaría a preguntar en cada línea de código de cuál de las
dos se está hablando. Por eso el pedido de Tiendanube aparece en el sistema únicamente como dos
campos de referencia dentro del despacho:

```
Despacho
  ├─ PedidoExternoId      → el id que usa Tiendanube ("1032745")
  └─ NumeroDePedido       → el número que ve el comprador ("#1042")
```

`NumeroDePedido` existe porque es lo único que dice el cliente por teléfono. Cuando llama y dice
"fijate el 1042", tiene que poder buscarse por ese número.

---

## Estados

### `EstadoDeDespacho`

Un despacho está siempre en exactamente uno de estos estados.

| Estado | Qué significa | Cómo se sale |
|---|---|---|
| `Recibido` | Entró al sistema, todavía no se validó. | Al validarse pasa a `Bloqueado` o `ListoParaDespachar`. |
| `Bloqueado` | Tiene al menos un motivo que impide despacharlo. | Cuando se corrigen los datos en la tienda y se revalida. |
| `ListoParaDespachar` | Los datos alcanzan para generar el envío. | Cuando se informa que salió. |
| `Despachado` | Salió, tiene código de seguimiento. | Cuando el operador informa la entrega. |
| `Entregado` | Llegó al comprador. | Estado final. |
| `Cancelado` | Se canceló en la tienda. | Estado final. |

Reglas que valen para todos los estados:

- Un despacho **nunca retrocede** de `Despachado` a `Bloqueado`. Si aparece un problema después de
  despachar, es una alerta de la torre de control, no un cambio de estado.
- `Entregado` y `Cancelado` son terminales: no se procesan más eventos que intenten moverlos.

### `EstadoDeConexion`

| Estado | Qué significa |
|---|---|
| `Activa` | El token sirve y se pueden leer pedidos. |
| `Revocada` | Desinstalaron la app o el token dejó de servir. No se consulta más la API. |

---

## `MotivoDeBloqueo`

Cada motivo es una frase que el cliente puede leer sin traducción. Esto es deliberado: el mismo enum
alimenta el código, la API y el texto que se muestra en pantalla.

| Motivo | Cuándo se aplica |
|---|---|
| `DireccionIncompleta` | Falta calle o falta altura. |
| `CodigoPostalInvalido` | No tiene 4 dígitos ni formato CPA (`A1234BCD`). |
| `LocalidadNoCoincideConCodigoPostal` | El CP no corresponde a la provincia declarada. |
| `SinTelefonoDeContacto` | No hay teléfono del comprador, y sin teléfono la mayoría de los operadores no entrega. |
| `PesoNoDeclarado` | El pedido no tiene peso, ni se puede deducir de los productos. |
| `MedidasFueraDeRango` | Excede el límite del operador configurado. |

Un despacho puede tener varios motivos a la vez. Se guardan todos, no sólo el primero: si el
operador corrige la dirección y sigue faltando el teléfono, tiene que verlo en el mismo momento y no
descubrirlo en una segunda vuelta.

---

## `NivelDeAtencion`

Es el semáforo. Se nombra por **lo que hay que hacer**, no por el color, porque el color es una
decisión de la pantalla y puede cambiar; el significado no.

| Nivel | Significa | Color en pantalla |
|---|---|---|
| `Normal` | Avanza como se espera. | Verde |
| `RequiereAtencion` | Algo se está demorando y conviene mirarlo hoy. | Amarillo |
| `Critico` | Va a generar un reclamo si nadie lo toca. | Rojo |

Un despacho tiene además un `MotivoDeAtencion`: la razón por la que la vigilancia le puso ese nivel.
Sin el motivo, el semáforo obliga a investigar; con el motivo, se actúa directamente.

### `ReglaDeVigilancia`

Las reglas que elevan el nivel de atención. Cada una es una clase con nombre propio y una prueba
unitaria propia.

| Regla | Qué detecta | Nivel que aplica |
|---|---|---|
| `BloqueadoHaceMasDeUnDia` | Un despacho bloqueado que nadie corrigió. | `RequiereAtencion` |
| `BloqueadoHaceMasDeTresDias` | Lo mismo, ya en zona de reclamo. | `Critico` |
| `ListoSinDespacharHaceMasDeUnDia` | Los datos están bien pero no salió. | `RequiereAtencion` |
| `SinMovimientoHaceMasDeDosDias` | Despachado, pero el seguimiento no se mueve. | `Critico` |
| `SuperoLaFechaPrometida` | Pasó la fecha estimada de entrega. | `Critico` |

Los umbrales viven en configuración por tienda, no incrustados en la regla. El nombre de la clase
menciona el umbral por defecto porque es el que se usa en el 95% de los casos y hace la lista legible
de un vistazo.

---

## Acciones

Los casos de uso se nombran con el verbo que usaría el cliente para pedir esa acción.

| Acción | Qué hace |
|---|---|
| `ConectarTienda` | Completa el intercambio OAuth y deja la tienda lista para operar. |
| `RegistrarEventoDeTienda` | Recibe un webhook, verifica la firma y lo deja en la bandeja de entrada. |
| `AbrirDespacho` | Trae el pedido desde Tiendanube y crea o actualiza su despacho. |
| `ValidarDatosDeEnvio` | Recalcula los bloqueos de un despacho. |
| `MarcarDespachado` | Registra que salió, con su código de seguimiento. |
| `EvaluarVigilancia` | Recorre los despachos abiertos y actualiza su nivel de atención. |
| `ReconciliarPedidos` | Barrido periódico que busca pedidos cuyo webhook se haya perdido. |
| `DesconectarTienda` | Marca la conexión como revocada cuando desinstalan la app. |

Nótese que ninguna se llama `ProcesarPedido`, `GestionarDespacho` ni `ActualizarEstado`. Esos nombres
describen que el programa hace algo, pero no qué. Un nombre de caso de uso tiene que poder decirse en
voz alta en una reunión con el cliente.

---

## Puertos

Un **puerto** es la forma en que el dominio le pide algo al mundo exterior. Se nombra por la
capacidad que necesita, nunca por la tecnología que la resuelve. Eso permite cambiar el proveedor sin
tocar el nombre.

| Puerto | Qué capacidad representa | Adaptador en el MVP |
|---|---|---|
| `IPedidosDeLaTienda` | Leer un pedido y listar pedidos de una tienda. | `PedidosDeTiendanubeHttp` |
| `IVerificadorDeFirma` | Confirmar que un webhook vino realmente de Tiendanube. | `VerificadorHmacSha256` |
| `IBandejaDeEntrada` | Guardar y tomar eventos pendientes de procesar. | `BandejaDeEntradaEnPostgres` |
| `IRepositorioDeDespachos` | Buscar y guardar despachos. | `RepositorioDeDespachosEfCore` |
| `IRelojDelSistema` | Saber qué hora es. | `RelojDelSistema` / `RelojFijo` en pruebas |
| `ILimitadorDeRitmo` | No superar el límite de llamadas que impone Tiendanube. | `LimitadorPorTienda` |
| `IProtectorDeSecretos` | Cifrar y descifrar el token de acceso. | `ProtectorConDataProtection` |
| `IEstadoDeLaBaseDeDatos` | Saber si la base responde, para la sonda de salud. | `EstadoDeLaBaseDeDatosEnPostgres` |

`IRelojDelSistema` no es ceremonia: las reglas de vigilancia se definen en horas y días. Sin poder
fijar la hora, probar `SinMovimientoHaceMasDeDosDias` requeriría esperar dos días.

---

## Palabras prohibidas

Estos nombres están vetados en el código de este proyecto porque describen que algo ocurre sin decir
qué ocurre. Cada uno tiene un reemplazo obligatorio.

| Prohibido | Por qué | Qué usar |
|---|---|---|
| `Manager`, `Service`, `Processor`, `Handler` de dominio | No dicen qué hacen. Terminan acumulando todo. | El verbo del caso de uso: `AbrirDespacho`. |
| `Helper`, `Util`, `Common`, `Shared` | Son cajones. Todo termina adentro y nada se encuentra. | El concepto real: `CalculadorDePeso`, `CodigoPostalArgentino`. |
| `Data`, `Info`, `Item`, `Object` | Ruido. `DespachoData` no dice nada que `Despacho` no diga. | El nombre a secas. |
| `Status` suelto | Ambiguo cuando hay varios estados. | `EstadoDeDespacho`, `EstadoDeConexion`. |
| `flag`, `check`, `temp`, `aux` | No describen la condición. | Una afirmación: `TieneBloqueos`, `EstaListoParaDespachar`. |
| `GetX` para algo que calcula | Sugiere lectura barata cuando hay trabajo. | `CalcularX`, `BuscarX`, `ObtenerX` según el costo real. |

La aplicación práctica de estas reglas está en
[07 — Convenciones de código](07-convenciones-de-codigo.md).
