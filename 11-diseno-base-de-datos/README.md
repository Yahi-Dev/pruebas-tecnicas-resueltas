# 11 - Diseño de base de datos (sistema de préstamos)

## Enunciado
> Una entidad financiera necesita la base de datos de su sistema de préstamos. Registra clientes (cédula única, nombre, fecha de nacimiento, ingresos, dirección y varios teléfonos), productos de préstamo con sus rangos de tasa, plazo y monto, y préstamos con el oficial y la sucursal que los originan. Un préstamo puede tener garantes, que también pueden ser clientes, y garantías (vehículo, inmueble, certificado). Al desembolsar se genera la tabla de amortización, y cada pago se reparte entre capital, interés y mora de una o varias cuotas. Diseña el modelo entidad-relación, normalízalo hasta 3FN explicando cada paso, escribe el script de creación con llaves, restricciones e índices y justifica las decisiones.

## Copiar y pegar en 6 pasos
Así lo resuelvo en la prueba, en este orden:
1. Subrayo en el enunciado los sustantivos (entidades) y los verbos (relaciones). Para cada par pregunto "¿un X puede tener varios Y? ¿y al revés?": eso da la cardinalidad, y si las dos respuestas son "sí" es N:M y va tabla puente.
2. Dibujo el modelo: copio el bloque `mermaid` de [01-modelo-er.md](01-modelo-er.md) y cambio nombres (o lo hago en papel con las mismas patas).
3. Normalizo con la plantilla de [02-normalizacion.md](02-normalizacion.md): 1FN (celdas con varios valores y columnas repetidas), 2FN (algo que depende de una parte de la llave compuesta) y 3FN (algo que depende de otra columna que no es llave).
4. Escribo el script copiando los patrones de [03-crear-tablas.sql](03-crear-tablas.sql): PK `IDENTITY` + `UNIQUE` en la llave natural, FK con nombre, `CHECK`, `DEFAULT`, tabla puente con PK compuesta e índices en las FK.
5. Cargo 3 o 4 filas y pruebo con consultas que respondan las preguntas del negocio, como en [04-datos-y-consultas.sql](04-datos-y-consultas.sql).
6. Explico las decisiones con la tabla de abajo.

## Archivos clave
| Archivo | Para qué sirve | Qué tocar si lo reutilizo |
|---|---|---|
| [01-modelo-er.md](01-modelo-er.md) | Diagrama entidad-relación (Mermaid, GitHub lo dibuja), tabla de entidades y cardinalidades explicadas. | Entidades y relaciones de tu enunciado. |
| [02-normalizacion.md](02-normalizacion.md) | De una planilla de Excel a 3FN, con las anomalías, qué rompe cada forma normal y cómo se arregla. | Las columnas de tu planilla de ejemplo. |
| [03-crear-tablas.sql](03-crear-tablas.sql) | 13 tablas: PK simples y compuestas, FK (incluidas dos compuestas), `CHECK` de fila, columna calculada, índices normales y filtrados. | Tablas, columnas y reglas. |
| [04-datos-y-consultas.sql](04-datos-y-consultas.sql) | Datos, `sp_GenerarCuotas` (amortización francesa con CTE recursivo), pagos, 5 consultas de negocio y 6 intentos que las restricciones rechazan. | Datos y fecha de corte. |

## Decisiones de diseño
| Decisión | Alternativa | Por qué |
|---|---|---|
| PK sustituta `INT IDENTITY` + `UNIQUE` en la llave natural (cédula, número de préstamo) | La cédula como PK | Las FK quedan más chicas y, si una cédula se corrige, no hay que tocar préstamos ni pagos. |
| Deudores y garantes en la misma tabla `Clientes` | Tabla `Garantes` aparte | Una persona puede ser las dos cosas; separarlo duplicaría sus datos. |
| Tasa pactada guardada en `Prestamos` | Leerla del producto | Es un dato del contrato: si el producto cambia, los préstamos firmados no. |
| Sucursal de origen en `Prestamos` aunque el oficial tenga sucursal | Sacarla del oficial | El oficial puede cambiar de sucursal; el préstamo se originó donde se originó. |
| Estados con `CHECK (Estado IN (...))` | Tabla catálogo de estados | Lista corta y fija que usa el código. Lo que el negocio edita (productos, provincias) sí va en tabla. |
| "Cuota vencida" se calcula, no se guarda | `Estado = 'VENCIDA'` | Depende de la fecha de hoy: guardarlo obliga a un proceso diario y se desactualiza. |
| `MontoCuota AS (Capital + Interes) PERSISTED` | Guardar el monto aparte | No puede quedar distinto de la suma de sus partes. |
| `DECIMAL(18,2)` para dinero y `DECIMAL(5,2)` para tasas | `FLOAT` o `MONEY` | `FLOAT` redondea mal los centavos; `MONEY` pierde precisión al dividir y no es estándar. |
| `PagoAplicaciones` con dos FK compuestas que comparten `PrestamoId` | FK simples a Pagos y a Cuotas | La base impide aplicar un pago del préstamo A a una cuota del préstamo B. |
| Índices filtrados: cuotas pendientes, un teléfono principal, email y referencia opcionales | Índices completos o validar en el código | Son más chicos y hacen cumplir reglas en la base; un `UNIQUE` normal solo admite un `NULL`. |
| `ON DELETE CASCADE` solo en teléfonos | Cascada en todo | En datos financieros no se borra: un cliente con préstamos no se puede eliminar; se desactiva. |
| `DATE` para vencimientos y `DATETIME2` para eventos | `DATETIME` | `DATE` no arrastra horas al comparar; `DATETIME2` tiene más rango y precisión. |
| Reglas entre tablas (tasa dentro del rango del producto, garante distinto del deudor) en el procedimiento o la aplicación | `CHECK` | Un `CHECK` solo ve su fila; para mirar otra tabla hace falta código o un trigger. |
| `Referencia` única en pagos | Sin referencia | Idempotencia: si el canal reenvía el mismo pago, no entra dos veces. |

