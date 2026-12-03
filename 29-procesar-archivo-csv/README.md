# 29 - Procesar un archivo CSV de transacciones (totales por cuenta y líneas con error)

## Enunciado
> El banco recibe cada día un archivo `transacciones.csv` (`Fecha,Cuenta,Tipo,Monto,Descripcion`) y algunas líneas llegan mal. Escribe una consola que:
> - Lea el archivo línea por línea (puede ser grande) sin librerías de CSV, respetando descripciones entre comillas con coma (`"Pago, servicios"`).
> - Valide cada línea: cantidad de campos, fecha `yyyy-MM-dd`, cuenta, tipo `Deposito` o `Retiro`, monto numérico mayor que cero.
> - No se detenga por una línea mala: la anote con su número y el motivo, y siga con la siguiente.
> - Escriba `salida/reporte-totales.csv` (cuenta, cantidad, depósitos, retiros, neto) y `salida/errores.csv` (línea, motivo, contenido) en UTF-8 con BOM, y muestre un resumen en consola.
> - Reciba las rutas por argumento (con valores por defecto) y termine con un código de salida que un job pueda revisar.

Consola `ProcesadorCsv` sin paquetes (3 clases), un archivo de ejemplo con 30 líneas de datos (18 buenas y 12 malas a propósito) y 45 tests.

## Copiar y pegar en 5 pasos
1. Crea la consola (o usa la que te den): `dotnet new console -n ProcesadorCsv -f net8.0`.
2. Copia [LectorCsv.cs](src/ProcesadorCsv/LectorCsv.cs), [ParserTransaccion.cs](src/ProcesadorCsv/ParserTransaccion.cs) y [ProcesadorTransacciones.cs](src/ProcesadorCsv/ProcesadorTransacciones.cs) al proyecto y cambia el `namespace`.
3. Reemplaza `Program.cs` por [este](src/ProcesadorCsv/Program.cs): rutas por argumento, resumen en consola y códigos de salida 0/1/2/3.
4. Pon el archivo en `datos/`. Si tus columnas son otras, cambia `Encabezado` y `CantidadCampos` y los PASO 3 a 5 de `ParserTransaccion.TryParsear` (cada regla devuelve su propio mensaje).
5. Copia la carpeta [tests/ProcesadorCsv.Tests](tests/ProcesadorCsv.Tests) (el `.csproj` ya trae las versiones y copia `datos/transacciones.csv` junto a la DLL), ajusta el `ProjectReference` y corre `dotnet test`.

## Archivos clave
| Archivo | Para qué sirve | Qué tocar si lo reutilizo |
|---|---|---|
| [datos/transacciones.csv](datos/transacciones.csv) | 30 líneas de datos: 18 buenas y 12 malas a propósito (tabla de abajo), más 4 casos raros que sí son válidos. | Tus datos. Si cambias líneas, ajusta el test `ProcesarArchivo_ArchivoDeEjemplo_...`. |
| [src/ProcesadorCsv/LectorCsv.cs](src/ProcesadorCsv/LectorCsv.cs) | `TryDividir` (parte la línea respetando comillas; `""` es una comilla dentro del texto) y `Escapar` (para escribir). | `Separador` si el archivo usa `;`. |
| [src/ProcesadorCsv/ParserTransaccion.cs](src/ProcesadorCsv/ParserTransaccion.cs) | `TryParsear(linea, out transaccion, out motivo)`: valida en orden y devuelve el primer problema de la línea. Records `Transaccion` y enum `TipoTransaccion`. | `Encabezado`, `CantidadCampos`, las reglas y los mensajes. |
| [src/ProcesadorCsv/ProcesadorTransacciones.cs](src/ProcesadorCsv/ProcesadorTransacciones.cs) | `ProcesarArchivo` (con `File.ReadLines`), totales por cuenta en un `Dictionary`, lista de `LineaConError` y `EscribirReportes` (UTF-8 con BOM). | Las columnas de los reportes. |
| [src/ProcesadorCsv/Program.cs](src/ProcesadorCsv/Program.cs) | Rutas (`args[0]` archivo, `args[1]` carpeta de salida), resumen en consola y código de salida. | Las rutas por defecto. |
| [tests/ProcesadorCsv.Tests/](tests/ProcesadorCsv.Tests) | 45 tests: `LectorCsvTests` (17), `ParserTransaccionTests` (19) y `ProcesadorTransaccionesTests` (9; escriben en una carpeta temporal propia y la borran). | Tus casos. |

