# IntegraLog — instrucciones del repositorio

Torre de control de despachos para tiendas de Tiendanube. .NET 8 + React/TypeScript + PostgreSQL.

## Antes de escribir código

La especificación está cerrada y **manda sobre la improvisación**. Leer en este orden:

0. [ESTADO.md](ESTADO.md) — en qué punto está el proyecto y qué está bloqueado. Es lo único que cambia
   seguido.
1. [docs/02-lenguaje-del-dominio.md](docs/02-lenguaje-del-dominio.md) — obligatorio siempre.
2. [docs/03-especificacion-funcional.md](docs/03-especificacion-funcional.md) — el caso de uso que se
   está implementando.
3. [docs/07-convenciones-de-codigo.md](docs/07-convenciones-de-codigo.md) — cómo se escribe acá.

Si un cambio contradice la especificación, **plantearlo antes de implementarlo**. Cambiar el código sin
cambiar el documento rompe lo que este repositorio demuestra.

## Reglas que no se negocian

- **Los nombres del dominio están en español y no se traducen.** `Despacho`, `MotivoDeBloqueo`,
  `NivelDeAtencion`. El andamiaje técnico va en inglés (`DbContext`, `Repository`). Ver
  [ADR-0002](docs/adr/0002-nombres-de-dominio-en-espanol.md).
- **Un concepto, una palabra, en todas las capas.** El mismo término en la conversación, el código, la
  base de datos, la API y la pantalla.
- **Sin comentarios que expliquen qué hace el código.** Si hace falta uno, extraer y usarlo como nombre.
  Sí van los que explican *por qué*: una restricción de la plataforma, una decisión de seguridad, una
  rareza de un tercero.
- **Palabras prohibidas:** `Manager`, `Helper`, `Util`, `Service` de dominio, `Data`, `Info`, `flag`,
  `check`, `temp`, `aux`.
- **El dominio no referencia infraestructura.** Ni EF Core, ni `HttpClient`, ni ASP.NET. Hay una prueba
  de arquitectura que lo verifica; si falla, se arregla el código, no la prueba.
- **Nada de `DateTime.UtcNow` directo.** Siempre `IRelojDelSistema`, para poder probar las reglas de
  tiempo.
- **Cada test se llama como su criterio de aceptación**, en español, tal como está redactado en la
  especificación funcional.

## Restricciones externas que hay que respetar

Verificadas contra la documentación oficial de Tiendanube. Están en
[docs/06-contratos.md](docs/06-contratos.md).

- El webhook debe responder **antes de 3 segundos**. Nunca llamar a la API de Tiendanube dentro del
  request del webhook.
- La firma HMAC-SHA256 se calcula sobre el **cuerpo crudo**, antes de deserializar. Header
  `x-linkedstore-hmac-sha256` (algunos frameworks lo reescriben como
  `HTTP_X_LINKEDSTORE_HMAC_SHA256`).
- Límite de llamadas: **2 por segundo** por tienda, con balde de 40. Siempre pasar por
  `ILimitadorDeRitmo`.
- El header `User-Agent` es obligatorio en toda llamada a la API, o devuelve `400`.
- Los tokens de acceso **no expiran**; se invalidan al desinstalar. No hay refresh token que manejar.

## Cómo se trabaja un cambio

1. Identificar el caso de uso afectado en la especificación funcional.
2. Escribir primero los tests con el nombre del criterio de aceptación.
3. Implementar.
4. Verificar el checklist de revisión de
   [docs/07-convenciones-de-codigo.md](docs/07-convenciones-de-codigo.md).
5. Si aparece un término nuevo del dominio, **agregarlo al glosario** en el mismo cambio.
6. Actualizar [ESTADO.md](ESTADO.md) si el cambio movió una rebanada o un caso de uso.
7. Escribir el commit según la regla 10 de
   [docs/07-convenciones-de-codigo.md](docs/07-convenciones-de-codigo.md): título en español, cuerpo
   con el *por qué* y remolques `Corte:` y `Caso-de-uso:`.

## Autorizaciones

No crear commits, ramas ni pull requests sin pedido explícito. No agregar dependencias de producción
sin justificarlas antes.
