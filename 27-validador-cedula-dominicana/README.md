# 27 - Validador de cédula dominicana

## Enunciado
> Escribe una librería con tests que valide la cédula dominicana:
> - Tiene 11 dígitos; se acepta con guiones (`001-1234567-3`) o sin ellos (`00112345673`), y con espacios alrededor.
> - El último dígito es el verificador y se calcula con el algoritmo de Luhn sobre los 10 primeros.
> - Si no es válida, hay que decir el motivo: vacía, caracteres no válidos, longitud incorrecta o dígito verificador.
> - Debe poder normalizarse (solo dígitos, para guardar) y formatearse (`001-1234567-3`, para mostrar).
> - Debe poder usarse en los modelos de una API o de MVC.
> - Tests con `[Theory]` que cubran los casos borde.

Librería `CedulaDominicana` sin paquetes (clase estática `ValidadorCedula` y atributo `[Cedula]`), una consola de demo y 60 tests. Todos los números son de ejemplo, calculados con el algoritmo: no son de personas reales.

## Copiar y pegar en 4 pasos
1. Copia [ValidadorCedula.cs](src/CedulaDominicana/ValidadorCedula.cs) (y [CedulaAttribute.cs](src/CedulaDominicana/CedulaAttribute.cs) si vas a validar DTOs) a tu proyecto, por ejemplo en `Application/Comun/`, y cambia el `namespace`.
2. En el DTO: `[Required(ErrorMessage = "La cédula es obligatoria.")] [Cedula] public string Cedula { get; set; } = string.Empty;`. Con `[ApiController]` la API responde 400 sola con el motivo en `errors.Cedula`. Si usas FluentValidation, copia el bloque de "Usarlo en una API".
3. Antes de guardar: `cliente.Cedula = ValidadorCedula.Normalizar(dto.Cedula);` (11 dígitos, `char(11)` en la base); para mostrar: `ValidadorCedula.Formatear(cliente.Cedula)`.
4. Copia los tests de [ValidadorCedulaTests.cs](tests/CedulaDominicana.Tests/ValidadorCedulaTests.cs) que apliquen y corre `dotnet test`.

## Archivos clave
| Archivo | Para qué sirve | Qué tocar si lo reutilizo |
|---|---|---|
| [src/CedulaDominicana/ValidadorCedula.cs](src/CedulaDominicana/ValidadorCedula.cs) | `EsValida`, `Validar` (motivo y mensaje), `CalcularDigitoVerificador`, `Normalizar` y `Formatear`. | El PASO 4 (formato de los guiones) y los mensajes. |
| [src/CedulaDominicana/CedulaAttribute.cs](src/CedulaDominicana/CedulaAttribute.cs) | `[Cedula]` para DTOs: deja pasar null/vacío (eso lo decide `[Required]`) y devuelve el motivo exacto. | El mensaje por defecto. |
| [src/CedulaDominicana.Demo/Program.cs](src/CedulaDominicana.Demo/Program.cs) | Consola: valida las cédulas que le pases o muestra un ejemplo de cada caso. | Nada. |
| [tests/CedulaDominicana.Tests/ValidadorCedulaTests.cs](tests/CedulaDominicana.Tests/ValidadorCedulaTests.cs) | 50 casos con `[Theory]` + `[InlineData]`: válidas, null, vacía, letras, 10 y 12 dígitos, guiones, verificador, formato. | Tus casos. |
| [tests/CedulaDominicana.Tests/CedulaAttributeTests.cs](tests/CedulaDominicana.Tests/CedulaAttributeTests.cs) | 10 casos del atributo con `Validator.TryValidateObject` (lo mismo que corre ASP.NET Core). | Tu DTO. |

### El algoritmo paso a paso (ejemplo `001-1234567-3`)
1. Quitar los guiones y separar: los 10 primeros (`0011234567`) y el verificador (`3`).
2. Multiplicar cada uno de los 10 dígitos por su peso: 1, 2, 1, 2... empezando por la izquierda.
3. Si el producto tiene dos cifras, sumarlas (10 → 1 + 0 = 1; 14 → 1 + 4 = 5). Es lo mismo que restarle 9.
4. Sumar todo: 27.
5. Verificador = (10 − suma % 10) % 10 = (10 − 7) % 10 = **3**. Coincide con el último dígito: la cédula es válida.