### Las 12 líneas malas del ejemplo
La línea 1 es el encabezado, igual que en el Bloc de notas o VS Code: con Ctrl+G vas directo a la línea que dice `errores.csv`.

| Línea | Qué tiene | Motivo que queda en `errores.csv` |
|---|---|---|
| 7 | Falta la descripción (4 campos) | `Se esperaban 5 campos y llegaron 4.` |
| 8 | Monto `abc` | `Monto no numérico: 'abc'.` |
| 10 | Monto negativo | `El monto debe ser mayor que cero (llegó -250.00).` |
| 12 | Línea vacía | `Línea vacía.` |
| 13 | Monto `0` | `El monto debe ser mayor que cero (llegó 0).` |
| 14 | Fecha que no existe | `Fecha inválida: '2026-02-30' (formato yyyy-MM-dd).` |
| 15 | Tipo `Transferencia` | `Tipo desconocido: 'Transferencia' (se espera Deposito o Retiro).` |
| 17 | Fecha `07/11/2026` | `Fecha inválida: '07/11/2026' (formato yyyy-MM-dd).` |
| 20 | Monto con coma decimal `"1500,50"` | `Monto no numérico: '1500,50'.` |
| 22 | Cuenta vacía | `La cuenta es obligatoria.` |
| 24 | Descripción con coma y sin comillas (6 campos) | `Se esperaban 5 campos y llegaron 6.` |
| 25 | Una comilla que abre y no cierra | `Comillas sin cerrar.` |

Los 4 casos raros que sí pasan: `"Pago, servicios"` (línea 11) y `"Pago de luz, agua y teléfono"` (21), coma dentro de comillas; `"Cheque ""devuelto"" y redepositado"` (16), comillas escapadas; `deposito` en minúsculas (31).

### Lo que sale
```text
Archivo: ...\29-procesar-archivo-csv\datos\transacciones.csv
Líneas de datos: 30 | válidas: 18 | con error: 12

Cuenta       Cant.      Depósitos        Retiros           Neto
1000000001       7      28,750.00       3,650.75      25,099.25
1000000002       3      10,500.50         500.25      10,000.25
1000000003       5     127,500.00      25,150.00     102,350.00
1000000004       3      15,000.00       3,500.00      11,500.00

Líneas con error:
  Línea 7: Se esperaban 5 campos y llegaron 4.
  ...
```

`salida/reporte-totales.csv` y el principio de `salida/errores.csv` (el contenido va entre comillas y con `""` cuando trae comas o comillas):
```text
Cuenta,Cantidad,Depósitos,Retiros,Neto
1000000001,7,28750.00,3650.75,25099.25
1000000002,3,10500.50,500.25,10000.25
1000000003,5,127500.00,25150.00,102350.00
1000000004,3,15000.00,3500.00,11500.00

Línea,Motivo,Contenido
7,Se esperaban 5 campos y llegaron 4.,"2026-11-03,1000000002,Deposito,1500.00"
12,Línea vacía.,
20,"Monto no numérico: '1500,50'.","2026-11-09,1000000002,Deposito,""1500,50"",Monto con coma decimal"
```

### Códigos de salida
| Código | Cuándo |
|---|---|
| 0 | Todo bien: ninguna línea mala. |
| 1 | No existe el archivo de entrada (no se escribe nada). |
| 2 | Terminó y escribió los dos reportes, pero hubo líneas malas (las de `errores.csv`). |
| 3 | No se pudo leer o escribir un archivo (por ejemplo, el reporte abierto en Excel). |

Con 2 aparte, un job programado distingue "procesado con observaciones" de "todo bien" sin leer la consola (`$LASTEXITCODE` en PowerShell, `$?` en bash).

