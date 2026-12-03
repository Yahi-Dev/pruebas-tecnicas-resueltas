# Modelo entidad-relación

Sistema de préstamos de una entidad financiera. GitHub dibuja el diagrama; en otro visor, pega el bloque en [mermaid.live](https://mermaid.live).

Cómo leer las patas: `||` exactamente uno, `o|` cero o uno, `|{` uno o muchos, `o{` cero o muchos.

```mermaid
erDiagram
    PROVINCIAS ||--|{ MUNICIPIOS : "tiene"
    MUNICIPIOS ||--o{ CLIENTES : "vive en"
    MUNICIPIOS ||--o{ SUCURSALES : "ubicada en"
    SUCURSALES ||--o{ OFICIALES : "trabaja en"
    CLIENTES ||--o{ TELEFONOS_CLIENTE : "tiene"
    CLIENTES ||--o{ PRESTAMOS : "solicita"
    PRODUCTOS_PRESTAMO ||--o{ PRESTAMOS : "se otorga como"
    OFICIALES ||--o{ PRESTAMOS : "gestiona"
    SUCURSALES ||--o{ PRESTAMOS : "origina"
    PRESTAMOS ||--o{ PRESTAMO_GARANTES : "respaldado por"
    CLIENTES ||--o{ PRESTAMO_GARANTES : "es garante en"
    PRESTAMOS ||--o{ GARANTIAS : "asegurado con"
    PRESTAMOS ||--o{ CUOTAS : "se paga en"
    PRESTAMOS ||--o{ PAGOS : "recibe"
    PAGOS ||--|{ PAGO_APLICACIONES : "se reparte en"
    CUOTAS ||--o{ PAGO_APLICACIONES : "cubierta por"

    CLIENTES {
        int ClienteId PK
        char Cedula UK "11 dígitos"
        string Nombres
        string Apellidos
        date FechaNacimiento
        string Email UK "opcional"
        int MunicipioId FK
        string Direccion
        decimal IngresoMensual
    }
    TELEFONOS_CLIENTE {
        int TelefonoId PK
        int ClienteId FK
        string Numero
        string Tipo "MOVIL, CASA, TRABAJO"
        bit EsPrincipal "uno por cliente"
    }
    PRODUCTOS_PRESTAMO {
        int ProductoId PK
        string Codigo UK
        string Nombre
        decimal TasaAnualMinima
        decimal TasaAnualMaxima
        int PlazoMaximoMeses
        decimal MontoMaximo
    }
    PRESTAMOS {
        int PrestamoId PK
        string NumeroPrestamo UK
        int ClienteId FK "deudor"
        int ProductoId FK
        int OficialId FK
        int SucursalId FK
        decimal Monto
        decimal TasaAnual "pactada"
        int PlazoMeses
        date FechaSolicitud
        date FechaDesembolso
        string Estado
    }
    PRESTAMO_GARANTES {
        int PrestamoId PK, FK
        int ClienteId PK, FK "garante"
    }
    GARANTIAS {
        int GarantiaId PK
        int PrestamoId FK
        string Tipo
        string Descripcion
        decimal ValorTasado
    }
    CUOTAS {
        int PrestamoId PK, FK
        int NumeroCuota PK
        date FechaVencimiento
        decimal Capital
        decimal Interes
        decimal CapitalPagado
        decimal InteresPagado
        string Estado "PENDIENTE, PARCIAL, PAGADA"
    }
    PAGOS {
        bigint PagoId PK
        int PrestamoId FK
        datetime FechaPago
        decimal Monto
        string Canal
        string Referencia UK "idempotencia"
    }
    PAGO_APLICACIONES {
        bigint PagoId PK, FK
        int NumeroCuota PK, FK
        int PrestamoId FK
        decimal MontoCapital
        decimal MontoInteres
        decimal MontoMora
    }
```

## Entidades y por qué existen

| Entidad | Qué guarda | Relación clave |
|---|---|---|
| Clientes | Deudores y garantes (una persona puede ser las dos cosas). | 1 cliente → N préstamos; N:M con préstamos como garante. |
| TelefonosCliente | Un renglón por teléfono. | Sale de la 1FN: un campo "teléfonos" con varios valores no es atómico. |
| Provincias, Municipios | Catálogo geográfico. | Sale de la 3FN: la provincia depende del municipio, no del cliente. |
| Sucursales, Oficiales | Dónde se origina el préstamo y quién lo gestiona. | 1 sucursal → N oficiales. |
| ProductosPrestamo | Reglas del producto: rangos de tasa, plazo y monto máximo. | 1 producto → N préstamos. |
| Prestamos | El contrato: monto, tasa **pactada**, plazo, fechas y estado. | Centro del modelo. |
| PrestamoGarantes | Tabla puente de la relación N:M préstamo-garante. | PK compuesta (PrestamoId, ClienteId). |
| Garantias | Bienes que respaldan el préstamo (vehículo, inmueble, certificado). | 1 préstamo → N garantías. |
| Cuotas | Tabla de amortización: una fila por cuota. | PK compuesta (PrestamoId, NumeroCuota). |
| Pagos | Cada pago que entra, con su canal y referencia única. | 1 préstamo → N pagos. |
| PagoAplicaciones | Cuánto de cada pago fue a capital, interés y mora de cada cuota. | N:M pago-cuota: un pago cubre varias cuotas y una cuota se paga con varios pagos. |

## Cardinalidades que conviene decir en voz alta
- Un cliente puede no tener préstamos (recién registrado) o tener muchos: `||--o{`.
- Un préstamo tiene exactamente un deudor, un producto, un oficial y una sucursal: FK `NOT NULL`.
- Un préstamo solicitado todavía no tiene cuotas; se generan al desembolsar: `o{` y no `|{`.
- Un pago siempre se aplica al menos a una cuota: `|{`.
- Préstamo y garante es N:M, por eso hay tabla puente; si la regla fuera "un solo garante", bastaría una FK `GaranteId` en Prestamos.
