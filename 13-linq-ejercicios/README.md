# 13 - Ejercicios de LINQ (clientes, cuentas y transacciones)

## Enunciado
> Con listas en memoria de clientes, cuentas y transacciones, resuelve con LINQ: filtros, proyecciones, ordenamiento, búsquedas, `Any`/`All`, conteos y sumas, agrupaciones, joins, `SelectMany`, `Distinct`, paginación con `Skip`/`Take`, y consultas de negocio como "top 3 clientes con más saldo" o "total depositado por mes".

Son 20 ejercicios en un solo archivo, cada uno con su resultado, y 37 tests. Los datos son los mismos de [10-sql-consultas](../10-sql-consultas/02-datos.sql), así que casi todos los ejercicios se pueden comparar con su consulta SQL y dan el mismo resultado. Los casos difíciles están a propósito en los datos: un cliente sin cuentas, dos cuentas sin movimientos, un depósito duplicado, dos clientes con el mismo email y uno sin email.

## Copiar y pegar en 4 pasos
1. Busca el ejercicio en la tabla de abajo; el método está en [Ejercicios.cs](src/LinqEjercicios/Ejercicios.cs) con el resultado esperado en el comentario.
2. Copia el método y cambia los nombres de tus clases. Si el enunciado trae sus propios datos, cópialos con el formato de [DatosDePrueba.cs](src/LinqEjercicios/Datos/DatosDePrueba.cs) (records y listas).
3. Si necesitas un tipo de resultado, cópialo del final de `Ejercicios.cs` (`NombreYCantidad`, `TotalMensual`...) o usa un tipo anónimo (`new { c.Nombre, Total = ... }`) si no sale del método.
4. Pruébalo con un test como los de [EjerciciosTests.cs](tests/LinqEjercicios.Tests/EjerciciosTests.cs) o imprímelo en `Program.cs`.

| # | Ejercicio | Operadores | Resultado con estos datos | SQL en 10 |
|---|---|---|---|---|
| 1 | Cuentas con saldo mayor a 50,000 | `Where` | 1000000002, 1000000005, 1000000011 | `WHERE` |
| 2 | Nombre y email (texto si no tiene) | `Select` + `??` | 12 contactos; Pedro Almonte "(sin email)" | 32 |
| 3 | Clientes por provincia y nombre | `OrderBy` + `ThenBy` | Distrito Nacional primero, Santiago al final | `ORDER BY` |
| 4 | Buscar por cédula | `FirstOrDefault` | El cliente o `null` | `WHERE` |
| 5 | ¿Alguno sin email? ¿Saldos no negativos? | `Any`, `All` | `true`, `true` | `EXISTS` |
| 6 | Cuentas de ahorro activas | `Count(predicado)` | 9 | `COUNT(*)` |
| 7 | Estadísticas de las cuentas en pesos | `Sum`, `Average`, `Max`, `Min`, `MaxBy` | 587,500.00 / 45,192.31 / 190,000.00 / 0.00 | 10 |
| 8 | Cuentas y saldo por tipo | `GroupBy` | Ahorro 10 y 155,000.00; Corriente 3 y 432,500.00 | `GROUP BY` |
| 9 | Clientes con más de una cuenta | `GroupBy` + `Where` + `Join` | Ana Martínez 3, Carmen Peña 2, María Gómez 2 | 6 |
| 10 | Transacción con cuenta y cliente | `join ... on ... equals` (sintaxis de consulta) | 46 filas | `INNER JOIN`, como la 1 |
| 11 | Cuentas por cliente, incluidos los que no tienen | `GroupJoin` (LEFT JOIN) | 12 filas, Rafael Díaz con 0 | 3 (allá cuenta solo las activas) |
| 12 | Cuentas de los clientes de una provincia | `SelectMany` | Santiago: 4 cuentas | 13 |
| 13 | Provincias con clientes | `Distinct` | 4 provincias | `DISTINCT` |
| 14 | Página 2 de 5 transacciones | `OrderByDescending` + `Skip` + `Take` | 41, 40, 39, 38, 37 | 30 |
| 15 | Top 3 clientes con más saldo en pesos | `GroupBy` + `OrderByDescending` + `Take` | Rosa 190,000; Carmen 183,000; Ana 101,500 | 23 |
| 16 | Total depositado por mes | `GroupBy` con clave compuesta | 542,000 / 135,000 / 86,500 | 7 |
| 17 | Saldo acumulado de una cuenta | `OrderBy` + `Select` con acumulador | 50,000 → ... → 34,000 | 17 |
| 18 | Transacciones duplicadas | `GroupBy` + `Where(g => g.Count() > 1)` | 17 y 18 | 24 |
| 19 | Clientes sin movimientos en marzo | `Except` | 6, 9 y 11 | `NOT EXISTS`, como la 11 |
| 20 | Búsquedas por clave | `ToDictionary`, `ToLookup` | Saldo de 1000000005: 175,000.00 | - |