### Decisiones de formato
- Monto: `decimal.TryParse` con `InvariantCulture` y solo `AllowLeadingSign | AllowDecimalPoint`. Con el estilo por defecto (`NumberStyles.Number`) la coma es separador de miles y `"1500,50"` entra como 150050 sin ningún error.
- Fecha: `DateTime.TryParseExact(texto, "yyyy-MM-dd", CultureInfo.InvariantCulture, ...)`. `DateTime.TryParse` aceptaría `07/11/2026` como 11 de julio o 7 de noviembre según el equipo.
- Tipo: un `switch` en minúsculas que acepta con y sin tilde. `Enum.TryParse("5", out tipo)` devuelve `true` con un valor que no existe en el enum.
- Una línea física es un registro: un campo entre comillas con un salto de línea adentro no se soporta, esa línea sale como `Comillas sin cerrar.` y la siguiente se procesa normal (no se pierde nada más).
- Encabezado: si no coincide (sin importar mayúsculas) se anota como error de la línea 1 y se sigue; si las columnas vienen en otro orden, todas las líneas fallan y se ve enseguida en `errores.csv`.
- Memoria: `File.ReadLines` trae una línea a la vez y solo se guarda un total por cuenta. Los errores van en una lista (si pudieran ser millones, se escriben directo al archivo).

### Alternativa con CsvHelper
CsvHelper 33.1.0 (licencia MS-PL o Apache-2.0, para net8.0 sin dependencias): `dotnet add package CsvHelper --version 33.1.0`. Lee y mapea a una clase; las reglas del negocio siguen siendo tuyas.
```csharp
using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;
using CsvHelper.Configuration.Attributes;

var ruta = args.Length > 0 ? args[0] : Path.Combine("datos", "transacciones.csv");
var errores = new List<string>();
var config = new CsvConfiguration(CultureInfo.InvariantCulture)
{
    // return false = no lanzar: se anota la fila mala y se sigue con la siguiente.
    ReadingExceptionOccurred = a => { errores.Add($"Línea {a.Exception.Context?.Parser?.RawRow}: {a.Exception.GetType().Name}"); return false; },
    BadDataFound = a => errores.Add($"Línea {a.Context.Parser?.RawRow}: comillas mal puestas"),
};

using var lector = new StreamReader(ruta);
using var csv = new CsvReader(lector, config);
foreach (var fila in csv.GetRecords<FilaCsv>())
{
    // Aquí siguen las reglas del negocio: tipo Deposito/Retiro, monto > 0, cuenta obligatoria y los totales.
}

public sealed class FilaCsv
{
    [Format("yyyy-MM-dd")] public DateTime Fecha { get; set; }
    public string Cuenta { get; set; } = "";
    public string Tipo { get; set; } = "";
    [NumberStyles(NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint)] public decimal Monto { get; set; }
    public string Descripcion { get; set; } = "";
}
```
Con el archivo de ejemplo devuelve 18 filas y anota las líneas 7 (`MissingFieldException`), 8, 14, 17 y 20 (`TypeConverterException`). Lo que pasa sin aviso: la línea vacía se salta, la de 6 campos entra tomando `Reembolso` y descartando `extra`, y la comilla sin cerrar de la línea 25 se traga las 6 líneas siguientes dentro de `Descripcion` (el estándar RFC 4180 permite saltos de línea entre comillas), así que se pierden 6 transacciones buenas; solo `BadDataFound` lo avisa al final. Las líneas 10, 13, 15 y 22 (monto negativo o cero, tipo desconocido, cuenta vacía) entran como buenas: son reglas del negocio. Sin el atributo `[NumberStyles]`, `"1500,50"` entra como 150050, igual que con `NumberStyles.Number`.

Cuándo conviene: archivos de otros sistemas que usan el estándar completo (saltos de línea dentro de comillas), muchas columnas que mapear a clases (atributos o `ClassMap`), escribir CSV desde listas (`csv.WriteRecords(lista)`) o cambiar separador y cultura en un solo lugar (`Delimiter = ";"`). Cuándo no: si la prueba dice "sin librerías", o si cada línea mala debe quedar con un motivo claro y sin afectar a las demás, como aquí.