## Si da error
| Error | Causa | Solución |
|---|---|---|
| `CREATE INDEX failed because the following SET options have incorrect settings: 'QUOTED_IDENTIFIER'` | `sqlcmd` arranca con `QUOTED_IDENTIFIER OFF` y los índices filtrados lo exigen en `ON`. | `SET QUOTED_IDENTIFIER ON;` al inicio del script (ya está) o `sqlcmd -I`. |
| `INSERT failed because the following SET options have incorrect settings: 'QUOTED_IDENTIFIER'` | Lo mismo, al insertar en una tabla con índice filtrado. | Igual. Desde .NET no pasa: ADO.NET se conecta con `ON`. |
| `There are no primary or candidate keys in the referenced table 'dbo.Pagos' that match the referencing column list` | Una FK compuesta necesita un PK o `UNIQUE` con exactamente esas columnas. | `CONSTRAINT UQ_Pagos_Pago_Prestamo UNIQUE (PagoId, PrestamoId)`. |
| `Introducing FOREIGN KEY constraint ... may cause cycles or multiple cascade paths` | Dos caminos de `ON DELETE CASCADE` llegan a la misma tabla. | Dejar `NO ACTION` en uno de los caminos. |
| `Could not drop object 'dbo.Clientes' because it is referenced by a FOREIGN KEY constraint` | Se intentó borrar una tabla padre antes que sus hijas. | Borrar en orden inverso (PASO 1 de 03). |
| `Violation of UNIQUE KEY constraint ... The duplicate key value is (<NULL>)` | Un `UNIQUE` normal en SQL Server admite un solo `NULL`. | Índice único filtrado `WHERE columna IS NOT NULL`. |
| Un `CHECK` deja pasar un dato malo cuando una columna es `NULL` | Un `CHECK` que da desconocido (`NULL`) se acepta. | Escribir los `IS NULL` a mano, como en `CK_Prestamos_Fechas`. |
| `The maximum recursion 100 has been exhausted` en `sp_GenerarCuotas` | Un préstamo de más de 100 cuotas. | `OPTION (MAXRECURSION 360)` (ya está). |
| `El préstamo no existe o no está desembolsado` (50010) | Se generaron cuotas de un préstamo en solicitud. | Desembolsar primero (estado y fecha). |

## Cómo lo explico al evaluador
- Partí del enunciado sacando entidades y cardinalidades; las relaciones N:M (préstamo-garante y pago-cuota) las resolví con tablas puente con llave compuesta.
- Normalicé hasta 3FN: teléfonos y garantes a sus propias tablas (1FN), los datos del garante a `Clientes` (2FN), y provincia, sucursal del oficial y reglas del producto a sus tablas (3FN). La tasa pactada y la sucursal de origen se quedan en el préstamo porque son datos del contrato, no copias.
- Las reglas también están en la base, con FK, `CHECK`, `UNIQUE` y FK compuestas, porque la base es la última defensa si un programa falla; el script trae seis intentos que lo demuestran.
- Los índices salen de las preguntas del negocio: FK, cuotas pendientes por vencimiento (índice filtrado para cobros) y pagos por préstamo y fecha.

## Comandos
```bash
cd 11-diseno-base-de-datos
sqlcmd -S "(localdb)\MSSQLLocalDB" -f 65001 -i 03-crear-tablas.sql -i 04-datos-y-consultas.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -Q "DROP DATABASE DisenoPrestamos"      # borrar todo
```
El diagrama se ve en GitHub, en VS Code con la extensión "Markdown Preview Mermaid Support" o en mermaid.live. Con la base creada, SSMS también lo dibuja en "Database Diagrams".