| Posición | Dígito | Peso | Producto | Ajuste |
|---|---|---|---|---|
| 1 | 0 | 1 | 0 | 0 |
| 2 | 0 | 2 | 0 | 0 |
| 3 | 1 | 1 | 1 | 1 |
| 4 | 1 | 2 | 2 | 2 |
| 5 | 2 | 1 | 2 | 2 |
| 6 | 3 | 2 | 6 | 6 |
| 7 | 4 | 1 | 4 | 4 |
| 8 | 5 | 2 | 10 | 1 (1 + 0) |
| 9 | 6 | 1 | 6 | 6 |
| 10 | 7 | 2 | 14 | 5 (1 + 4) |
| | | | **Suma** | **27** |

- El `% 10` del final hace falta cuando la suma ya es múltiplo de 10: `000-0000019-0` suma 10 y su verificador es 0, no 10.
- Es el mismo Luhn de las tarjetas de crédito: detecta cualquier dígito mal escrito (`101-1234567-3`) y casi todos los pares de dígitos vecinos cambiados de lugar (`001-2134567-3`); no detecta 09 ↔ 90.
- En código: `var digito = texto[i] - '0';` convierte el carácter en número sin `int.Parse`.

### Formatos aceptados y rechazados
| Entrada | Resultado | Motivo (`MotivoRechazo`) |
|---|---|---|
| `001-1234567-3`, `00112345673`, `"  001-1234567-3  "` | Válida | `Ninguno` |
| `null`, `""`, `"   "` | No válida | `Vacia` |
| `001-12A4567-3`, `001 1234567 3`, `００１１２３４５６７３` | No válida | `CaracteresNoValidos` (solo números ASCII y guiones) |
| `0011234567` (10), `001123456734` (12) | No válida | `LongitudIncorrecta` |
| `0011-234567-3`, `001-12345673` | No válida | `GuionesMalPuestos` (decisión: solo 3-7-1 o sin guiones) |
| `001-1234567-4` | No válida | `DigitoVerificadorIncorrecto` |

Si el enunciado acepta guiones o espacios en cualquier lugar, borra el PASO 4 de `Validar` y valida `Normalizar(cedula)`.

### Cédulas reales que no cumplen el verificador
- Hay cédulas reales, sobre todo antiguas, cuyo último dígito no cumple el algoritmo. Un validador de producción no las rechaza a ciegas: lleva una lista de excepciones o confirma contra la Junta Central Electoral (JCE), que es la fuente oficial.
- El dígito verificador solo dice que el número está bien escrito, no que la persona exista ni que la cédula sea de quien la presenta.
- En producción: formato + Luhn como primer filtro (barato, en el front y en la API) y la confirmación de existencia y nombre contra el servicio de la JCE o el maestro de clientes de la institución.

### Usarlo en una API
Atributo en el DTO (ASP.NET Core o MVC; en MVC valida solo en el servidor, porque el atributo no trae validación del navegador):
```csharp
[Required(ErrorMessage = "La cédula es obligatoria.")]
[Cedula]                       // 400 con el motivo exacto; [Cedula(ErrorMessage = "...")] para un texto propio
public string Cedula { get; set; } = string.Empty;
```

FluentValidation 11.12.0 (con `Cascade(CascadeMode.Stop)` para no mostrar "obligatoria" y "no es válida" a la vez):
```csharp
RuleFor(x => x.Cedula)
    .Cascade(CascadeMode.Stop)
    .NotEmpty().WithMessage("La cédula es obligatoria.")
    .Must(ValidadorCedula.EsValida).WithMessage("La cédula no es válida.");

// Variante con el motivo exacto:
RuleFor(x => x.Cedula).Custom((cedula, contexto) =>
{
    var resultado = ValidadorCedula.Validar(cedula);
    if (!resultado.EsValida) contexto.AddFailure(resultado.Mensaje);
});
```

Minimal API (sin atributos):
```csharp
app.MapPost("/api/clientes", (CrearClienteDto dto) =>
    ValidadorCedula.Validar(dto.Cedula) is { EsValida: false } r
        ? Results.ValidationProblem(new Dictionary<string, string[]> { ["cedula"] = [r.Mensaje] })
        : Results.Ok(new { cedula = ValidadorCedula.Normalizar(dto.Cedula) }));
```

En la base: `Cedula char(11) NOT NULL` con índice único (en EF Core: `.HasMaxLength(11).IsFixedLength()` y `HasIndex(c => c.Cedula).IsUnique()`), y si quieres un seguro más en SQL Server: `CHECK (Cedula NOT LIKE '%[^0-9]%')`.

