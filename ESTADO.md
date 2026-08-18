# Estado del proyecto

**Última actualización:** 2026-08-18 · **Rama:** `feat/v1a-esqueleto-de-solucion`

Todo lo que está en [`docs/`](docs/) es diseño cerrado. Este archivo es lo contrario: es el único
documento que cambia en cada entrega. Si querés saber en qué punto está IntegraLog, se responde acá y
no hace falta abrir nada más.

---

## Cortes de entrega

Los seis cortes están definidos en [08 · Plan de entrega](docs/08-plan-de-entrega.md).

| Corte | Rebanada | Estado |
|---|---|---|
| **V1** · Un pedido llega y se ve | V1.a · Esqueleto de la solución y sonda de salud | ✅ hecho |
| | V1.b · Webhook con firma HMAC y bandeja de entrada | ⬜ pendiente |
| | V1.c · OAuth, worker y lista de despachos | ⬜ pendiente |
| **V2** · Los datos malos se detectan | | ⬜ pendiente |
| **V3** · No se pierde nada | | ⬜ pendiente |
| **V4** · El sistema avisa | | ⬜ pendiente |
| **V5** · El tablero se usa todos los días | | ⬜ pendiente |
| **V6** · Se puede mostrar y se puede instalar | | ⬜ pendiente |

---

## Casos de uso

Los criterios de aceptación están en
[03 · Especificación funcional](docs/03-especificacion-funcional.md). La columna **Criterios** cuenta
cuántos tiene cada uno y cuántos están cubiertos por una prueba que lo declara con
`[CriterioDeAceptacion]`.

| Caso de uso | Corte | Criterios | Estado | Dónde vive |
|---|---|---|---|---|
| CU-01 · Conectar tienda | V1.c | 0/5 | ⬜ pendiente | — |
| CU-02 · Registrar evento de tienda | V1.b | 0/5 | ⬜ pendiente | — |
| CU-03 · Abrir despacho | V1.c | 0/8 | ⬜ pendiente | — |
| CU-04 · Validar datos de envío | V2 | 0/5 | ⬜ pendiente | — |
| CU-05 · Evaluar vigilancia | V4 | 0/6 | ⬜ pendiente | — |
| CU-06 · Ver el tablero | V1.c y V5 | 0/7 | ⬜ pendiente | — |
| CU-07 · Reconciliar pedidos | V3 | 0/4 | ⬜ pendiente | — |
| CU-08 · Desconectar tienda | V3 | 0/3 | ⬜ pendiente | — |

Un caso de uso pasa a **hecho** cuando sus criterios están todos cubiertos y su nombre entra en
`CasosDeUsoImplementados`, dentro de `tests/IntegraLog.Convenciones.Tests`. A partir de ese momento la
cobertura completa deja de ser una intención y se vuelve obligatoria: si alguien cambia la redacción de
un criterio en la especificación, la prueba falla.

---

## Qué hay construido hoy

| Pieza | Estado |
|---|---|
| Esqueleto de los seis proyectos con la dirección de dependencias de [04](docs/04-arquitectura-y-modulos.md) | ✅ |
| Pruebas de arquitectura: dominio y aplicación sin infraestructura | ✅ |
| Pruebas de convenciones: palabras prohibidas y deriva de la especificación | ✅ |
| `GET /api/salud` con `200` / `503` contra PostgreSQL real | ✅ |
| PostgreSQL por `docker compose` | ✅ |
| Tablero React que consulta la salud del backend | ✅ |
| Webhook, bandeja de entrada, OAuth, worker, despachos | ⬜ |
| Integración continua en GitHub Actions | ⬜ |

---

## Bloqueado por afuera

Esto no se resuelve escribiendo código y frena el cierre de V1. Conviene arrancarlo cuanto antes,
porque tiene tiempo de espera.

| Qué falta | Para qué |
|---|---|
| Cuenta de Partner en Tiendanube y app creada | Obtener `client_id` y `client_secret` |
| Tienda demo | Poder generar un pedido real de punta a punta |
| Dirección pública para el webhook (`ngrok` o `cloudflared`) | Que Tiendanube pueda llegar a la máquina de desarrollo |

---

## Deuda asumida

Decisiones tomadas a sabiendas, cada una con la señal que obligaría a revisarla. No son olvidos: están
acá para que se vean.

| Decisión | Por qué | Cuándo se revisa |
|---|---|---|
| `RelojDelSistema` vive junto a su puerto en `Aplicacion` | Es la única implementación sin dependencia externa. La alternativa era duplicarla en los dos anfitriones o crear un proyecto más. | Si aparece una segunda implementación de puerto sin infraestructura. |
| El tablero no tiene pruebas automatizadas | Se asumió cuando era una pantalla sin lógica. **La señal ya se disparó**: al separar el transporte aparecieron una verificación de tipo en runtime y una cancelación, las dos probables sin navegador. | Decisión pendiente: montar Vitest o esperar a V1.c. |
| La cobertura de criterios sólo se exige en los casos de uso ya cerrados | Exigirla sobre lo no implementado dejaría la suite en rojo permanente, y una suite siempre roja no la mira nadie. | Nunca: la lista crece sola a medida que se cierra cada caso de uso. |

---

## Registro de cambios de definición

Cambios a la especificación posteriores a su cierre. Los cambios de arquitectura no van acá: van a un
[ADR](docs/adr/) nuevo que reemplaza al anterior.

| Fecha | Qué cambió | Por qué |
|---|---|---|
| 2026-08-18 | `docs/04` suma `IntegraLog.Convenciones.Tests` a la lista de proyectos de pruebas | Las reglas de nombres y la cobertura de criterios necesitaban un lugar propio; no pertenecen a la prueba de una capa. |
| 2026-08-18 | `docs/02` suma el puerto `IEstadoDeLaBaseDeDatos` | Lo pide `GET /api/salud`, que ya estaba en el contrato de `docs/06`. |
