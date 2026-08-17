# ADR-0002 · Nombres del dominio en español

**Estado:** aceptada · **Fecha:** 2026-08-17

## Contexto

El dominio es logística de e-commerce argentino. Los usuarios, el cliente que paga y quien desarrolla
hablan español. Los términos del negocio —despacho, bulto, código postal, comprador— tienen un
significado preciso en la operación real que no se conserva al traducirlos: `Package` no es `Bulto`,
y `Address` no distingue el domicilio de entrega del de facturación como sí lo hace la conversación.

La convención por defecto en C# es nombrar todo en inglés.

## Decisión

Los conceptos del **dominio** se nombran en español. El **andamiaje técnico** se nombra en inglés.

| Qué | Idioma | Ejemplo |
|---|---|---|
| Entidades, value objects, enums, casos de uso, reglas | Español | `Despacho`, `MotivoDeBloqueo`, `AbrirDespacho` |
| Tipos de framework y patrones universales | Inglés | `DbContext`, `IHostedService`, `Repository` |
| Identificadores de terceros | Como los publica el tercero | `access_token`, `x-linkedstore-hmac-sha256` |

La misma palabra se usa en la conversación con el cliente, la especificación, el código, la base de
datos, la API y la pantalla. Sin traducción en ninguna frontera.

## Alternativas consideradas

**Todo en inglés.** Es la convención dominante y facilita incorporar gente que no habla español. Se
descarta porque introduce una traducción permanente en el punto exacto donde se producen los
malentendidos caros: la conversación entre quien conoce la operación y quien escribe el código.

**Español en el dominio, inglés en la base de datos.** Se descarta porque rompe el beneficio principal:
que `grep codigo_postal` encuentre todo lo relacionado en un solo paso.

## Consecuencias

**A favor**

- Cero traducción entre lo que dice el cliente y lo que dice el código. Un reclamo por teléfono se
  ubica en el código de forma directa.
- Los nombres de los tests son frases en español que el cliente puede leer y validar.
- Los mensajes de error y los stack traces mencionan conceptos del negocio.

**En contra**

- Aparecen frases mixtas: `IRepositorioDeDespachos`, `DespachoDbContext`. Es incómodo a la vista y se
  acepta a cambio de la consistencia del vocabulario de negocio.
- Un desarrollador que no hable español tarda más en entrar.
- Se pierden algunas convenciones automáticas de herramientas que asumen inglés.

## Señal que obligaría a revisarla

Que se sume a colaborar alguien que no hable español, o que el producto apunte a un mercado
no hispanohablante. En ese caso el cambio es un renombrado masivo asistido por el compilador: costoso
pero mecánico y de bajo riesgo. La decisión es reversible.
