# Normalización paso a paso (de la planilla a 3FN)

## Punto de partida: la planilla del departamento de crédito

Así llega muchas veces el "sistema" que hay que pasar a base de datos: un Excel con una fila por préstamo.

| NoPrestamo | Fecha | CedulaCliente | NombreCliente | Telefonos | Municipio | Provincia | Producto | TasaProducto | Monto | Plazo | Garante1 | Garante2 | Oficial | SucursalOficial |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| PR-0001 | 2026-01-10 | 00100000001 | Ana Martínez | 809-555-0101, 829-555-0102 | Santiago de los Caballeros | Santiago | Personal | 18.00 | 150,000 | 24 | 00100000002 Luis Rodríguez | | Laura Jiménez | Santiago Centro |
| PR-0002 | 2026-02-03 | 00100000003 | Carmen Peña | 809-555-0301 | Santo Domingo Este | Santo Domingo | Vehículo | 14.50 | 850,000 | 60 | 00100000001 Ana Martínez | 00100000004 José Fernández | Ramón Herrera | Sede Central |
| PR-0003 | 2026-03-15 | 00100000001 | Ana Martínez | 809-555-0101 | Santiago de los Caballeros | Santiago | Personal | 18.00 | 40,000 | 12 | | | Laura Jiménez | Santiago Centro |

Problemas (las tres anomalías clásicas):
- **Actualización**: Ana cambia de teléfono y hay que corregirlo en todas sus filas. Si se olvida una (ya pasó: PR-0003 tiene un solo teléfono), los datos se contradicen.
- **Inserción**: no se puede registrar un cliente ni un producto nuevo hasta que tenga un préstamo.
- **Borrado**: si se borra PR-0002, se pierde que José Fernández existe y fue garante.

## 1FN: valores atómicos y sin grupos repetidos

Regla: cada celda tiene un solo valor, no hay columnas que se repiten (Garante1, Garante2...) y cada fila tiene una llave.

Qué se rompe:
- `Telefonos` tiene dos valores en una celda → una fila por teléfono.
- `Garante1`, `Garante2` es un grupo repetido (¿y si piden tres?) → una fila por garante.
- `Garante1` mezcla cédula y nombre en un campo → se separan.

Resultado:

**Prestamos** (llave: NoPrestamo)
| NoPrestamo | Fecha | CedulaCliente | NombreCliente | Municipio | Provincia | Producto | TasaProducto | Monto | Plazo | Oficial | SucursalOficial |
|---|---|---|---|---|---|---|---|---|---|---|---|

**TelefonosCliente** (llave: CedulaCliente + Telefono)
| CedulaCliente | Telefono |
|---|---|

**PrestamoGarantes** (llave: NoPrestamo + CedulaGarante)
| NoPrestamo | CedulaGarante | NombreGarante |
|---|---|---|

## 2FN: nada depende de solo una parte de una llave compuesta

Regla: estar en 1FN y que cada columna que no es llave dependa de **toda** la llave, no de una parte. Solo puede fallar en tablas con llave compuesta.

Qué se rompe:
- En **PrestamoGarantes** la llave es (NoPrestamo, CedulaGarante), pero `NombreGarante` depende solo de `CedulaGarante`. El nombre de un garante se repetiría en cada préstamo que garantiza.

Arreglo: los datos de la persona van a una tabla de personas. Como un garante también puede ser cliente (Ana es deudora de PR-0001 y garante de PR-0002), deudores y garantes comparten la tabla **Clientes**:

**Clientes** (llave: Cedula)
| Cedula | Nombre | Municipio | Provincia |
|---|---|---|---|

**PrestamoGarantes** (llave: NoPrestamo + CedulaGarante)
| NoPrestamo | CedulaGarante |
|---|---|

Y **Prestamos** se queda solo con la cédula del cliente (`NombreCliente`, `Municipio` y `Provincia` se mudan a Clientes, porque dependen del cliente y no del préstamo).

## 3FN: nada depende de otra columna que no es llave (dependencias transitivas)

