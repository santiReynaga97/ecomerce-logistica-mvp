# 07 — Convenciones de código

El objetivo de este documento es concreto: **que el código se entienda sin comentarios**, porque los
nombres, el tamaño de las unidades y la estructura ya dicen lo que hay que saber.

Un comentario que explica *qué* hace el código es la señal de que el código no lo dice. La respuesta
correcta casi siempre es extraer una función y ponerle ese comentario como nombre.

---

## Regla 1 · Un concepto, una palabra, en todas las capas

El término del [lenguaje del dominio](02-lenguaje-del-dominio.md) viaja sin traducirse.

| Capa | Cómo aparece `MotivoDeBloqueo.CodigoPostalInvalido` |
|---|---|
| Conversación con el cliente | "el código postal está mal" |
| Dominio | `MotivoDeBloqueo.CodigoPostalInvalido` |
| Base de datos | `bloqueos.motivo = 'codigo_postal_invalido'` |
| API | `{ "motivo": "codigo_postal_invalido" }` |
| Pantalla | "Código postal inválido" |

Cuando alguien reporta un problema con el código postal, `grep codigo_postal` encuentra todo lo
relacionado en un solo paso. Ese es el beneficio concreto, y se pierde entero si en alguna capa se
llama `zipError`.

---

## Regla 2 · Los nombres se leen como una afirmación

| En lugar de | Escribir | Por qué |
|---|---|---|
| `bool flag` | `bool TieneBloqueos` | Se lee `if (despacho.TieneBloqueos)`. |
| `bool check` | `bool EstaListoParaDespachar` | Se lee `if (despacho.EstaListoParaDespachar)`. |
| `bool valid` | `bool EsCodigoPostalArgentino` | Dice qué se validó. |
| `Process(x)` | `AbrirDespacho(pedido)` | Dice qué pasa. |
| `Update(d)` | `RegistrarCorreccionDeDatos(d)` | Dice por qué pasa. |
| `data`, `item`, `obj` | `despacho`, `pedido`, `bloqueo` | Nombra la cosa. |
| `list` | `despachosCriticos` | Nombra el criterio, no la estructura. |

Un booleano negado duplica el costo de leerlo. `if (!despacho.NoTieneBloqueos)` obliga a pensar dos
veces; `if (despacho.TieneBloqueos)`, ninguna.

---

## Regla 3 · Los métodos del dominio son verbos del negocio

El agregado expone las acciones que existen en la conversación real. No expone propiedades para que
otro las modifique.

```csharp
// Así no: el estado queda a merced de quien lo toque.
despacho.Estado = EstadoDeDespacho.Bloqueado;
despacho.Bloqueos.Add(new Bloqueo(MotivoDeBloqueo.DireccionIncompleta));

// Así sí: la invariante "bloqueado ⟺ tiene bloqueos" no se puede romper.
despacho.Bloquear(MotivoDeBloqueo.DireccionIncompleta, momento);
```

Los métodos del agregado en este proyecto:

```csharp
public sealed class Despacho
{
    public void Bloquear(MotivoDeBloqueo motivo, DateTimeOffset momento);
    public void ResolverBloqueo(MotivoDeBloqueo motivo, DateTimeOffset momento);
    public void MarcarDespachado(Seguimiento seguimiento, DateTimeOffset momento);
    public void MarcarEntregado(DateTimeOffset momento);
    public void Cancelar(DateTimeOffset momento);
    public void ActualizarNivelDeAtencion(NivelDeAtencion nivel, string motivo, DateTimeOffset momento);
}
```

Ninguno se llama `SetEstado`, `Update` ni `Save`. Cada uno nombra un hecho del negocio.

---

## Regla 4 · Extraer en vez de comentar

Este es el corazón de "autoexplicativo". El antes y el después:

