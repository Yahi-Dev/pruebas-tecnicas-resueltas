# 19 - Conciliación bancaria

## Enunciado
> Compara dos archivos, las transacciones que reporta el banco y los registros internos de la empresa. Encuentra las que coinciden, las que faltan de un lado o del otro y las que tienen diferencias de monto, y genera un reporte. Con tests.

Consola que lee los dos CSV, cruza los movimientos y escribe `salida/reporte-conciliacion.csv` (una fila por partida, se abre en Excel) más `salida/errores-lectura.csv` si hubo líneas malas. El cruce está en una clase que recibe listas y no toca archivos, así que también sirve si los datos vienen de una base o de una API. 26 tests.

Reglas, en este orden:
1. **Duplicada**: una referencia repetida en el mismo archivo; la primera participa y las demás se reportan.
2. **Conciliada**: misma referencia y mismo monto (si las fechas difieren, lo anota).
3. **DiferenciaDeMonto**: misma referencia y monto distinto (`diferencia = banco - registros`).
4. **ConciliadaSinReferencia**: sin referencia que coincida, pero mismo monto y fecha a 3 días o menos; si hay varios, la más cercana. Queda para revisar.
5. **SoloEnBanco** y **SoloEnRegistros**: lo que sobra de cada lado.

Con los archivos de ejemplo:

| Estado | Cantidad | Diferencia | Casos |
|---|---|---|---|
| Conciliada | 9 | 0.00 | 3 con fechas distintas (1, 1 y 4 días) |
| ConciliadaSinReferencia | 1 | 0.00 | "Cargo por chequera" del banco con "Compra de chequera" interna, un día después |
| DiferenciaDeMonto | 1 | 300.00 | TRF-2002: el banco 9,800 y los registros 9,500 |
| SoloEnBanco | 3 | 1,835.40 | Comisión (-350), depósito no identificado (2,000) e intereses (185.40) |
| SoloEnRegistros | 3 | 43,200.00 | Cheque en tránsito (-3,200), depósito en tránsito (5,000) y nómina pendiente (-45,000) |
| Duplicada | 1 | 7,500.00 | DEP-1003 dos veces en el extracto |

Total banco 76,454.15 - total registros 23,618.75 = 52,835.40, que es justo la suma de las diferencias. Esa igualdad es la prueba de que ningún movimiento se perdió (`ResultadoConciliacion.Cuadra`). Además se ignoran dos líneas malas: una fecha 2026-11-31 en el banco y un monto "mil quinientos" en los registros.

### Qué significa cada partida para contabilidad
| Partida | Ejemplo | Ajuste |
|---|---|---|
| Solo en el banco, positiva | Intereses, depósito sin identificar | Registrarla en libros (crédito no registrado) |
| Solo en el banco, negativa | Comisión, cargo por chequera | Registrarla en libros (cargo no registrado) |
| Solo en registros, positiva | Depósito en tránsito | Se suma al saldo del banco hasta que lo acredite |
| Solo en registros, negativa | Cheque en tránsito, pago pendiente | Se resta del saldo del banco hasta que lo pague |
| Diferencia de monto | Error al digitar | Corregir el lado que está mal |
| Duplicada | Movimiento cargado dos veces | Reversar el repetido |

## Copiar y pegar en 5 pasos
1. `dotnet new console -n Conciliacion -f net8.0` (sin paquetes).
2. Copia `Movimiento.cs` (tipos), `LectorCsv.cs`, `Conciliador.cs` y `ReporteCsv.cs` de [src/Conciliacion](src/Conciliacion).
3. Ajusta el lector a tus archivos donde dice `CAMBIA AQUÍ` (orden de columnas, formato de fecha y de monto). Si los dos archivos tienen formatos distintos, escribe un lector por archivo y conviértelos al mismo `Movimiento`.
4. Copia `Program.cs` y pon tus rutas, o pásalas por argumentos.
5. Copia `tests/Conciliacion.Tests` y cambia los valores esperados de `Conciliar_ArchivosDeEjemplo_...` por los de tus datos.

