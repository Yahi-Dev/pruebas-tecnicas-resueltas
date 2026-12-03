# 28 - Calculadora de préstamos (cuota fija y tabla de amortización)

## Enunciado
> Escribe una calculadora de préstamos con tests:
> - Cuota fija mensual con el sistema francés a partir del monto, la tasa anual y el plazo en meses.
> - Tabla de amortización con número, fecha de pago (opcional, desde la fecha de desembolso), cuota, interés, capital y balance.
> - Totales de intereses y total pagado.
> - Todo en `decimal` y redondeado a centavos; la última cuota ajusta para que el balance termine exactamente en 0.
> - Validar monto mayor que cero, plazo de 1 a 360 meses y tasa de 0 a 100 %; con tasa 0 la cuota es monto / plazo.
> - Valor de control: 100,000 al 12 % anual a 12 meses da una cuota de 8,884.88.

Librería `Prestamos` sin paquetes (clase estática `CalculadoraPrestamo`), una consola que imprime la tabla y 42 tests.

## Copiar y pegar en 3 pasos
1. Copia [CalculadoraPrestamo.cs](src/Prestamos/CalculadoraPrestamo.cs) y [ResultadoPrestamo.cs](src/Prestamos/ResultadoPrestamo.cs) a tu proyecto (`Domain/` o `Application/Prestamos/`) y cambia el `namespace`.
2. Llama `CalculadoraPrestamo.Calcular(monto, tasaAnual, plazoMeses, fechaInicio)`. Si es una API, valida antes con `CalculadoraPrestamo.Validar(...)` para responder 400 con todos los errores (bloque de Minimal API más abajo).
3. Copia de [CalculadoraPrestamoTests.cs](tests/Prestamos.Tests/CalculadoraPrestamoTests.cs) por lo menos el valor de control y "suma de capitales = monto", y corre `dotnet test`.

## Archivos clave
| Archivo | Para qué sirve | Qué tocar si lo reutilizo |
|---|---|---|
| [src/Prestamos/CalculadoraPrestamo.cs](src/Prestamos/CalculadoraPrestamo.cs) | `Validar`, `CalcularCuota`, `Calcular` (tabla y totales), `Redondear` (AwayFromZero) y `Potencia` (ciclo en decimal). | Los límites (`PlazoMaximoMeses`, `TasaAnualMaxima`) y los mensajes. |
| [src/Prestamos/ResultadoPrestamo.cs](src/Prestamos/ResultadoPrestamo.cs) | Records `CuotaAmortizacion` (una fila) y `ResultadoPrestamo` (cuota, tabla y totales). | Columnas extra (por ejemplo, seguro o comisión). |
| [src/Prestamos.Demo/Program.cs](src/Prestamos.Demo/Program.cs) | Consola: `monto tasa plazo [fechaInicio]` o, sin argumentos, el valor de control. | Nada. |
| [tests/Prestamos.Tests/CalculadoraPrestamoTests.cs](tests/Prestamos.Tests/CalculadoraPrestamoTests.cs) | 42 casos: control, cuotas conocidas, propiedades de la tabla, tasa 0, plazo 1, montos grandes, fechas, validaciones, redondeo y decimal vs double. | Tus casos. |

### La fórmula con el ejemplo
Cuota = P · i / (1 − (1 + i)^−n), con i = tasa anual / 12 / 100.

| Paso | Valor |
|---|---|
| P (monto), n (meses) | 100,000 y 12 |
| i = 12 / 12 / 100 | 0.01 |
| (1 + i)^n = 1.01^12 | 1.126825030131969720661201 |
| (1 + i)^−n = 1 / 1.126825... | 0.887449225265... |
| 1 − (1 + i)^−n | 0.112550774734... |
| P · i | 1,000 |
| Cuota = 1,000 / 0.112550774734... | 8,884.8788... → **8,884.88** |

Cada mes: interés = balance × i (redondeado a centavos), capital = cuota − interés, balance = balance − capital. El último mes el capital es todo lo que queda y la cuota es ese capital más su interés.

