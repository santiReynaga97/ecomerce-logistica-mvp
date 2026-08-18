# IntegraLog

**Torre de control de despachos para tiendas de Tiendanube.**
Detecta los pedidos con datos mal cargados *antes* de que el operador logístico los rechace, y marca
los que se están demorando antes de que el comprador reclame.

> **Estado:** especificación cerrada, implementación en curso.
> El diseño completo está en [`docs/`](docs/) y se escribió antes que el código, a propósito.

---

## El problema

Una tienda que despacha 200 pedidos por día trabaja así: exporta a Excel, corrige direcciones a mano,
carga los envíos en el sitio del operador y se entera de los problemas cuando el comprador escribe
enojado.

Dos cosas fallan siempre:

1. **Los datos malos se descubren tarde.** Una dirección sin altura o un código postal inexistente
   aparecen cuando el operador rechaza el envío, con el pedido ya prometido.
2. **Nadie mira los pedidos quietos.** El sistema de alerta es el reclamo.

## Qué hace IntegraLog

- Se conecta a la tienda y recibe cada pedido apenas se paga.
- **Valida los datos de envío** y dice exactamente qué falta: `direccion_incompleta`,
  `codigo_postal_invalido`, `sin_telefono_de_contacto`.
- **Vigila** los despachos y los marca en amarillo o rojo según cuánto llevan trabados o sin moverse.
- Muestra todo en un tablero ordenado por urgencia, con enlace directo al pedido para corregirlo.

Y una pantalla que suele ser la que más impacta: **cuáles son los motivos de bloqueo más frecuentes**.
Cuando un cliente ve que un tercio de sus pedidos se traba por la misma causa, eso se arregla una sola
vez en el checkout.

---

## Cómo está construido

.NET 8 y React con TypeScript sobre PostgreSQL. Un solo desplegable más un worker en segundo plano.
Sin microservicios, sin broker de mensajes: para 500 pedidos diarios y un operador, no se justifican.
Las razones están escritas, no supuestas — ver [ADR-0001](docs/adr/0001-monolito-modular-con-worker.md).

La restricción que define la arquitectura es de la plataforma: **Tiendanube corta el webhook a los 3
segundos**. El endpoint sólo verifica la firma, persiste el evento y responde; todo lo demás ocurre
después, en el worker.

```
Tiendanube ──webhook──▶  verificar firma · persistir · responder 200   (< 500 ms)
                                        │
                              bandeja de entrada
                                        │
                         worker ──▶ abrir despacho
                                 ──▶ validar datos de envío
                                 ──▶ evaluar vigilancia
                                        │
                                    tablero
```

---

## El método

Este repositorio es, sobre todo, una muestra de **cómo trabajo**: la especificación primero, decisiones
argumentadas y un vocabulario único que atraviesa todas las capas.

El principio que ordena todo lo demás:

> Si el cliente lo llama "despacho", el código lo llama `Despacho`.
> Ni `Shipment`, ni `OrderDto`, ni `FulfillmentEntity`.

Ese término viaja sin traducirse por el dominio, la base de datos, la API y la pantalla. Cuando alguien
reporta un problema con el código postal, `grep codigo_postal` encuentra todo lo relacionado en un solo
paso.

De ahí sale el resto: nombres que se leen como afirmaciones, reglas de negocio que son clases con
nombre propio, tests que se llaman como su criterio de aceptación, y **cero comentarios que expliquen
qué hace el código** — si hace falta uno, es que el nombre estaba mal elegido.

Un ejemplo, del documento de convenciones:

```csharp
// En vez de un comentario "el CP puede ser 4 dígitos o formato CPA A1234BCD":
public sealed class ElCodigoPostalEsArgentinoValido : ReglaDeValidacion
{
    public override MotivoDeBloqueo Motivo => MotivoDeBloqueo.CodigoPostalInvalido;

    public override bool SeIncumple(Despacho despacho) => ...
}
```

El comentario se convirtió en el nombre de la clase. Ahora aparece en el stack trace, en el nombre del
test y en el mensaje que ve el operador.

---

## Documentación