## Archivos clave
| Archivo | Para qué sirve | Qué tocar si lo reutilizo |
|---|---|---|
| [datos/extracto-banco.csv](datos/extracto-banco.csv) | Extracto del banco de noviembre: 16 líneas, con un duplicado, movimientos sin referencia y una fecha inválida. | Tus datos. |
| [datos/registros-internos.csv](datos/registros-internos.csv) | Registros de la empresa: 15 líneas, con partidas en tránsito y un monto inválido. | Tus datos. |
| [src/Conciliacion/Movimiento.cs](src/Conciliacion/Movimiento.cs) | `Movimiento`, `Partida`, los estados y `ResultadoConciliacion` (totales, `Cuadra`, `Resumen`). | Campos del movimiento. |
| [src/Conciliacion/LectorCsv.cs](src/Conciliacion/LectorCsv.cs) | Lee línea por línea, respeta comillas, registra las líneas malas y sigue. | Columnas y formatos. |
| [src/Conciliacion/Conciliador.cs](src/Conciliacion/Conciliador.cs) | Las reglas del cruce, con un diccionario por referencia (O(n + m)). | Tolerancia de días y reglas. |
| [src/Conciliacion/ReporteCsv.cs](src/Conciliacion/ReporteCsv.cs) | Reporte y errores en CSV UTF-8 con BOM (Excel muestra bien las tildes). | Columnas del reporte. |
| [src/Conciliacion/Program.cs](src/Conciliacion/Program.cs) | Argumentos, resumen en pantalla y código de salida (0, 1 o 2). | Rutas por defecto. |
| [tests/Conciliacion.Tests](tests/Conciliacion.Tests) | Una prueba por regla, el lector con cada línea mala y el reporte leído de vuelta. | Valores esperados. |

## Si da error
| Error | Causa | Solución |
|---|---|---|
| `No existe el archivo: ...` y código de salida 1 | La ruta es relativa a la carpeta desde donde corres el comando. | Ruta completa, o correr sin argumentos (usa los ejemplos copiados junto al ejecutable). |
| Los montos salen multiplicados por 100 o la fecha no se lee | Se leyó con la cultura de la máquina (coma decimal o `dd/MM/yyyy`). | `CultureInfo.InvariantCulture` y `TryParseExact` con el formato del archivo. |
| `Se esperaban 4 columnas y hay 5.` en una línea que se ve bien | La descripción trae una coma sin comillas, o el monto viene como `1,500.00`. | Que el archivo ponga comillas en esos campos; `DividirCampos` ya las respeta. |
| `ArgumentException: An item with the same key has already been added. Key: DEP-1003` | `ToDictionary` con referencias repetidas. | Separar los duplicados antes (`SepararDuplicados` usa un `HashSet`). |
| Tildes como `DepÃ³sito` al abrir el reporte en Excel | El CSV se escribió en UTF-8 sin BOM. | `new UTF8Encoding(encoderShouldEmitUTF8Identifier: true)`. |
| `IOException: The process cannot access the file '...reporte-conciliacion.csv' because it is being used by another process.` | El reporte está abierto en Excel. | Cerrarlo o escribir con otro nombre (por ejemplo con la fecha). |
| Una partida "SoloEnBanco" y otra "SoloEnRegistros" con el mismo monto | Las fechas están a más de 3 días o las referencias no coinciden. | Revisarlas a mano o subir la tolerancia (`ToleranciaDiasPorDefecto`). |
| La consola se cuelga con archivos de millones de líneas | Se usó `File.ReadAllLines` o dos ciclos anidados. | `File.ReadLines` (va línea por línea) y cruce con diccionario. |

## Cómo lo explico al evaluador
- Separé la lectura, el cruce y el reporte. El cruce recibe listas y devuelve partidas, así que lo pruebo sin archivos y sirve igual con datos de una base.
- Cruzo por referencia con un diccionario, que es O(n + m); dos ciclos anidados serían O(n × m). Lo que no cruza por referencia lo intento por monto y fecha cercana, pero lo marco para revisión en vez de darlo por bueno.
- Cada movimiento termina en una sola partida y cada partida dice cuánto explica de la diferencia; la suma de esas diferencias tiene que dar la diferencia entre los totales. Así demuestro que no se perdió ni se contó dos veces ningún movimiento.
- Las líneas malas no detienen el proceso: se informan con su número y motivo, y el código de salida avisa a un proceso programado si quedó algo por revisar.

## Comandos
```bash
cd 19-conciliacion-bancaria
dotnet run --project src/Conciliacion                                   # con los archivos de ejemplo
dotnet run --project src/Conciliacion -- banco.csv internos.csv salida  # con tus archivos
dotnet test                                                             # 26 tests
```
