# 01 — Problema y alcance

## Quién tiene el problema

Una PyME de CABA o AMBA que vende por Tiendanube y despacha entre **50 y 500 pedidos por día**.

Por debajo de ese volumen el problema se resuelve mirando el panel de Tiendanube. Por encima, la
empresa ya suele tener un ERP o un WMS. La franja del medio es la que queda sin herramienta: demasiado
volumen para el ojo, muy poco presupuesto para un sistema corporativo.

El rol concreto que sufre es **quien arma los despachos**: una o dos personas que todas las mañanas
abren el panel de la tienda, exportan a Excel, corrigen direcciones a mano, cargan los envíos en el
sitio del operador y contestan mensajes de compradores que preguntan dónde está su paquete.

## Qué falla hoy

1. **Los datos llegan incompletos y se descubre tarde.** El comprador puso una dirección sin altura o
   un código postal que no existe. Eso se detecta cuando el operador rechaza el envío, uno o dos días
   después, con el pedido ya prometido.
2. **No hay un lugar donde ver qué está trabado.** El estado real está repartido entre el panel de
   Tiendanube, una planilla y el sitio del operador logístico.
3. **Los problemas se enteran por el reclamo.** Nadie mira los pedidos que se quedaron quietos. El
   sistema de alerta es el comprador enojado.

El costo no es el software que falta: son las horas administrativas, los reenvíos y los reclamos.

## Qué cambia si esto funciona

| Señal | Cómo se mide | Meta del piloto |
|---|---|---|
| Errores de datos detectados antes de despachar | Despachos bloqueados por validación ÷ despachos totales | Más del 90% de los errores detectados el mismo día que entra el pedido |
| Tiempo hasta detectar un pedido trabado | Horas entre que se traba y que aparece en rojo en el tablero | Menos de 2 horas |
| Tiempo administrativo diario | Medición declarada por el cliente antes y después | Reducción de al menos 1 hora por día |
| Reclamos por "no sé dónde está mi pedido" | Conteo mensual del cliente | Reducción medible al segundo mes |

Si al mes de uso ninguna de estas cuatro se movió, la hipótesis del producto está mal y hay que
revisarla antes de escribir más código.

---

## Alcance de la versión 0.1

El corte es **la torre de control**: ver y anticipar. Deliberadamente **no** se genera ningún envío
real todavía.

### Entra

- **Conexión de la tienda** por OAuth, con el token guardado cifrado.
- **Ingesta de pedidos** por webhook, con verificación de firma y procesamiento en segundo plano.
- **Reconciliación periódica** que recupera pedidos cuyo webhook se haya perdido.
- **Validación de datos de envío** con motivos de bloqueo explícitos y accionables.
- **Vigilancia automática** que asigna nivel de atención según reglas de tiempo.
- **Tablero web** con el semáforo, filtros por estado y motivo, y búsqueda por número de pedido.

### No entra

| Fuera del MVP | Por qué |
|---|---|
| Cotización y generación de etiquetas | Requiere cuenta comercial con Andreani, OCA o Correo Argentino. Es un bloqueo externo, no técnico. |
| Escritura de tracking hacia Tiendanube | La API lo permite (`Fulfillment Order`), pero sin operador real no hay tracking que escribir. |
| Multi-usuario con roles y permisos | Un cliente de este tamaño opera con una o dos personas de confianza. Agregarlo ahora es costo sin valor. |
| Facturación y planes | El cobro del servicio se hace por fuera hasta tener clientes que lo justifiquen. |
| Otras plataformas (Shopify, MercadoLibre) | El puerto `IPedidosDeLaTienda` deja la puerta abierta, pero un segundo adaptador sin un cliente que lo pida es especulación. |
| Notificaciones por WhatsApp o mail | Depende de proveedores con costo y verificación. El tablero alcanza para validar la hipótesis. |

### La restricción que más condiciona el diseño

Tiendanube **corta el webhook a los 3 segundos** y reintenta hasta 16 veces en 48 horas si no recibe
un `2XX`. Eso descarta procesar el pedido dentro del request: hay que verificar la firma, guardar el
evento y responder. Todo lo demás ocurre después.

Esta única restricción explica la mayor parte de la arquitectura de
[04 — Arquitectura y módulos](04-arquitectura-y-modulos.md).

---

## Roadmap posterior

En orden de valor, no de dificultad:

1. **Operador logístico real** detrás de `IOperadorLogistico`, empezando por uno solo.
2. **Escritura de seguimiento hacia Tiendanube**, para que el comprador lo vea en su cuenta.
3. **Avisos automáticos al comprador** cuando el pedido se demora.
4. **Comparación de costo entre operadores**, que es el argumento de venta más fuerte pero el que más
   depende de tener volumen real medido.

---

## Supuestos declarados

Son cosas que hoy no están verificadas y que conviene confirmar con el primer cliente piloto:

- Que el cliente está dispuesto a corregir los datos **en Tiendanube** y no espera corregirlos dentro
  de IntegraLog. Si espera lo segundo, hace falta escritura hacia la API y cambia el alcance.
- Que el volumen declarado cabe cómodo en el límite de 2 llamadas por segundo por tienda que impone
  Tiendanube. Para 500 pedidos diarios sobra; para picos de Hot Sale hay que medirlo.
- Que una instancia por cliente es aceptable comercialmente. La alternativa —una sola instancia
  compartida— es más barata de operar pero más difícil de vender como "tu sistema".