| Documento | Qué contiene |
|---|---|
| [01 · Problema y alcance](docs/01-problema-y-alcance.md) | Quién tiene el problema, cómo se mide el éxito, qué queda afuera y por qué |
| [02 · Lenguaje del dominio](docs/02-lenguaje-del-dominio.md) | El glosario que gobierna todo el código |
| [03 · Especificación funcional](docs/03-especificacion-funcional.md) | Ocho casos de uso con criterios de aceptación verificables |
| [04 · Arquitectura y módulos](docs/04-arquitectura-y-modulos.md) | Módulos, dirección de dependencias, resiliencia |
| [05 · Modelo de datos](docs/05-modelo-de-datos.md) | Tablas, invariantes, índices y por qué cada uno |
| [06 · Contratos](docs/06-contratos.md) | Integración con Tiendanube y API del tablero |
| [07 · Convenciones de código](docs/07-convenciones-de-codigo.md) | Cómo se escribe código que no necesita comentarios |
| [08 · Plan de entrega](docs/08-plan-de-entrega.md) | Seis cortes verticales, el de mayor riesgo primero |

**Decisiones de arquitectura**

- [ADR-0001 · Monolito modular con worker](docs/adr/0001-monolito-modular-con-worker.md)
- [ADR-0002 · Nombres del dominio en español](docs/adr/0002-nombres-de-dominio-en-espanol.md)
- [ADR-0003 · Bandeja de entrada en PostgreSQL](docs/adr/0003-bandeja-de-entrada-en-postgresql.md)
- [ADR-0004 · Idempotencia por refresco y marca de agua](docs/adr/0004-idempotencia-por-refresco-y-marca-de-agua.md)

Cada ADR incluye las alternativas descartadas y **la señal que obligaría a revisar la decisión**. Una
decisión sin condición de revisión es una opinión disfrazada.

---

## Estado de avance

- [x] Especificación funcional y técnica
- [ ] V1 · Un pedido llega y se ve — *en curso: esqueleto y sonda de salud listos*
- [ ] V2 · Los datos malos se detectan
- [ ] V3 · No se pierde nada
- [ ] V4 · El sistema avisa
- [ ] V5 · El tablero se usa todos los días
- [ ] V6 · Demo pública e instalación en dos comandos

El detalle fino —qué caso de uso está hecho, qué falta y qué está bloqueado por afuera— vive en
[ESTADO.md](ESTADO.md), que es el único documento que cambia en cada entrega. El plan de los seis
cortes está en [08 · Plan de entrega](docs/08-plan-de-entrega.md).

---

## Cómo correrlo localmente

Requiere Docker, .NET 8 y Node 22.12 o superior. La versión de .NET la fija `global.json` y la de
Node está declarada en `package.json` y `.nvmrc`, así que ninguna de las dos depende de lo que tengas
instalado por defecto.

```bash
docker compose up -d                       # PostgreSQL en localhost:5432
dotnet test IntegraLog.sln                 # arquitectura, convenciones y casos de uso
dotnet run --project src/IntegraLog.Api    # http://localhost:5080

cd src/integralog.web && npm install && npm run dev   # http://localhost:5173
```

Si el puerto 5432 ya está ocupado por otro PostgreSQL, se mueve con `PUERTO_POSTGRES` en un archivo
`.env`, sin tocar el repositorio.

`GET /api/salud` devuelve `200` si la base responde y `503` si no, y el tablero lo muestra con un
semáforo. Es la comprobación más barata de que todo quedó bien enchufado de punta a punta.

---

## Trabajo a medida

Este MVP resuelve el problema común a cualquier tienda con volumen. En la práctica cada operación tiene
lo suyo: reglas de despacho propias, un ERP con el que hay que hablar, un depósito con su circuito,
condiciones distintas por operador logístico.

Ese es exactamente el trabajo que hago: tomar este núcleo y adaptarlo a cómo trabaja tu empresa, con la
misma disciplina que se ve en estos documentos.

**Santiago Reynaga** — CABA, Argentina
📧 santi.reynaga.97@gmail.com

---

## Licencia

MIT. Ver [LICENSE](LICENSE).
