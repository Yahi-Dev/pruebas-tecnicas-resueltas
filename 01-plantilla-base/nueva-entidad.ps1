# PARA USAR ESTE ARCHIVO
# Qué hace: crea una entidad nueva copiando el patrón de Producto: entidad, DTOs, validadores, repositorio,
#           servicio, configuración EF, controller y tests. Además agrega el DbSet en AppDbContext.cs y
#           registra el repositorio y el servicio en Program.cs.
# Dónde va: en la raíz de la solución (junto al .sln).
# Depende de: los archivos de Producto (no los borres hasta terminar de generar entidades) y las marcas
#             "NUEVA-ENTIDAD" de AppDbContext.cs y Program.cs.
# Uso:
#   .\nueva-entidad.ps1 Cliente                      -> Cliente / Clientes
#   .\nueva-entidad.ps1 Transaccion Transacciones    -> el plural se pasa a mano si no es solo +s / +es
# OJO: si sale "running scripts is disabled on this system", córrelo así:
#   powershell -ExecutionPolicy Bypass -File .\nueva-entidad.ps1 Cliente

param(
    [Parameter(Mandatory = $true)][string]$Nombre,
    [string]$Plural
)

$ErrorActionPreference = 'Stop'
$raiz = $PSScriptRoot
$utf8SinBom = New-Object System.Text.UTF8Encoding $false

# PASO 1: validar el nombre y calcular el plural (vocal final -> +s, consonante -> +es).
if ($Nombre -cnotmatch '^[A-Z][A-Za-z0-9]*$') {
    throw "El nombre debe ir en PascalCase, sin espacios ni tildes. Ejemplo: Cliente, Prestamo, TipoCuenta"
}
if (-not $Plural) {
    if ($Nombre -match '[aeiou]$') { $Plural = "${Nombre}s" } else { $Plural = "${Nombre}es" }
}
$nombreMin = $Nombre.Substring(0, 1).ToLower() + $Nombre.Substring(1)
$pluralMin = $Plural.Substring(0, 1).ToLower() + $Plural.Substring(1)

function Convertir([string]$texto) {
    # OJO: el orden importa: primero el plural ("Productos") y luego el singular ("Producto").
    return $texto.Replace('Productos', $Plural).Replace('Producto', $Nombre).Replace('productos', $pluralMin).Replace('producto', $nombreMin)
}

function Insertar-AntesDe([string]$archivo, [string]$marca, [string[]]$lineasNuevas) {
    $texto = [IO.File]::ReadAllText($archivo, [Text.Encoding]::UTF8)
    $salto = if ($texto.Contains("`r`n")) { "`r`n" } else { "`n" }
    $lineas = [System.Collections.Generic.List[string]]($texto -split "`r?`n")
    $i = $lineas.FindIndex({ param($l) $l.Contains($marca) })
    if ($i -lt 0) { throw "No encontré la marca '$marca' en $archivo. ¿La borraste?" }
    $lineas.InsertRange($i, $lineasNuevas)
    [IO.File]::WriteAllText($archivo, ($lineas -join $salto), $utf8SinBom)
}

function Insertar-UsingDespuesDelUltimo([string]$archivo, [string]$lineaUsing) {
    $texto = [IO.File]::ReadAllText($archivo, [Text.Encoding]::UTF8)
    if ($texto.Contains($lineaUsing)) { return }
    $salto = if ($texto.Contains("`r`n")) { "`r`n" } else { "`n" }
    $lineas = [System.Collections.Generic.List[string]]($texto -split "`r?`n")
    # OJO: solo cuentan las directivas del inicio ("using X.Y;"), no un "using (var scope = ...)" del código.
    $ultimo = -1
    for ($j = 0; $j -lt $lineas.Count; $j++) {
        $l = $lineas[$j].Trim()
        if ($l -match '^using\s+[\w\.]+\s*;') { $ultimo = $j }
        elseif ($l -ne '' -and -not $l.StartsWith('//')) { break }
    }
    $lineas.Insert($ultimo + 1, $lineaUsing)
    [IO.File]::WriteAllText($archivo, ($lineas -join $salto), $utf8SinBom)
}

