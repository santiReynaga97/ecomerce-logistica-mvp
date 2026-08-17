# 06 — Contratos

Dos contratos importan: el que **consumimos** de Tiendanube y el que **exponemos** al tablero.

Los datos de la sección de Tiendanube están verificados contra la documentación oficial
(<https://tiendanube.github.io/api-documentation/>) y son los que condicionan el diseño. No son
supuestos.

---

## Parte 1 · Lo que consumimos de Tiendanube

### Autenticación

| Aspecto | Valor |
|---|---|
| Autorización | `https://www.tiendanube.com/apps/{app_id}/authorize` |
| Intercambio de token | `POST https://www.tiendanube.com/apps/authorize/token` |
| Cuerpo del intercambio | `client_id`, `client_secret`, `grant_type=authorization_code`, `code` |
| Vida del código de autorización | 5 minutos |
| Vida del `access_token` | **No expira.** Se invalida al reemitirlo o al desinstalar la app. |
| Identificador de tienda | `user_id` de la respuesta. Es el `store_id` de la URL de la API. |

Consecuencia de diseño: **no hay refresh token que manejar**. Lo que sí hay que manejar es la
revocación, y la única forma de enterarse es el webhook `app/uninstalled` o un `401` en la próxima
llamada. Ambos caminos están cubiertos en CU-08.

### Llamadas a la API

| Aspecto | Valor |
|---|---|
| Base | `https://api.tiendanube.com/2025-03/{store_id}` |
| Autorización | `Authorization: Bearer {access_token}` |
| `User-Agent` | **Obligatorio.** Formato `NombreApp (contacto@email.com)`. Sin él, `400`. |
| `Content-Type` en escritura | `application/json; charset=utf-8`. Sin él, `415`. |
| Paginación | `page` (base 1) y `per_page` (máximo 200) |
| Total de resultados | Header `x-total-count` |
| Navegación | Header `Link` |

### Límite de llamadas

Balde con fuga (*leaky bucket*), **por combinación tienda + app**:

| Aspecto | Valor |
|---|---|
| Capacidad | 40 llamadas |
| Ritmo de vaciado | 2 por segundo |
| Planes Next/Evolution | 10× ese límite |
| Al excederlo | `429` |
| Headers | `x-rate-limit-limit`, `x-rate-limit-remaining`, `x-rate-limit-reset` (ms) |

Consecuencia de diseño: `ILimitadorDeRitmo` mantiene el ritmo **por tienda**, no global, y lee
`x-rate-limit-remaining` de cada respuesta para frenar antes de chocar. La reconciliación por lotes y
el procesamiento en vivo comparten el mismo limitador; si no, se pisan.

### Webhooks

| Aspecto | Valor |
|---|---|
| Firma | Header `x-linkedstore-hmac-sha256` |
| Algoritmo | HMAC-SHA256, clave = `client_secret` de la app, mensaje = **cuerpo crudo** |
| Timeout | **3 segundos** para responder `2XX` |
| Reintentos | Inmediato, luego ~5, ~10 y ~15 minutos, luego retroceso exponencial (×1,4) durante 48 h |
| Máximo | 16 intentos |
| Corte | Cualquier `2XX` detiene los reintentos |

Dos detalles que cuestan caro si se descubren tarde:

1. La firma se calcula sobre el **cuerpo crudo**, antes de deserializar. Si el framework reserializa,
   la firma no valida nunca. En ASP.NET Core hay que habilitar el buffering y leer el body como bytes.
2. Algunos frameworks reescriben el header como `HTTP_X_LINKEDSTORE_HMAC_SHA256`. La lectura debe
   contemplar ambas formas.

### Eventos a los que nos suscribimos

| Evento | Qué provoca |
|---|---|
| `order/paid` | Abrir despacho. Es el disparador principal: antes del pago no hay nada que despachar. |
| `order/updated` | Revalidar el despacho, típicamente porque se corrigieron los datos. |
| `order/cancelled` | Pasar el despacho a `Cancelado`. |
| `order/fulfilled` | Marcar despachado si el cliente todavía opera fuera de IntegraLog. |
| `app/uninstalled` | Revocar la conexión y borrar el token. |

Disponibles y **no** usados en el MVP: `order/created`, `order/packed`, `order/edited`, `order/voided`,
`order/pending`, `order/unpacked`, y toda la familia `fulfillment_order/*`. Se descartan porque la
torre de control no necesita esa granularidad todavía; `fulfillment_order/*` entra cuando se integre
un operador real.

### Escritura hacia la tienda — fuera del MVP

La API permite devolver estado y seguimiento:

```
PATCH /orders/{order_id}/fulfillment-orders/{id}
POST  /orders/{order_id}/fulfillment-orders/{id}/tracking-events
```

Estados posibles: `UNPACKED`, `PACKED`, `DISPATCHED`, `READY_FOR_PICKUP`, `DELIVERED`.

Está documentado acá porque es el siguiente paso del roadmap y porque conviene que el modelo de datos
ya sea compatible. En v0.1 **no se escribe nada** hacia Tiendanube: sin operador logístico real no hay
tracking que informar.

---

## Parte 2 · Lo que exponemos al tablero

REST sobre JSON. Todos los nombres de campo en `snake_case` con el vocabulario del dominio, iguales a
los de la base de datos y a los del código.

### `GET /api/despachos`

Parámetros: `estado`, `nivel_de_atencion`, `motivo_de_bloqueo`, `numero_de_pedido`, `pagina`,
`por_pagina` (máximo 100).

```json
{
  "total": 1284,
  "pagina": 1,
  "por_pagina": 50,
  "despachos": [
    {
      "id": "b2f1...",
      "numero_de_pedido": "#1042",
      "estado": "bloqueado",
      "nivel_de_atencion": "critico",
      "motivo_de_atencion": "Bloqueado hace más de 3 días",
      "comprador": { "nombre": "Ana Gómez", "telefono": null },
      "destino": {
        "calle": "Corrientes",
        "altura": null,
        "localidad": "CABA",
        "provincia": "Ciudad Autónoma de Buenos Aires",
        "codigo_postal": "C1043"
      },
      "bloqueos": [
        { "motivo": "direccion_incompleta",      "detectado_el": "2026-08-14T10:12:00Z" },
        { "motivo": "sin_telefono_de_contacto",  "detectado_el": "2026-08-14T10:12:00Z" }
      ],
      "seguimiento": null,
      "url_en_tiendanube": "https://midemo.mitiendanube.com/admin/orders/1032745",
      "creado_el": "2026-08-14T10:11:58Z"
    }
  ]
}
```

Orden por defecto: `nivel_de_atencion` descendente, luego `creado_el` ascendente. Lo más urgente y más
viejo primero.

`url_en_tiendanube` la calcula el backend. Sin ese enlace el operador tiene que buscar el pedido a
mano, y ahí se pierde la mitad del ahorro de tiempo que promete el producto.

### `GET /api/despachos/resumen`

```json
{
  "por_nivel_de_atencion": { "normal": 1180, "requiere_atencion": 72, "critico": 32 },
  "por_estado": { "recibido": 12, "bloqueado": 104, "listo_para_despachar": 88,
                  "despachado": 940, "entregado": 132, "cancelado": 8 },
  "motivos_de_bloqueo_mas_frecuentes": [
    { "motivo": "sin_telefono_de_contacto", "cantidad": 41 },
    { "motivo": "direccion_incompleta",     "cantidad": 38 }
  ]
}
```

`motivos_de_bloqueo_mas_frecuentes` es lo que convierte el tablero en un argumento de venta: le muestra
al cliente que el 32% de sus pedidos se traban por la misma causa, y eso se arregla una sola vez en el
checkout.

### `GET /api/despachos/{id}`

El detalle, incluyendo el historial de bloqueos con `resuelto_el`.

### `POST /webhooks/tiendanube`

Sin autenticación por API key: la autenticidad la da la firma HMAC.

| Respuesta | Cuándo |
|---|---|
| `200` | Firma válida y evento persistido. También cuando la tienda está revocada. |
| `401` | Firma inválida o ausente. |
| `503` | No se pudo persistir. Provoca reintento de Tiendanube, que es lo deseado. |

### `GET /api/salud`

Para monitoreo. Reporta base de datos, tamaño de la bandeja de entrada y antigüedad del evento
pendiente más viejo.

### Errores

Formato `application/problem+json` (RFC 7807) en todos los casos:

```json
{
  "type": "https://integralog.dev/errores/tienda-no-conectada",
  "title": "La tienda no está conectada",
  "status": 409,
  "detail": "La conexión fue revocada el 2026-08-10."
}
```

---

## Versionado

Mientras haya un solo consumidor —el tablero propio— la API cambia junto con él y no se versiona.
Cuando exista un segundo consumidor (una app del cliente, una integración con su ERP) se congela como
`/api/v1`. Versionar antes de tener a quién no romperle nada es costo sin beneficio.
