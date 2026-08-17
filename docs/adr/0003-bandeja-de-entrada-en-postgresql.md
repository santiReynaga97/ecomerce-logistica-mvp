# ADR-0003 · Bandeja de entrada en PostgreSQL

**Estado:** aceptada · **Fecha:** 2026-08-17

## Contexto

El webhook tiene que responder en menos de 3 segundos, así que el procesamiento ocurre después. Eso
exige un lugar durable donde retener el trabajo pendiente.

El volumen es de decenas de eventos por minuto. Ya hay una base PostgreSQL en el sistema.

## Decisión

La bandeja de entrada es la tabla `eventos_de_tienda` en la misma base. El worker toma trabajo con:

```sql
SELECT * FROM eventos_de_tienda
WHERE estado = 'pendiente'
ORDER BY recibido_el
FOR UPDATE SKIP LOCKED
LIMIT 10;
```

`SKIP LOCKED` garantiza que dos workers nunca tomen el mismo evento. Los eventos tomados y no
confirmados vencen por `tomado_hasta` y vuelven a estar disponibles si el worker se cae.

Se guarda el **cuerpo crudo** del webhook en `jsonb`.

## Alternativas consideradas

**RabbitMQ, Azure Service Bus o SQS.** Son la respuesta correcta a decenas de miles de mensajes por
segundo, con enrutamiento y varios consumidores independientes. Acá agregarían un servicio más para
desplegar, monitorear y respaldar, y una transacción distribuida entre la cola y la base, a cambio de
capacidad que no se necesita.

**Cola en memoria.** Descartada de plano: una caída pierde eventos, y el requisito de CU-02 es cero
pérdida.

**Hangfire o Quartz.** Resuelven el trabajo en segundo plano pero traen su propio esquema y su propio
modelo mental. Para una sola tabla y tres tareas periódicas, es más peso que ayuda.

## Consecuencias

**A favor**

- Un solo servicio con estado que operar y respaldar.
- Persistir el evento y marcarlo procesado ocurre en la misma transacción que crear el despacho. No
  hay ventana de inconsistencia entre cola y base.
- Se inspecciona con SQL: "qué pasó con el pedido 1042" es una consulta.
- El cuerpo crudo permite reprocesar sin volver a pedirle nada a Tiendanube.

**En contra**

- Sondeo en lugar de notificación push. Con intervalo de 1 segundo, la latencia extra es irrelevante
  para este caso.
- Escala hasta donde escale una tabla PostgreSQL. Muy por encima del volumen previsto, pero es un techo.
- La purga de eventos procesados hay que programarla; una cola la haría sola.

## Señal que obligaría a revisarla

Que el sondeo o la contención de la tabla aparezcan como cuello de botella **medido**, o que aparezca
un segundo consumidor independiente de los mismos eventos. Ninguna de las dos está a la vista.
