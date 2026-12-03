// PARA USAR ESTE ARCHIVO
// Qué hace: carga datos de ejemplo la primera vez que arranca la API (si la tabla está vacía).
// Dónde va: src/Infrastructure/Persistence/
// Depende de: AppDbContext.
// Registrar: se llama desde Program.cs (PASO 5), después de crear la base.

using Domain.Entities;

namespace Infrastructure.Persistence;

public static class DatosSemilla
{
    public static void Cargar(AppDbContext db)
    {
        if (db.Productos.Any())
            return;

        // CAMBIA AQUÍ: datos de ejemplo para que Swagger no salga vacío.
        db.Productos.AddRange(
            new Producto { Nombre = "Talonario de cheques", Descripcion = "50 cheques personalizados", Precio = 350m, Stock = 120 },
            new Producto { Nombre = "Tarjeta de débito", Descripcion = "Reposición de plástico", Precio = 150m, Stock = 500 },
            new Producto { Nombre = "Token de seguridad", Descripcion = "Token físico para banca en línea", Precio = 900m, Stock = 80 });

        db.SaveChanges();
    }
}
