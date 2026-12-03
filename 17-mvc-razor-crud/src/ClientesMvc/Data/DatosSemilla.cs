using ClientesMvc.Models;

namespace ClientesMvc.Data;

// Clientes de ejemplo (datos inventados) para que el listado y la paginación tengan algo que mostrar.
public static class DatosSemilla
{
    public static void Cargar(AppDbContext db)
    {
        if (db.Clientes.Any())
            return;

        // CAMBIA AQUÍ: datos de ejemplo. Cédulas sin guiones, como se guardan.
        db.Clientes.AddRange(
            Nuevo("Ana", "Pérez", "00100000017", "ana.perez@example.com", "809-555-0101", 1985, 3, 14),
            Nuevo("Luis", "Gómez", "00100000025", "luis.gomez@example.com", "829-555-0102", 1990, 7, 2),
            Nuevo("Carmen", "Díaz", "00100000033", "carmen.diaz@example.com", "849-555-0103", 1978, 11, 25),
            Nuevo("José", "Martínez", "00100000041", "jose.martinez@example.com", null, 2000, 1, 9),
            Nuevo("María", "Rodríguez", "00100000058", "maria.rodriguez@example.com", "809-555-0105", 1995, 5, 30),
            Nuevo("Pedro", "Santana", "00100000066", "pedro.santana@example.com", "829-555-0106", 1969, 9, 18),
            Nuevo("Laura", "Reyes", "00100000074", "laura.reyes@example.com", "809-555-0107", 1988, 12, 1),
            Nuevo("Miguel", "Fernández", "00100000082", "miguel.fernandez@example.com", null, 1992, 4, 21, activo: false),
            Nuevo("Rosa", "Castillo", "00100000090", "rosa.castillo@example.com", "849-555-0109", 1983, 8, 8),
            Nuevo("Carlos", "Núñez", "00100000108", "carlos.nunez@example.com", "809-555-0110", 1975, 6, 12),
            Nuevo("Elena", "Vargas", "00100000116", "elena.vargas@example.com", "829-555-0111", 2001, 10, 3),
            Nuevo("Jorge", "Mejía", "00100000124", "jorge.mejia@example.com", "809-555-0112", 1998, 2, 27));

        db.SaveChanges();
    }

    private static Cliente Nuevo(string nombre, string apellido, string cedula, string email, string? telefono,
        int anio, int mes, int dia, bool activo = true) => new()
    {
        Nombre = nombre,
        Apellido = apellido,
        Cedula = cedula,
        Email = email,
        Telefono = telefono,
        FechaNacimiento = new DateTime(anio, mes, dia),
        Activo = activo
    };
}