```csharp
// ANTES — hace falta un comentario porque el código no se explica
public void Validar(Despacho despacho)
{
    // El CP argentino puede ser 4 dígitos (viejo) o formato CPA A1234BCD
    if (!Regex.IsMatch(despacho.Destino.CodigoPostal, @"^\d{4}$")
        && !Regex.IsMatch(despacho.Destino.CodigoPostal, @"^[A-Z]\d{4}[A-Z]{3}$"))
    {
        despacho.Bloquear(MotivoDeBloqueo.CodigoPostalInvalido, _reloj.Ahora);
    }

    // Sin teléfono la mayoría de los operadores no entrega
    if (string.IsNullOrWhiteSpace(despacho.Comprador.Telefono)
        || despacho.Comprador.Telefono.Length < 8)
    {
        despacho.Bloquear(MotivoDeBloqueo.SinTelefonoDeContacto, _reloj.Ahora);
    }
}
```

```csharp
// DESPUÉS — el comentario se convirtió en el nombre del tipo
public sealed class ElCodigoPostalEsArgentinoValido : ReglaDeValidacion
{
    private static readonly Regex FormatoAntiguo = new(@"^\d{4}$");
    private static readonly Regex FormatoCpa = new(@"^[A-Z]\d{4}[A-Z]{3}$");

    public override MotivoDeBloqueo Motivo => MotivoDeBloqueo.CodigoPostalInvalido;

    public override bool SeIncumple(Despacho despacho)
    {
        var codigoPostal = despacho.Destino.CodigoPostal;
        return !FormatoAntiguo.IsMatch(codigoPostal)
            && !FormatoCpa.IsMatch(codigoPostal);
    }
}

public sealed class HayTelefonoDeContacto : ReglaDeValidacion
{
    private const int LargoMinimoPlausible = 8;

    public override MotivoDeBloqueo Motivo => MotivoDeBloqueo.SinTelefonoDeContacto;

    public override bool SeIncumple(Despacho despacho) =>
        despacho.Comprador.Telefono is not { Length: >= LargoMinimoPlausible };
}
```

Qué se ganó:

- El nombre de la clase reemplazó al comentario y ahora **aparece en el stack trace** y en el nombre
  del test.
- `LargoMinimoPlausible` reemplazó al `8` suelto. El número mágico desapareció sin necesidad de
  explicarlo aparte.
- Agregar una regla nueva no obliga a tocar `Validar`.
- Cada regla se prueba sola.

El validador queda así, y no necesita un solo comentario:

```csharp
public sealed class ValidadorDeDatosDeEnvio
{
    private readonly IReadOnlyList<ReglaDeValidacion> _reglas;
    private readonly IRelojDelSistema _reloj;

    public void Validar(Despacho despacho)
    {
        foreach (var regla in _reglas)
        {
            if (regla.SeIncumple(despacho))
                despacho.Bloquear(regla.Motivo, _reloj.Ahora);
            else
                despacho.ResolverBloqueo(regla.Motivo, _reloj.Ahora);
        }
    }
}
```

---

## Regla 5 · Los comentarios que sí van

Se comenta el **por qué**, nunca el qué. Tres casos legítimos:

```csharp
// Tiendanube corta el webhook a los 3 segundos: acá sólo se persiste y se responde.
// Ver docs/03-especificacion-funcional.md CU-02.
```

```csharp
// Comparación de tiempo constante: una comparación normal filtra el secreto
// por diferencia en el tiempo de respuesta.
return CryptographicOperations.FixedTimeEquals(firmaEsperada, firmaRecibida);
```

```csharp
// Tiendanube manda 'city' con la localidad, no con el partido. No es un error de mapeo.
```

Todos explican algo que **no se puede deducir del código**: una restricción externa, una decisión de
seguridad, una rareza de un tercero.

---

## Regla 6 · Tamaño y forma