La misma regla en el front (TypeScript, para Angular o React; en JavaScript `\d` solo acepta 0-9):
```ts
export function esCedulaValida(valor: string | null | undefined): boolean {
  const texto = (valor ?? '').trim();
  if (!/^(\d{11}|\d{3}-\d{7}-\d)$/.test(texto)) return false;   // 11 dígitos o 001-1234567-3
  const d = texto.replace(/-/g, '');
  let suma = 0;
  for (let i = 0; i < 10; i++) {
    const producto = Number(d[i]) * (i % 2 === 0 ? 1 : 2);
    suma += producto > 9 ? producto - 9 : producto;
  }
  return (10 - (suma % 10)) % 10 === Number(d[10]);
}
```

## Si da error
| Error | Causa | Solución |
|---|---|---|
| La cédula se guarda como `112345673` (sin los ceros de adelante) | Se usó `long`, `int` o `decimal` (o Excel la tomó como número). | Siempre `string` y `char(11)`; `[Cedula]` en una propiedad numérica responde "La cédula debe ser texto, no un número." |
| 400 con `"$.cedula": ["The JSON value could not be converted to System.String. Path: $.cedula ..."]` | El front mandó la cédula como número (`"cedula": 112345673`). | Mandarla como texto: `"cedula": "001-1234567-3"`. |
| `ArgumentException: Para formatear se esperan 11 dígitos. (Parameter 'cedula')` | Se llamó `Formatear` con algo que no tiene 11 dígitos. | Validar antes de formatear. |
| `[Cedula]` deja pasar una cédula vacía | A propósito: null y vacío los decide `[Required]` (para campos opcionales). | Agregar `[Required]` en la propiedad. |
| FluentValidation devuelve "La cédula es obligatoria." y "La cédula no es válida." juntos | Sin `Cascade(CascadeMode.Stop)` corren todas las reglas de la cadena. | Agregar `.Cascade(CascadeMode.Stop)` al inicio de la regla. |
| Una cédula con `٣` o `３` pasa la validación de otro código | Usa `char.IsDigit` o `\d` de .NET, que aceptan dígitos de otros alfabetos. | `char.IsAsciiDigit(c)` o `[0-9]` en la expresión regular. |
| La cédula es válida en el front y la API la rechaza (o al revés) | Cada lado decidió distinto el formato (espacios, guiones). | La misma regla en los dos lados (la función de TypeScript de arriba calca la de C#). |
| Una cédula real de un cliente sale `DigitoVerificadorIncorrecto` | Es de las antiguas que no cumplen Luhn. | Lista de excepciones o confirmación contra la JCE; no se le pide al cliente que la cambie. |
| `Assert.Throws() Failure: Exception type was not an exact match` / `Expected: typeof(System.ArgumentException)` / `Actual: typeof(System.ArgumentNullException)` | `Assert.Throws<T>` exige el tipo exacto, no uno derivado. | Lanzar el tipo que espera el test o usar `Assert.ThrowsAny<ArgumentException>`. |

## Cómo lo explico al evaluador
- Separé validar de mostrar: `Validar` dice el motivo exacto (vacía, caracteres, longitud, guiones o verificador) para mostrárselo al usuario, `Normalizar` deja 11 dígitos para guardar y `Formatear` pone los guiones para la pantalla.
- El verificador es Luhn: pesos 1 y 2 alternados sobre los 10 primeros, si el producto pasa de 9 le resto 9 y el verificador es lo que le falta a la suma para la siguiente decena; detecta cualquier dígito mal escrito y casi todos los pares cambiados de lugar.
- Decidí aceptar solo dos formatos (guiones en su lugar o 11 dígitos seguidos) y lo dejé marcado con `OJO` para cambiarlo si el enunciado dice otra cosa; uso `IsAsciiDigit` para no aceptar dígitos de otros alfabetos.
- El verificador no prueba que la persona exista y hay cédulas antiguas reales que no lo cumplen: en producción es un primer filtro y la confirmación va contra la JCE. Los 60 tests usan `[Theory]` con `[InlineData]` para cada caso borde.

## Comandos
```bash
cd 27-validador-cedula-dominicana
dotnet build
dotnet test                                                     # 60 tests
dotnet test --filter "FullyQualifiedName~CedulaAttributeTests"
dotnet run --project src/CedulaDominicana.Demo                  # un ejemplo de cada caso
dotnet run --project src/CedulaDominicana.Demo -- 001-1234567-3 00112345674   # tus cédulas (sale con 1 si alguna no es válida)
```