## Archivos clave
| Archivo | Para qué sirve | Qué tocar si lo reutilizo |
|---|---|---|
| [src/LinqEjercicios/Ejercicios.cs](src/LinqEjercicios/Ejercicios.cs) | Los 20 ejercicios, con resultado, `OJO` y consulta SQL equivalente; al final, los records de resultado. | Nombres de clases y propiedades. |
| [src/LinqEjercicios/Datos/Modelos.cs](src/LinqEjercicios/Datos/Modelos.cs) | Records `Cliente`, `Cuenta`, `Transaccion` y sus enums; `MontoConSigno` (+ entra, - sale). | Tus propiedades. |
| [src/LinqEjercicios/Datos/DatosDePrueba.cs](src/LinqEjercicios/Datos/DatosDePrueba.cs) | 12 clientes, 15 cuentas y 46 transacciones, los mismos de `10-sql-consultas`. | Los datos del enunciado. |
| [src/LinqEjercicios/Program.cs](src/LinqEjercicios/Program.cs) | Imprime el resultado de cada ejercicio. | Nada. |
| [tests/LinqEjercicios.Tests/EjerciciosTests.cs](tests/LinqEjercicios.Tests/EjerciciosTests.cs) | Un test por ejercicio, los errores típicos provocados a propósito y la ejecución diferida. | Los valores esperados. |

## LINQ y SQL lado a lado
| SQL | LINQ | Ojo |
|---|---|---|
| `WHERE` | `Where(x => ...)` | |
| `SELECT a, b` | `Select(x => new { x.A, x.B })` | |
| `ORDER BY a, b DESC` | `OrderBy(x => x.A).ThenByDescending(x => x.B)` | Un segundo `OrderBy` borra el primero. |
| `TOP n` / `OFFSET ... FETCH` | `Take(n)` / `Skip(m).Take(n)` | Ordenar antes, con un desempate único. |
| `DISTINCT` | `Distinct()` / `DistinctBy(x => x.Clave)` | `DistinctBy` es de .NET 6+. |
| `COUNT`, `SUM`, `AVG`, `MAX`, `MIN` | `Count`, `Sum`, `Average`, `Max`, `Min` | Con lista vacía, `Sum` da 0 y el resto lanza. |
| `GROUP BY` + `HAVING` | `GroupBy(x => x.Clave).Where(g => g.Count() > 1)` | Varias claves: `GroupBy(x => new { x.A, x.B })`. |
| `INNER JOIN` | `Join` o `from a in ... join b in ... on a.Id equals b.AId` | En la sintaxis de consulta es `equals`, no `==`. |
| `LEFT JOIN` | `GroupJoin` o `join ... into g from b in g.DefaultIfEmpty()` | Del lado derecho puede venir `null`. |
| `EXISTS` / `NOT EXISTS` | `Any(...)` / `!Any(...)` | `Any()` en vez de `Count() > 0`: se detiene en el primero. |
| `IN (lista)` | `lista.Contains(x.Id)` | Con EF Core se traduce a `IN`. |
| `UNION` / `UNION ALL` / `INTERSECT` / `EXCEPT` | `Union` / `Concat` / `Intersect` / `Except` | `Union`, `Intersect` y `Except` quitan repetidos. |
| `CROSS APPLY` | `SelectMany` | |
| `ROW_NUMBER()` | `Select((x, i) => new { x, Fila = i + 1 })` | |
| `SUM() OVER (ORDER BY ...)` | `Select` con una variable acumuladora y `ToList()` | LINQ no tiene funciones de ventana. |

### Ejecución diferida, `IEnumerable` e `IQueryable`
- `Where`, `Select`, `OrderBy`, `GroupBy` y compañía no hacen nada al escribirlos: la consulta corre cuando se recorre (`foreach`, `ToList`, `Count`, `First`). Si la recorres dos veces, corre dos veces. `ToList()`/`ToArray()` la ejecutan una vez y guardan el resultado (test `EjecucionDiferida_LaConsultaCorreCuandoSeRecorre`).
- `IEnumerable<T>` (listas en memoria): LINQ to Objects, las lambdas son código C#.
- `IQueryable<T>` (EF Core): las lambdas se traducen a SQL y la consulta corre en la base al materializarla. Por eso los filtros van **antes** del `ToList()`: `db.Cuentas.Where(...).ToListAsync()` filtra en SQL; `db.Cuentas.ToList().Where(...)` trae la tabla entera y filtra en memoria.
- Con EF Core no todo se traduce: un método o una propiedad calculada propia (como `MontoConSigno`) dentro de la consulta da error. Usa columnas mapeadas o pásalo a memoria después de filtrar.
- Para solo leer con EF Core, `AsNoTracking()`; para varias búsquedas por clave en memoria, arma un `ToDictionary`/`ToLookup` una vez (O(1) por búsqueda) en vez de un `First` dentro de un ciclo (O(n) por búsqueda).