Regla: estar en 2FN y que ninguna columna que no es llave dependa de otra columna que tampoco es llave. "Cada dato depende de la llave, de toda la llave y de nada más que la llave".

Qué se rompe:
- En **Clientes**: `Cedula → Municipio → Provincia`. La provincia depende del municipio, no del cliente. Si se escribe mal una vez ("Santigo"), hay dos provincias.
- En **Prestamos**: `NoPrestamo → Oficial → SucursalOficial`. La sucursal del oficial depende del oficial.
- En **Prestamos**: `NoPrestamo → Producto → TasaProducto`. La tasa del catálogo depende del producto.

Arreglo:

**Provincias** (ProvinciaId, Nombre) · **Municipios** (MunicipioId, ProvinciaId, Nombre) · Clientes guarda solo `MunicipioId`.

**Oficiales** (OficialId, Nombre, SucursalId) · **Sucursales** (SucursalId, Nombre, MunicipioId).

**ProductosPrestamo** (ProductoId, Nombre, TasaAnualMinima, TasaAnualMaxima, PlazoMaximoMeses, MontoMaximo).

### Ojo: lo que parece redundante pero no lo es

- **La tasa del préstamo se queda en Prestamos** (`TasaAnual`). No es una copia de la tasa del producto: es la tasa **pactada** en el contrato. Si mañana el producto sube al 20 %, los préstamos ya firmados no cambian. El producto guarda rangos (mínima y máxima) y el préstamo guarda lo acordado: son dos hechos distintos.
- **La sucursal del préstamo se queda en Prestamos** (`SucursalId`), aunque el oficial también tenga sucursal. Es la sucursal donde se **originó** el préstamo; si el oficial se muda de sucursal, el préstamo no se mueve.
- **El monto de la cuota no se guarda como columna normal**: es `Capital + Interes`, así que va como columna calculada. Lo mismo con "cuota vencida": se calcula con `FechaVencimiento < hoy AND Estado <> 'PAGADA'`; si se guardara, habría que actualizarla todos los días.

## Resultado final (3FN)

| Tabla | Llave | Depende de la llave |
|---|---|---|
| Provincias | ProvinciaId | Nombre |
| Municipios | MunicipioId | ProvinciaId, Nombre |
| Sucursales | SucursalId | Nombre, MunicipioId |
| Oficiales | OficialId | Nombre, Email, SucursalId, Activo |
| Clientes | ClienteId (y Cedula única) | Nombres, Apellidos, FechaNacimiento, Email, MunicipioId, Direccion, IngresoMensual |
| TelefonosCliente | TelefonoId (y ClienteId + Numero único) | Tipo, EsPrincipal |
| ProductosPrestamo | ProductoId (y Codigo único) | Nombre, rangos de tasa, plazo y monto |
| Prestamos | PrestamoId (y NumeroPrestamo único) | ClienteId, ProductoId, OficialId, SucursalId, Monto, TasaAnual, PlazoMeses, fechas, Estado |
| PrestamoGarantes | PrestamoId + ClienteId | (nada más: es la relación) |
| Garantias | GarantiaId | PrestamoId, Tipo, Descripcion, ValorTasado |
| Cuotas | PrestamoId + NumeroCuota | FechaVencimiento, Capital, Interes, pagado y Estado |
| Pagos | PagoId (y Referencia única) | PrestamoId, FechaPago, Monto, Canal |
| PagoAplicaciones | PagoId + NumeroCuota | PrestamoId, MontoCapital, MontoInteres, MontoMora |

## ¿Y después de 3FN?

- **BCNF**: toda dependencia tiene que salir de una llave candidata. Este modelo ya la cumple; en la práctica casi todo modelo en 3FN bien hecho está en BCNF.
- **Desnormalizar a propósito** solo con una razón medida: por ejemplo, guardar `SaldoPendiente` en Prestamos para que la pantalla principal no sume todas las cuotas en cada consulta. Si se hace, se actualiza en la misma transacción que el pago y se documenta.
- Para reportes pesados se usa otra base (data warehouse, modelo estrella), no se desnormaliza la base transaccional.