# PASO 2: archivos de Producto que se copian (CAMBIA AQUÍ si agregas archivos nuevos al patrón).
$origenes = @(
    'src/Domain/Entities/Producto.cs',
    'src/Application/Productos/ProductoDtos.cs',
    'src/Application/Productos/ProductoValidator.cs',
    'src/Application/Productos/IProductoRepository.cs',
    'src/Application/Productos/IProductoService.cs',
    'src/Application/Productos/ProductoService.cs',
    'src/Infrastructure/Persistence/Configurations/ProductoConfiguration.cs',
    'src/Infrastructure/Repositories/ProductoRepository.cs',
    'src/Api/Controllers/ProductosController.cs',
    'tests/Tests/Productos/ProductoServiceTests.cs',
    'tests/Tests/Productos/ProductosApiTests.cs'
)

foreach ($origen in $origenes) {
    if (-not (Test-Path (Join-Path $raiz $origen))) { throw "Falta $origen. El script copia el patrón de Producto." }
    $destino = Join-Path $raiz (Convertir $origen)
    if (Test-Path $destino) { throw "Ya existe $(Convertir $origen). No se cambió nada." }
}

# PASO 3: copiar y renombrar.
Write-Host "Creando $Nombre ($Plural)..." -ForegroundColor Cyan
foreach ($origen in $origenes) {
    $destinoRel = Convertir $origen
    $destino = Join-Path $raiz $destinoRel
    New-Item -ItemType Directory -Force -Path (Split-Path $destino) | Out-Null
    $contenido = Convertir ([IO.File]::ReadAllText((Join-Path $raiz $origen), [Text.Encoding]::UTF8))
    [IO.File]::WriteAllText($destino, $contenido, $utf8SinBom)
    Write-Host "  creado  $destinoRel"
}

# PASO 4: DbSet en AppDbContext.cs y registros en Program.cs.
# VA CONECTADO CON: las líneas "// NUEVA-ENTIDAD: ..." de esos dos archivos.
$dbContext = Join-Path $raiz 'src/Infrastructure/Persistence/AppDbContext.cs'
Insertar-AntesDe $dbContext '// NUEVA-ENTIDAD: DbSet' @("    public DbSet<$Nombre> $Plural => Set<$Nombre>();")
Write-Host "  editado src/Infrastructure/Persistence/AppDbContext.cs (DbSet<$Nombre>)"

$program = Join-Path $raiz 'src/Api/Program.cs'
Insertar-UsingDespuesDelUltimo $program "using Application.$Plural;"
Insertar-AntesDe $program '// NUEVA-ENTIDAD: servicios' @(
    "builder.Services.AddScoped<I${Nombre}Repository, ${Nombre}Repository>();",
    "builder.Services.AddScoped<I${Nombre}Service, ${Nombre}Service>();")
Write-Host "  editado src/Api/Program.cs (AddScoped de repositorio y servicio)"

# PASO 5: con Sqlite, EnsureCreated no agrega tablas a una base que ya existe: se borra app.db para que se cree de nuevo.
$bd = Join-Path $raiz 'src/Api/app.db'
if (Test-Path $bd) {
    Remove-Item "$bd*" -Force
    Write-Host "  borrado src/Api/app.db (se vuelve a crear con la tabla $Plural al arrancar)"
}

Write-Host ""
Write-Host "Listo. Siguientes pasos:" -ForegroundColor Green
Write-Host "  1. Ajusta los campos de $Nombre donde dice CAMBIA AQUÍ (entidad, DTOs, validador, configuración, servicio y tests)."
Write-Host "  2. dotnet build ; dotnet test"
Write-Host "  3. Solo si usas SqlServer: dotnet ef migrations add Agrega$Nombre -p src/Infrastructure -s src/Api -o Persistence/Migrations"