## Si da error
| Error | Causa | Solución |
|---|---|---|
| `InvalidOperationException: Sequence contains no elements` | `First()`, `Single()`, `Average`, `Max` o `Min` sobre una secuencia vacía. | `FirstOrDefault()`, preguntar `Any()` antes, o `Max(x => (decimal?)x.Saldo)`, que devuelve `null`. |
| `InvalidOperationException: Sequence contains no matching element` | `First(predicado)` y ninguno cumple. | `FirstOrDefault(predicado)` y manejar el `null`. |
| `InvalidOperationException: Sequence contains more than one matching element` | `Single(predicado)` y cumplen dos o más (por ejemplo, el email que comparten los clientes 1 y 11). | `First` si cualquiera sirve; si debía ser único, es un problema de datos. |
| `ArgumentException: An item with the same key has already been added. Key: ...` | `ToDictionary` con una clave repetida. | `ToLookup`, `GroupBy` antes, o `DistinctBy(x => x.Clave).ToDictionary(...)`. |
| `KeyNotFoundException: The given key '...' was not present in the dictionary.` | Leer `dic[clave]` con una clave que no existe. | `dic.TryGetValue(clave, out var valor)` o `dic.GetValueOrDefault(clave)`. |
| `InvalidOperationException: Collection was modified; enumeration operation may not execute.` | Agregar o quitar de la lista dentro del `foreach` que la recorre. | Recorrer una copia (`.ToList()`) o `lista.RemoveAll(x => ...)`. |
| `NullReferenceException` en `Where(c => c.Email.Contains("@"))` | Algún elemento tiene la propiedad en `null` (Pedro Almonte no tiene email). | `c.Email != null && c.Email.Contains("@")` o `c.Email?.Contains("@") == true`. |
| `The LINQ expression '...' could not be translated. Either rewrite the query in a form that can be translated, or switch to client evaluation explicitly...` | EF Core no sabe pasar a SQL un método o propiedad propia. | Reescribir con columnas mapeadas o filtrar primero y seguir en memoria con `AsEnumerable()`. |
| El saldo acumulado sale el doble la segunda vez | La consulta usa una variable de afuera y se recorrió dos veces. | `ToList()` al final (ejercicio 17). |
| `Ana María Martínez` aparece antes que `Ana Martínez` | `OrderBy` compara texto según la cultura: la "í" cuenta como "i". | Es lo esperado; con `StringComparer.Ordinal` el orden cambia. |
| `CS1061: 'IEnumerable<...>' does not contain a definition for 'Order'` | `Order()` es de .NET 7+ y `MaxBy`/`DistinctBy` de .NET 6+. | `OrderBy(x => x)` en versiones anteriores, o subir el `TargetFramework`. |

## Cómo lo explico al evaluador
- LINQ es SQL sobre colecciones: `Where` es el `WHERE`, `GroupBy` + `Where` es el `HAVING` y `GroupJoin` es el `LEFT JOIN`. Usé los mismos datos que en las consultas SQL y los resultados coinciden.
- Elijo el operador por lo que dice: `Any` en vez de `Count() > 0` porque se detiene en el primero; `FirstOrDefault` si puede no existir; `Single` cuando dos resultados serían un error; `ToDictionary` si voy a buscar muchas veces por clave.
- La ejecución es diferida: la consulta corre al recorrerla y `ToList()` la materializa. Con EF Core es `IQueryable` y se traduce a SQL, así que filtro y proyecto antes de materializar para que el trabajo lo haga la base.
- Cada ejercicio tiene su test con el resultado esperado, y los casos borde (cliente sin cuentas, email `null`, listas vacías, claves repetidas) están en los datos a propósito.

## Comandos
```bash
cd 13-linq-ejercicios
dotnet run --project src/LinqEjercicios        # imprime los 20 ejercicios
dotnet test                                    # 37 tests
dotnet test --filter "FullyQualifiedName~Paginar"
```
