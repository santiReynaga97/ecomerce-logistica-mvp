# 08 — Plan de entrega

Seis cortes verticales. Cada uno deja el sistema **funcionando de punta a punta** y demostrable; ninguno
es "la capa de datos" ni "el backend". Si hay que parar después de cualquiera de los seis, lo entregado
sirve.

El orden está elegido para que **el riesgo más alto se resuelva primero**. Lo que puede hacer fracasar
este proyecto no es el tablero: es que la ingesta de webhooks pierda pedidos.

---

## V1 · Un pedido llega y se ve

**Objetivo:** demostrar la ingesta completa contra Tiendanube de verdad.

- Conexión OAuth con una tienda demo.
- Endpoint de webhook con verificación HMAC y persistencia en la bandeja de entrada.
- Worker que toma el evento, consulta el pedido y crea el despacho.
- Una página que lista despachos, sin filtros ni estilo.

**Terminado cuando:** se hace una compra en la tienda demo y el pedido aparece en la lista sin
intervención manual.

**Riesgo que elimina:** que la firma HMAC no valide, que el cuerpo crudo se pierda, que el token no
sirva. Los tres son problemas que sólo aparecen contra la plataforma real, y los tres son baratos de
arreglar ahora y caros después.

---

## V2 · Los datos malos se detectan

**Objetivo:** el núcleo de valor del producto.

- Las seis reglas de validación de CU-04, cada una con sus pruebas.
- Estados `Bloqueado` y `ListoParaDespachar`.
- Bloqueos que se resuelven solos al corregir los datos en la tienda.
- La lista muestra los motivos en texto legible.

**Terminado cuando:** un pedido con dirección sin altura aparece bloqueado con el motivo correcto, y al
corregirlo en Tiendanube pasa a listo dentro del minuto.

**Nota:** en este punto el producto ya es demostrable a un cliente. Todo lo que sigue lo mejora, pero
la hipótesis central —"te aviso de los errores antes que el operador logístico"— ya está probada.

---

## V3 · No se pierde nada

**Objetivo:** que el tablero sea confiable. Sin esto no se puede cobrar.

- Idempotencia verificada: el mismo evento diez veces produce un despacho.
- Marca de agua contra eventos fuera de orden.
- Reintentos con espera creciente y límite de 5 intentos.
- `LimitadorPorTienda` respetando el balde con fuga.
- `ReconciliarPedidos` cada hora.
- Revocación por `app/uninstalled` y por `401`.

**Terminado cuando:** con el worker apagado se generan 20 pedidos, se enciende, y aparecen los 20
exactamente una vez.

**Riesgo que elimina:** el peor escenario comercial posible es que el cliente descubra un pedido que
IntegraLog no mostró. Eso destruye la confianza de una y no se recupera.

---

## V4 · El sistema avisa

**Objetivo:** pasar de "lista de pedidos" a "torre de control".

- Las cinco reglas de vigilancia de CU-05.
- Tarea periódica cada 15 minutos.
- `NivelDeAtencion` y `MotivoDeAtencion` persistidos.
- Umbrales configurables por tienda.

**Terminado cuando:** un despacho bloqueado hace más de un día aparece en amarillo con su motivo, sin
que nadie lo haya tocado.

---

## V5 · El tablero se usa todos los días

**Objetivo:** que la herramienta reemplace la planilla.

- Tablero React con semáforo, contadores y orden por urgencia.
- Filtros por estado, nivel y motivo.
- Búsqueda por número de pedido.
- Detalle con todos los bloqueos y enlace directo al pedido en Tiendanube.
- Resumen con los motivos de bloqueo más frecuentes.

**Terminado cuando:** el operador puede empezar su jornada abriendo sólo esta pantalla.

---

## V6 · Se puede mostrar y se puede instalar

**Objetivo:** convertir el repositorio en la pieza de venta.

- `docker compose up` levanta todo con datos sembrados.
- Simulador de Tiendanube para poder demostrar sin una tienda real.
- GitHub Actions: build, pruebas y análisis estático en cada push.
- README con capturas y un GIF corto del tablero.
- Demo desplegada con URL pública.

**Terminado cuando:** alguien que nunca vio el repositorio lo levanta en dos comandos.

---

## Sobre el repositorio como herramienta comercial

Vale separar tres cosas que el repositorio hace, porque se optimizan distinto:

| Para quién | Qué mira | Qué necesita |
|---|---|---|
| El emprendedor de Tiendanube | Nada del repositorio. | Una demo con URL, un GIF de 20 segundos y una frase de resultado. |
| El técnico que él consulta | El código y estos documentos. | Que el diff se entienda sin explicación. |
| Vos, en el próximo cliente | El core. | Que lo específico de cada cliente esté aislado de lo común. |

El README tiene que servir a los tres, y el orden importa: **demo primero, después el enfoque, después
el código**. Un README que arranca con "arquitectura hexagonal" pierde al primer lector, que es el que
paga.

### La conversación de venta

El activo comercial real no son las specs: es poder decir, con la demo abierta, *"el 32% de tus pedidos
se traba por la misma causa y hoy te enterás cuando el operador lo rechaza"*. Eso se demuestra en dos
minutos con la pantalla de resumen.

Las specs entran después, cuando pregunta *"¿y si necesito algo distinto?"*. Ahí sirven para mostrar
que hay un método, que el trabajo a medida no es improvisado y que el mantenimiento es predecible.

### Dos advertencias prácticas

- **Sobre la licencia.** Un repositorio público con licencia MIT permite que cualquiera lo use, incluido
  un competidor. Para portfolio está bien: lo que vendés es criterio y disponibilidad, no el código. Si
  el core se vuelve un activo real, la salida habitual es dejar público este MVP como muestra y mover
  el producto a un repositorio privado.
- **Sobre el canal.** Tiendanube tiene tienda de aplicaciones propia. Publicar ahí es un canal de
  adquisición mucho más directo que GitHub para llegar a este cliente, y conviene evaluarlo apenas haya
  un piloto funcionando.

---

## Lo que no se hace todavía, y por qué

| Tentación | Cuándo sí |
|---|---|
| Empezar por el diseño de la UI | Cuando V2 pruebe que la validación detecta errores reales. Una pantalla linda sobre una hipótesis falsa no sirve. |
| Integrar un operador logístico | Cuando haya un cliente que lo pida y preste su cuenta comercial. |
| Multi-tenant con planes y roles | Cuando operar instancias separadas cueste más que construirlo. |
| Broker de mensajes | Cuando la bandeja en PostgreSQL sea un cuello de botella **medido**. |
| Métricas y trazas completas | Al primer cliente pago. Para el MVP alcanza con logs estructurados y `/api/salud`. |
