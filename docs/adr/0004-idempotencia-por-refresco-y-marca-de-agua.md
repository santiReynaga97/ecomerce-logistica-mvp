# ADR-0004 · Idempotencia por refresco y marca de agua

**Estado:** aceptada · **Fecha:** 2026-08-17

## Contexto

Tiendanube reintenta un webhook hasta 16 veces en 48 horas si no recibe un `2XX` dentro de 3 segundos.
Un evento puede llegar repetido incluso cuando se procesó bien, porque la respuesta se perdió en el
camino. Los eventos también pueden llegar **desordenados**: un `order/updated` puede procesarse antes
que el `order/paid` que lo precedió.

El requisito de CU-03 es que procesar el mismo evento N veces produzca el mismo resultado que
procesarlo una vez.

## Decisión

No se deduplican los eventos. **El procesamiento se diseña para ser idempotente.**

1. Al procesar cualquier evento de pedido, se consulta el **estado actual completo** del pedido en la
   API de Tiendanube. El cuerpo del webhook se usa sólo para saber de qué pedido se trata.
2. El despacho se crea o actualiza contra `UNIQUE (tienda_id, pedido_externo_id)`. Un evento repetido
   reescribe el mismo despacho con los mismos datos.
3. `actualizado_en_la_tienda_el` funciona como **marca de agua**: si el snapshot que se acaba de traer
   es anterior al que ya está guardado, se descarta.

## Alternativas consideradas

**Deduplicar por identificador de evento.** Requiere que el evento traiga un identificador estable, y
resuelve el reintento pero no el desorden. Además obliga a mantener una tabla de identificadores vistos
con su propia política de retención.

**Deduplicar por hash del cuerpo.** Dos ediciones que dejan el pedido igual producen el mismo hash y la
segunda se perdería. Frágil.

**Bloqueo optimista con columna de versión.** Resuelve escrituras simultáneas, pero el problema real acá
no es la simultaneidad sino el orden de llegada. La marca de agua lo resuelve directamente y con menos
piezas.

## Consecuencias

**A favor**

- El sistema tolera reintentos y desorden sin lógica especial en cada caso de uso.
- El despacho siempre refleja el estado real del pedido, no una acumulación de cambios parciales que
  puede desviarse con el tiempo.
- Recuperarse de una caída larga es reprocesar la bandeja. Sin cuidados especiales.

**En contra**

- Una llamada a la API por evento, en lugar de usar el cuerpo del webhook. Consume presupuesto del
  límite de 2 req/s.
- Un `order/updated` que sólo cambió algo irrelevante también gasta una llamada.

El costo se acepta porque el límite alcanza de sobra para el volumen previsto, y porque la alternativa
—confiar en el cuerpo del webhook— hace que el despacho se desvíe del pedido real ante cualquier evento
perdido, que es exactamente el fallo que más daño comercial produce.

## Señal que obligaría a revisarla

Que el límite de llamadas se vuelva restrictivo con volumen real. La mitigación no sería deduplicar,
sino agrupar eventos del mismo pedido dentro de una ventana corta y traer el pedido una sola vez.