### La tabla de los 12 meses (desembolso 2026-01-10)
| # | Fecha | Cuota | Interés | Capital | Balance |
|---|---|---|---|---|---|
| 1 | 2026-02-10 | 8,884.88 | 1,000.00 | 7,884.88 | 92,115.12 |
| 2 | 2026-03-10 | 8,884.88 | 921.15 | 7,963.73 | 84,151.39 |
| 3 | 2026-04-10 | 8,884.88 | 841.51 | 8,043.37 | 76,108.02 |
| 4 | 2026-05-10 | 8,884.88 | 761.08 | 8,123.80 | 67,984.22 |
| 5 | 2026-06-10 | 8,884.88 | 679.84 | 8,205.04 | 59,779.18 |
| 6 | 2026-07-10 | 8,884.88 | 597.79 | 8,287.09 | 51,492.09 |
| 7 | 2026-08-10 | 8,884.88 | 514.92 | 8,369.96 | 43,122.13 |
| 8 | 2026-09-10 | 8,884.88 | 431.22 | 8,453.66 | 34,668.47 |
| 9 | 2026-10-10 | 8,884.88 | 346.68 | 8,538.20 | 26,130.27 |
| 10 | 2026-11-10 | 8,884.88 | 261.30 | 8,623.58 | 17,506.69 |
| 11 | 2026-12-10 | 8,884.88 | 175.07 | 8,709.81 | 8,796.88 |
| 12 | 2027-01-10 | **8,884.85** | 87.97 | 8,796.88 | 0.00 |
| **Total** | | **106,618.53** | **6,618.53** | **100,000.00** | |

La última es 3 centavos menor porque la cuota exacta es 8,884.8788 y se cobró 8,884.88: en 11 meses se adelantó un poco de capital y la última cuota lo descuenta. Es la misma tabla, fila por fila, que da el procedimiento `sp_GenerarCuotas` del proyecto [11](../11-diseno-base-de-datos/04-datos-y-consultas.sql) (mismo método: interés redondeado cada mes y la última cuota paga el saldo).

OJO en T-SQL con tasas que no dan decimales exactos: `TasaAnual / 1200` con `TasaAnual DECIMAL(5,2)` da `0.0120833` (solo 7 decimales, por las reglas de escala de la división de `decimal`), y con 850,000 al 14.5 % a 60 meses la cuota saldría 19,999.02 en vez de 19,999.04. Por eso el procedimiento del proyecto 11 hace `CAST(TasaAnual AS DECIMAL(19,10)) / 1200`; así su préstamo PR-0002 (850,000 al 14.5 % a 60 meses) también da la misma tabla de 60 filas que esta librería.

### Por qué decimal y no double
- `0.1 + 0.2` en `double` da `0.30000000000000004`; en `decimal` da `0.3` exacto (test `DecimalVsDouble_...`). `double` guarda en binario y no puede representar 0.1; `decimal` guarda en base 10 con 28-29 dígitos, así que los centavos son exactos.
- `Math.Pow` solo existe para `double`; pasar por `double` para elevar y volver a `decimal` mete errores que pueden mover un centavo. Por eso `Potencia` multiplica en un ciclo: como mucho 360 multiplicaciones, instantáneo. (Alternativa más rápida: potencia por cuadrados, O(log n), innecesaria aquí.)
- En la base: `DECIMAL(18,2)` (en EF Core `HasPrecision(18, 2)`), nunca `FLOAT` ni `REAL` para dinero.

### Redondeo: AwayFromZero y el redondeo bancario
| Valor | `Math.Round(v, 2)` (por defecto, `ToEven`) | `Math.Round(v, 2, MidpointRounding.AwayFromZero)` |
|---|---|---|
| 2.345 | 2.34 (va al par) | 2.35 |
| 0.125 | 0.12 | 0.13 |
| 2.355 | 2.36 | 2.36 |
| -2.345 | -2.34 | -2.35 |

El "redondeo bancario" (`ToEven`) es el que usa .NET por defecto: en el punto medio va al dígito par, para que en millones de operaciones los redondeos se compensen. En montos que ve el cliente casi siempre se pide subir el punto medio, y así lo hace `ROUND` de SQL Server, por eso aquí va `AwayFromZero`; si el enunciado pide otro, se cambia en un solo lugar (`Redondear`). Se redondea cada interés (lo que se le cobra al cliente) y la cuota, no solo el total.