| Unidad | Límite | Qué hacer si se pasa |
|---|---|---|
| Método | ~20 líneas | Extraer con el nombre de lo que hace el bloque. |
| Clase | ~150 líneas | Tiene más de una responsabilidad. Partirla. |
| Parámetros | 3 | Agrupar en un value object que tenga nombre propio. |
| Dependencias de una clase | 4 | Está coordinando demasiado. |
| Anidamiento | 2 niveles | Usar cláusulas de guarda y salida temprana. |

Los límites son señales de revisión, no reglas para satisfacer una métrica. Un método de 25 líneas
lineales y legibles es mejor que cinco métodos de cinco líneas que obligan a saltar.

### Salida temprana antes que anidar

```csharp
// Así no
public void Procesar(EventoDeTienda evento)
{
    if (evento is not null)
    {
        if (evento.Tienda.EstaActiva)
        {
            if (evento.FirmaEsValida)
            {
                // el trabajo real, tres niveles adentro
            }
        }
    }
}

// Así sí
public void Procesar(EventoDeTienda evento)
{
    if (!evento.Tienda.EstaActiva) return;
    if (!evento.FirmaEsValida) return;

    // el trabajo real, al margen izquierdo
}
```

---

## Regla 7 · Que el tipo impida el error

Cuando el compilador puede prevenir un error, no se escribe una validación en tiempo de ejecución.

```csharp
// Así no: dos strings intercambiables sin que nadie se entere.
void AbrirDespacho(string tiendaId, string pedidoId)

// Así sí: invertir los argumentos no compila.
void AbrirDespacho(TiendaId tienda, PedidoExternoId pedido)
```

```csharp
// Así no: nada impide un despacho sin código de seguimiento.
public string? CodigoDeSeguimiento { get; set; }

// Así sí: si existe el Seguimiento, tiene código.
public sealed record Seguimiento(string Codigo, Uri Url, DateTimeOffset? UltimoMovimientoEl);
```

Reglas asociadas:

- `<Nullable>enable</Nullable>` y `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>` en todos los
  proyectos.
- Los identificadores del dominio son `readonly record struct`, no `string` ni `Guid` pelados.
- Las colecciones se exponen como `IReadOnlyList<T>`; modificarlas es responsabilidad del agregado.

---

## Regla 8 · Los tests se leen como la especificación

El nombre del test es la frase del criterio de aceptación, en español, y se corresponde uno a uno con
[03 — Especificación funcional](03-especificacion-funcional.md).

```csharp
public class ValidadorDeDatosDeEnvioTests
{
    [Fact]
    public void Un_despacho_sin_altura_en_la_direccion_queda_bloqueado_por_direccion_incompleta()

    [Fact]
    public void Un_despacho_con_todos_los_datos_queda_listo_para_despachar()

    [Fact]
    public void Se_registran_todos_los_motivos_que_aplican_y_no_solo_el_primero()

    [Fact]
    public void Al_corregirse_la_direccion_se_resuelve_ese_motivo_y_se_conservan_los_demas()
}
```

Cuando falla un test, el mensaje ya explica qué regla de negocio se rompió, sin abrir el archivo.

Estructura interna en tres bloques separados por una línea en blanco, sin comentarios `// Arrange`:

```csharp
[Fact]
public void Un_despacho_sin_altura_en_la_direccion_queda_bloqueado_por_direccion_incompleta()
{
    var despacho = UnDespacho.Con(new DireccionDeEntrega(calle: "Corrientes", altura: null));

    _validador.Validar(despacho);

    despacho.Bloqueos.Should().ContainSingle()
        .Which.Motivo.Should().Be(MotivoDeBloqueo.DireccionIncompleta);
}
```

`UnDespacho` es el constructor de datos de prueba (test data builder). Existe para que el test muestre
**sólo lo que importa para esa regla** y esconda el resto.

---

## Regla 9 · Los límites se verifican, no se confían

La dirección de dependencias de [04 — Arquitectura](04-arquitectura-y-modulos.md) se prueba:

```csharp
[Fact]
public void El_dominio_no_depende_de_infraestructura()
{
    var resultado = Types.InAssembly(typeof(Despacho).Assembly)
        .Should().NotHaveDependencyOnAny(
            "Microsoft.EntityFrameworkCore",
            "Microsoft.AspNetCore",
            "System.Net.Http")
        .GetResult();

    resultado.IsSuccessful.Should().BeTrue();
}
```

Una regla de arquitectura que depende de que alguien la recuerde en la revisión, no es una regla.

---

## Regla 10 · La historia se lee como el proyecto

Un repositorio que se muestra a un cliente se revisa por el `git log` antes que por el código. La
historia tiene que contar qué se decidió y por qué, no en qué orden se guardaron los archivos.

### Un commit, una rebanada

Un commit deja el árbol compilando y las pruebas en verde. Si no se puede revisar solo, no es un
commit: es un guardado. Nada de `wip`, `arreglos varios` ni `cambios`.

### Forma del mensaje

```
Verificar las convenciones con pruebas en vez de con disciplina

El checklist de revisión pedía que nadie usara las palabras prohibidas y que
cada criterio de aceptación tuviera su test. Las dos cosas dependían de que
alguien se acordara, así que se convirtieron en pruebas.

Corte: V1.a
Caso-de-uso: —

Co-Authored-By: Claude Opus 5 <noreply@anthropic.com>
```

- **Título:** español, imperativo, hasta 72 caracteres, sin punto final.
- **Cuerpo:** el *por qué*. El *qué* ya está en el diff.
- **Remolques** (*trailers*) `Corte:` y `Caso-de-uso:`, que hacen la historia consultable:

```bash
git log --grep "CU-02"        # todo lo que tocó el webhook
git log --grep "Corte: V1"    # el corte completo
```

### Ramas y integración

Ramas cortas, una por rebanada, nombradas `tipo/descripcion-en-kebab`: `feat/`, `fix/`, `docs/`,
`chore/`.

`main` se mantiene **lineal**. Al integrar: avance directo (*fast-forward*) si la rama trae un commit
bien escrito, o aplastado (*squash*) si trae arreglos intermedios. Sin commits de merge por rebanada:
son ruido que tapa la secuencia de decisiones.

### Etiquetas

Al cerrar cada corte se etiqueta. Así `git tag` responde "en qué punto estamos" sin abrir un archivo,
y `git log v0.1.0..HEAD` muestra exactamente lo que vino después.

| Corte | Etiqueta |
|---|---|
| V1 | `v0.1.0` |
| V2 | `v0.2.0` |
| V3 | `v0.3.0` |
| V4 | `v0.4.0` |
| V5 | `v0.5.0` |
| V6 | `v1.0.0` |

`v1.0.0` en V6 no es capricho: es el corte en el que el repositorio se puede mostrar e instalar, que
es lo que lo vuelve una pieza terminada.

---

## Checklist de revisión

Antes de dar por terminado un cambio:

- [ ] ¿Los nombres nuevos están en el [lenguaje del dominio](02-lenguaje-del-dominio.md)? Si son
      nuevos, ¿los agregué al glosario?
- [ ] ¿Hay algún comentario que explique *qué* hace el código? Extraerlo a un nombre.
- [ ] ¿Aparece alguna palabra de la lista de prohibidas?
- [ ] ¿Hay números o strings mágicos sin nombre?
- [ ] ¿Cada test se llama como su criterio de aceptación?
- [ ] ¿Alguna regla de negocio quedó en un controller, un componente React o un repositorio?
- [ ] ¿El diff se entiende sin que yo lo explique?
- [ ] ¿Actualicé [ESTADO.md](../ESTADO.md) si esto movió un caso de uso o una rebanada?

El último punto es el que más importa en este repositorio: es exactamente lo que va a hacer un
cliente potencial al abrirlo.
