#!/usr/bin/env bash
# PARA USAR ESTE ARCHIVO
# Qué hace: lo mismo que nueva-entidad.ps1, para Git Bash, Linux o Mac: copia el patrón de Producto
#           (entidad, DTOs, validadores, repositorio, servicio, configuración EF, controller y tests),
#           agrega el DbSet en AppDbContext.cs y registra repositorio y servicio en Program.cs.
# Dónde va: en la raíz de la solución (junto al .sln).
# Uso:
#   ./nueva-entidad.sh Cliente
#   ./nueva-entidad.sh Transaccion Transacciones     # plural a mano si no es solo +s / +es
# OJO: si sale "Permission denied", corre primero: chmod +x nueva-entidad.sh

set -euo pipefail

NOMBRE="${1:-}"
PLURAL="${2:-}"

# PASO 1: validar el nombre y calcular el plural (vocal final -> +s, consonante -> +es).
if [[ ! "$NOMBRE" =~ ^[A-Z][A-Za-z0-9]*$ ]]; then
  echo "Uso: ./nueva-entidad.sh NombreEnPascalCase [Plural]   (ej. ./nueva-entidad.sh Cliente)"
  exit 1
fi
if [[ -z "$PLURAL" ]]; then
  if [[ "$NOMBRE" =~ [aeiou]$ ]]; then PLURAL="${NOMBRE}s"; else PLURAL="${NOMBRE}es"; fi
fi
NOMBRE_MIN="$(echo "${NOMBRE:0:1}" | tr '[:upper:]' '[:lower:]')${NOMBRE:1}"
PLURAL_MIN="$(echo "${PLURAL:0:1}" | tr '[:upper:]' '[:lower:]')${PLURAL:1}"

cd "$(dirname "$0")"

# OJO: el orden importa: primero el plural ("Productos") y luego el singular ("Producto").
convertir() {
  sed -e "s/Productos/${PLURAL}/g" -e "s/Producto/${NOMBRE}/g" \
      -e "s/productos/${PLURAL_MIN}/g" -e "s/producto/${NOMBRE_MIN}/g"
}

# Inserta una línea antes de la que contiene la marca (respeta CRLF si el archivo lo usa).
insertar_antes() {
  local archivo="$1" marca="$2" linea="$3"
  grep -qF "$marca" "$archivo" || { echo "No encontré la marca '$marca' en $archivo"; exit 1; }
  awk -v m="$marca" -v l="$linea" 'index($0, m) { cr = ($0 ~ /\r$/) ? "\r" : ""; print l cr } { print }' \
    "$archivo" > "$archivo.tmp" && mv "$archivo.tmp" "$archivo"
}

# Inserta un using después de la última directiva "using X.Y;" del inicio del archivo.
# OJO: no cuenta un "using (var scope = ...)" del código; se detiene en la primera línea de código.
insertar_using() {
  local archivo="$1" linea="$2"
  grep -qF "$linea" "$archivo" && return 0
  awk -v l="$linea" '{ lineas[NR] = $0 }
    !fin && /^using [A-Za-z0-9_.]+ *;/ { ultimo = NR; next }
    !fin && $0 !~ /^[ \t\r]*$/ && $0 !~ /^[ \t]*\/\// { fin = 1 }
    END { for (i = 1; i <= NR; i++) { print lineas[i]; if (i == ultimo) { cr = (lineas[i] ~ /\r$/) ? "\r" : ""; print l cr } } }' \
    "$archivo" > "$archivo.tmp" && mv "$archivo.tmp" "$archivo"
}

# PASO 2: archivos de Producto que se copian (CAMBIA AQUÍ si agregas archivos nuevos al patrón).
ORIGENES=(
  "src/Domain/Entities/Producto.cs"
  "src/Application/Productos/ProductoDtos.cs"
  "src/Application/Productos/ProductoValidator.cs"
  "src/Application/Productos/IProductoRepository.cs"
  "src/Application/Productos/IProductoService.cs"
  "src/Application/Productos/ProductoService.cs"
  "src/Infrastructure/Persistence/Configurations/ProductoConfiguration.cs"
  "src/Infrastructure/Repositories/ProductoRepository.cs"
  "src/Api/Controllers/ProductosController.cs"
  "tests/Tests/Productos/ProductoServiceTests.cs"
  "tests/Tests/Productos/ProductosApiTests.cs"
)

for origen in "${ORIGENES[@]}"; do
  [[ -f "$origen" ]] || { echo "Falta $origen. El script copia el patrón de Producto."; exit 1; }
  destino="$(echo "$origen" | convertir)"
  [[ ! -e "$destino" ]] || { echo "Ya existe $destino. No se cambió nada."; exit 1; }
done

# PASO 3: copiar y renombrar.
echo "Creando $NOMBRE ($PLURAL)..."
for origen in "${ORIGENES[@]}"; do
  destino="$(echo "$origen" | convertir)"
  mkdir -p "$(dirname "$destino")"
  convertir < "$origen" > "$destino"
  echo "  creado  $destino"
done

# PASO 4: DbSet en AppDbContext.cs y registros en Program.cs.
# VA CONECTADO CON: las líneas "// NUEVA-ENTIDAD: ..." de esos dos archivos.
insertar_antes "src/Infrastructure/Persistence/AppDbContext.cs" "// NUEVA-ENTIDAD: DbSet" \
  "    public DbSet<${NOMBRE}> ${PLURAL} => Set<${NOMBRE}>();"
echo "  editado src/Infrastructure/Persistence/AppDbContext.cs (DbSet<${NOMBRE}>)"

insertar_using "src/Api/Program.cs" "using Application.${PLURAL};"
insertar_antes "src/Api/Program.cs" "// NUEVA-ENTIDAD: servicios" \
  "builder.Services.AddScoped<I${NOMBRE}Repository, ${NOMBRE}Repository>();"
insertar_antes "src/Api/Program.cs" "// NUEVA-ENTIDAD: servicios" \
  "builder.Services.AddScoped<I${NOMBRE}Service, ${NOMBRE}Service>();"
echo "  editado src/Api/Program.cs (AddScoped de repositorio y servicio)"

# PASO 5: con Sqlite, EnsureCreated no agrega tablas a una base que ya existe: se borra app.db.
if [[ -f "src/Api/app.db" ]]; then
  rm -f src/Api/app.db src/Api/app.db-shm src/Api/app.db-wal
  echo "  borrado src/Api/app.db (se vuelve a crear con la tabla ${PLURAL} al arrancar)"
fi

echo ""
echo "Listo. Siguientes pasos:"
echo "  1. Ajusta los campos de ${NOMBRE} donde dice CAMBIA AQUÍ (entidad, DTOs, validador, configuración, servicio y tests)."
echo "  2. dotnet build && dotnet test"
echo "  3. Solo si usas SqlServer: dotnet ef migrations add Agrega${NOMBRE} -p src/Infrastructure -s src/Api -o Persistence/Migrations"