## Si da error
| Error | Causa | Solución |
|---|---|---|
| `No se encontró el archivo: C:\...\pruebas-tecnicas-resueltas\datos\transacciones.csv` (sale con 1) | Se corrió desde la raíz del repo: las rutas relativas salen de la carpeta actual, no del proyecto. | `cd 29-procesar-archivo-csv` antes, o pasar la ruta completa como primer argumento. |
| `No se pudo leer o escribir un archivo: The process cannot access the file '...\salida\reporte-totales.csv' because it is being used by another process.` (sale con 3) | El reporte está abierto en Excel, que bloquea el archivo. | Cerrar el archivo en Excel y volver a correr. |
| `Tipo desconocido: 'Dep�sito' (se espera Deposito o Retiro).` y descripciones con `�` | El archivo se guardó en ANSI (Windows-1252) y `File.ReadLines` lee UTF-8. | Guardarlo como "CSV UTF-8 (delimitado por comas)" o leer con `File.ReadLines(ruta, Encoding.Latin1)`. |
| Excel muestra `DepÃ³sitos` y `LÃ­nea` en los reportes | El CSV se escribió en UTF-8 sin BOM y Excel lo abrió como ANSI. | `new UTF8Encoding(encoderShouldEmitUTF8Identifier: true)`, como en `EscribirReportes`. |
| Excel muestra todo en una sola columna | La configuración regional usa `;` como separador de listas. | Datos > Desde texto/CSV y elegir coma, o cambiar la constante `LectorCsv.Separador` a `';'` si el archivo es para ese equipo. |
| `Monto no numérico: '1500,50'.` | Monto con coma decimal: en un CSV separado por comas el decimal va con punto. | Corregir el origen. No cambiar a `NumberStyles.Number`: lo leería como 150050. |
| `Se esperaban 5 campos y llegaron 6.` en una línea que se ve bien | La descripción trae una coma y no va entre comillas. | Quien genera el archivo debe poner entre comillas los campos con coma (`LectorCsv.Escapar`). |
| `Comillas sin cerrar.` en una línea que en Excel se ve bien | Un campo entre comillas con un salto de línea adentro (Excel lo permite). | Limpiar el origen, o usar CsvHelper (lee campos de varias líneas). |
| Una línea con tipo `5` o `1` pasa como válida | Se cambió el `switch` por `Enum.TryParse`, que acepta números. | Dejar el `switch` (o `Enum.TryParse` + `Enum.IsDefined` y rechazar texto numérico). |
| `System.IO.DirectoryNotFoundException : Could not find a part of the path '...\bin\Debug\net8.0\datos\transacciones.csv'.` en `dotnet test` | El `.csproj` de tests no copia el archivo de ejemplo. | `<None Include="..\..\datos\transacciones.csv" Link="datos\transacciones.csv" CopyToOutputDirectory="PreserveNewest" />`. |

## Cómo lo explico al evaluador
- Leo con `File.ReadLines`, que trae una línea a la vez: la memoria no crece con el tamaño del archivo porque solo guardo un total por cuenta en un `Dictionary`.
- Hice un parser pequeño que respeta comillas porque `Split(',')` rompe `"Pago, servicios"`; cada línea se valida en orden y, si falla, anoto número, motivo y contenido y sigo con la siguiente.
- El monto va con `decimal.TryParse` e `InvariantCulture` aceptando solo signo y punto (con el estilo por defecto `"1500,50"` sería 150050), la fecha con `TryParseExact` en `yyyy-MM-dd` y el tipo con un `switch` porque `Enum.TryParse` acepta `"5"`.
- Los reportes van en UTF-8 con BOM para que Excel muestre las tildes, y el programa sale con 0, 1, 2 o 3 para que un job programado sepa si hubo líneas malas sin leer la consola.

## Comandos
```bash
cd 29-procesar-archivo-csv
dotnet build
dotnet test                                                        # 45 tests
dotnet run --project src/ProcesadorCsv                             # datos/transacciones.csv -> salida/ (sale con 2: hay 12 líneas malas)
dotnet run --project src/ProcesadorCsv -- C:/datos/otro.csv C:/temp/reportes
echo $?                                                            # código de salida en bash (en PowerShell: $LASTEXITCODE)
```