### Exponerlo como endpoint (Minimal API)
```csharp
// GET /api/prestamos/simulacion?monto=100000&tasaAnual=12&plazoMeses=12&fechaInicio=2026-01-10
app.MapGet("/api/prestamos/simulacion", (decimal monto, decimal tasaAnual, int plazoMeses, DateOnly? fechaInicio) =>
{
    // 400 con un error por campo (mismo formato que [ApiController]); si todo está bien, 200 con cuota, tabla y totales.
    var errores = CalculadoraPrestamo.Validar(monto, tasaAnual, plazoMeses);
    return errores.Count > 0
        ? Results.ValidationProblem(errores)
        : Results.Ok(CalculadoraPrestamo.Calcular(monto, tasaAnual, plazoMeses, fechaInicio));
});
```
Responde `{ monto, tasaAnual, plazoMeses, cuotaMensual, tabla: [{ numero, fechaPago: "2026-02-10", cuota, interes, capital, balance }], totalIntereses, totalPagado }`.

## Si da error
| Error | Causa | Solución |
|---|---|---|
| `error CS1503: Argument 1: cannot convert from 'decimal' to 'double'` en `Math.Pow(1.01m, 12)` | `Math.Pow` solo acepta `double`. | `CalculadoraPrestamo.Potencia(1 + i, n)` (ciclo en decimal). |
| `DivideByZeroException: Attempted to divide by zero.` | Tasa 0: la fórmula divide entre 1 − 1 = 0. | Caso especial: cuota = monto / plazo (ya está en `CalcularCuota`). |
| La cuota sale 8,884.87 u 8,884.89, o un centavo distinto en algún mes | `Math.Round` sin `MidpointRounding` (bancario), cálculos en `double` o redondeo solo al final. | Todo en `decimal` y `Redondear` (AwayFromZero) en la cuota y en cada interés. |
| La suma de los capitales no da el monto (sobran o faltan centavos) | La última cuota no se ajustó. | El último mes: capital = balance que queda. |
| El balance queda negativo al final con montos chicos y plazos largos | La cuota redondeada hacia arriba salda antes del último mes. | Cerrar cuando `cuota − interés >= balance` (ya está en `Calcular`). |
| Las cuotas que vencían el 31 pasan a vencer el 28 para siempre | Se encadenó `fechaAnterior.AddMonths(1)`. | `fechaInicio.AddMonths(numero)` desde la fecha de inicio. |
| En una PC en español `"14.5"` se lee como 145 | `decimal.Parse` usa la cultura del equipo (en es-ES el punto es separador de miles). | `decimal.Parse(texto, CultureInfo.InvariantCulture)`. |
| `Assert.Equal() Failure: Values differ` / `Expected: 1.12682503013197` / `Actual: 1.126825030131969720661201` | `[InlineData]` no admite `decimal`: el literal llega como `double` y se corta a 15 dígitos. | `TheoryData<decimal, ...>` con `[MemberData]` (como `CasosPotencia`). |
| `ArgumentOutOfRangeException: El plazo debe estar entre 1 y 360 meses. (Parameter 'plazoMeses')` | Datos fuera de rango. | Llamar antes a `Validar(...)` y responder 400 con los errores. |

## Cómo lo explico al evaluador
- Todo es `decimal`: `double` no representa 0.1 exacto y en dinero eso termina en centavos de diferencia; como `Math.Pow` es de `double`, hice la potencia con un ciclo (máximo 360 multiplicaciones).
- Redondeo la cuota y cada interés a centavos con `AwayFromZero`, como un estado de cuenta y como `ROUND` de SQL Server; el redondeo por defecto de .NET es el bancario y en el punto medio da otro centavo.
- La última cuota paga exactamente lo que queda: así la suma de capitales da el monto y el balance termina en 0, y por eso con el valor de control 11 cuotas son 8,884.88 y la última 8,884.85.
- Validé los datos (con un método que devuelve todos los errores para la API) y la tasa 0 es un caso aparte; los tests revisan el valor de control y propiedades que siempre se cumplen (suma de capitales, balance 0, cuota = interés + capital) en préstamos de todo tamaño.

## Comandos
```bash
cd 28-calculadora-prestamos
dotnet build
dotnet test                                                # 42 tests
dotnet run --project src/Prestamos.Demo                    # valor de control con fechas desde 2026-01-10
dotnet run --project src/Prestamos.Demo -- 850000 14.5 60 2026-02-15
dotnet run --project src/Prestamos.Demo -- 0 120 400       # muestra los 3 errores de validación (sale con 1)
```
