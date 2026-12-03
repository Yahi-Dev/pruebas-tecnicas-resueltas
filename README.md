# Pruebas técnicas resueltas

Material de consulta para pruebas técnicas de desarrollador .NET (C#, ASP.NET Core, EF Core, SQL Server, Angular y React). Cada carpeta es una prueba resuelta: trae su enunciado, el código funcionando, tests y una guía para copiar y pegar rápido. Dominio bancario siempre que se puede: clientes, cuentas, transacciones y préstamos.

## Empieza por aquí

1. [GUIA-90-MINUTOS.md](GUIA-90-MINUTOS.md): qué hacer minuto a minuto y a qué carpeta ir según lo que pida la prueba.
2. [00-chuleta/CHULETA.md](00-chuleta/CHULETA.md): comandos, errores comunes, teoría y cómo diagnosticar.
3. [01-plantilla-base](01-plantilla-base): solución .NET 8 lista para clonar y empezar a trabajar en menos de 5 minutos.

## Índice

| # | Proyecto | Úsalo cuando la prueba pida... |
|---|---|---|
| 00 | [chuleta](00-chuleta/CHULETA.md) | repasar en 5 minutos comandos, errores comunes, teoría y cómo diagnosticar |
| 01 | [plantilla-base](01-plantilla-base) | crear una API desde cero: CRUD con capas, EF Core, validaciones, manejo de errores y tests |
| 02 | [arreglar-api-con-errores](02-arreglar-api-con-errores) | encontrar y corregir errores en una API que ya existe |
| 03 | [microservicios-debug](03-microservicios-debug) | depurar servicios que se hablan por HTTP o por cola (timeouts, reintentos, duplicados, correlation ID) |
| 04 | [optimizacion-consultas](04-optimizacion-consultas) | optimizar consultas lentas en SQL Server o en EF Core |
| 05 | [code-review](05-code-review) | revisar un pull request y dejar comentarios |
| 06 | [plantilla-angular](06-plantilla-angular) | un frontend en Angular que consuma la API |
| 07 | [solid-antes-y-despues](07-solid-antes-y-despues) | explicar o aplicar los principios SOLID |
| 08 | [transferencia-entre-cuentas](08-transferencia-entre-cuentas) | mover dinero entre cuentas con transacción y control de concurrencia |
| 09 | [api-nivel-produccion](09-api-nivel-produccion) | una API lista para producción: logs, health checks, caché, versionado, rate limiting, Docker |
| 10 | [sql-consultas](10-sql-consultas) | escribir consultas SQL: JOIN, GROUP BY, CTE, funciones de ventana, stored procedures, vistas, triggers |
| 11 | [diseno-base-de-datos](11-diseno-base-de-datos) | diseñar un modelo de datos y normalizarlo |
| 12 | [algoritmos-csharp](12-algoritmos-csharp) | resolver katas o algoritmos en C# y explicar su Big O |
| 13 | [linq-ejercicios](13-linq-ejercicios) | consultas LINQ sobre colecciones en memoria |
| 14 | [dapper-y-ado-net](14-dapper-y-ado-net) | acceso a datos sin EF Core: ADO.NET o Dapper, stored procedures |
| 15 | [consumir-api-externa](15-consumir-api-externa) | integrar una API REST externa con reintentos, timeouts y caché |
| 16 | [servicio-soap](16-servicio-soap) | exponer o consumir un servicio SOAP (WSDL) |
| 17 | [mvc-razor-crud](17-mvc-razor-crud) | un CRUD con vistas (MVC y Razor) en vez de una API |
| 18 | [reportes-excel-pdf](18-reportes-excel-pdf) | generar reportes o estados de cuenta en Excel o PDF |
| 19 | [conciliacion-bancaria](19-conciliacion-bancaria) | comparar dos fuentes de datos y reportar coincidencias y diferencias |
| 20 | [procesos-programados](20-procesos-programados) | un proceso que corra cada cierto tiempo (BackgroundService, Hangfire) |
| 21 | [cqrs-mediatr](21-cqrs-mediatr) | CQRS, MediatR o pipeline behaviors |
| 22 | [patrones-de-diseno](22-patrones-de-diseno) | aplicar o explicar patrones de diseño |
| 23 | [clean-architecture](23-clean-architecture) | organizar una solución por capas y justificar cada decisión |
| 24 | [ddd-dominio-rico](24-ddd-dominio-rico) | modelar el dominio con las reglas dentro de las entidades (DDD) |
| 25 | [testing-completo](25-testing-completo) | escribir pruebas unitarias y de integración |
| 26 | [auth-jwt](26-auth-jwt) | login, JWT, roles y endpoints protegidos |
| 27 | [validador-cedula-dominicana](27-validador-cedula-dominicana) | validar la cédula dominicana |
| 28 | [calculadora-prestamos](28-calculadora-prestamos) | calcular la cuota de un préstamo y su tabla de amortización |
| 29 | [procesar-archivo-csv](29-procesar-archivo-csv) | leer, validar y resumir un archivo CSV |
| 30 | [react-consumo-api](30-react-consumo-api) | un frontend en React que consuma la API |

## Cómo están escritos los comentarios

Los comentarios son notas para copiar y pegar. Búscalos con Ctrl+F:

| Marca | Qué significa |
|---|---|
| `PARA USAR ESTE ARCHIVO` | qué hace el archivo, a qué carpeta va, de qué depende y qué hay que registrar o configurar |
| `PASO 1`, `PASO 2`... | el orden en que se arma algo |
| `CAMBIA AQUÍ` | lo que hay que renombrar o ajustar al copiarlo (entidad, cadena de conexión, rutas) |
| `SIN ESTO NO FUNCIONA` | líneas obligatorias y el error que sale si faltan |
| `OJO` | errores comunes o detalles fáciles de olvidar |
| `VA CONECTADO CON` | a qué otro archivo y método está ligado |

Cada README tiene las mismas secciones: **Enunciado**, **Copiar y pegar en N pasos**, **Archivos clave**, **Si da error**, **Cómo lo explico al evaluador** y **Comandos**.

## Requisitos

- .NET 8 SDK (`dotnet --list-sdks`).
- Node.js 20.19 o superior, solo para los proyectos de Angular y React.
- Opcional: SQL Server o LocalDB (casi todo arranca con SQLite o InMemory sin instalar nada) y Docker.

```bash
git clone https://github.com/Yahi-Dev/pruebas-tecnicas-resueltas.git
cd pruebas-tecnicas-resueltas/01-plantilla-base
dotnet test
```
