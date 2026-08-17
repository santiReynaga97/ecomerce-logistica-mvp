# ADR-0001 · Monolito modular con worker

**Estado:** aceptada · **Fecha:** 2026-08-17

## Contexto

- Una sola persona desarrolla y opera el sistema.
- Cada cliente corre su propia instancia.
- Volumen esperado: entre 50 y 500 pedidos diarios por cliente. Con picos de Hot Sale, el orden de
  magnitud sigue siendo decenas de eventos por minuto.
- Tiendanube corta el webhook a los **3 segundos** y limita a **2 llamadas por segundo** por tienda.
  Procesar el pedido dentro del request no cabe de forma confiable.

## Decisión

Una aplicación desplegable dividida en módulos con límites verificados, más un **worker** en segundo
plano que consume una bandeja de entrada.

- `Api` recibe webhooks, expone el tablero y hace el OAuth.
- `Worker` procesa los eventos y corre las tareas periódicas.
- El dominio no depende de infraestructura, y eso se comprueba con una prueba de arquitectura.

Los módulos internos son `Tiendas`, `Ingesta`, `Despachos` y `Vigilancia`, con referencias entre sí
por identificador y no por navegación de objetos.

## Alternativas consideradas

**Todo síncrono en el request del webhook.** Más simple, un solo proceso. Se descarta por los 3
segundos: implicaría llamar a la API de Tiendanube dentro de ese techo, sujeto además al límite de
llamadas. Ante un `429` no habría dónde retener el trabajo y el pedido se perdería o dependería del
reintento de la plataforma, que caduca a las 48 horas.

**Microservicios por capacidad.** Se descarta sin dudar: no hay varios equipos, ni necesidades de
escala independientes, ni un ciclo de despliegue separado. Agregaría latencia de red, consistencia
eventual y carga operativa a cambio de nada.

**Carpetas sin límites reales.** Se descarta porque "monolito modular" sin dirección de dependencias
verificada es sólo un monolito. La prueba de arquitectura es lo que hace que el límite exista.

## Consecuencias

**A favor**

- El webhook responde rápido y el trabajo pesado queda desacoplado.
- Una transacción local resuelve las invariantes; no hace falta consistencia distribuida.
- Se depura con un debugger y un `SELECT`.
- Los módulos ya tienen los cortes por donde extraer un servicio, si algún día hiciera falta.

**En contra**

- Api y Worker escalan juntos aunque tengan perfiles de carga distintos.
- Un despliegue toca todo.
- Los límites entre módulos dependen de que la prueba de arquitectura se mantenga.

## Señal que obligaría a revisarla

Que la ingesta y el tablero necesiten escalar por separado de forma medida, o que un cliente supere
holgadamente el volumen previsto. Antes de extraer un servicio se fortalece el límite modular.
