namespace ClientesMvc.Models;

// Entidad (tabla Clientes). Las vistas de formulario NO la usan directo: usan ClienteFormViewModel (evita overposting).
public class Cliente
{
    public int Id { get; set; }

    public string Nombre { get; set; } = "";

    public string Apellido { get; set; } = "";

    // Se guarda SIN guiones (11 dígitos) para que "001-1234567-8" y "00112345678" sean la misma cédula.
    public string Cedula { get; set; } = "";

    public string Email { get; set; } = "";

    public string? Telefono { get; set; }

    // Fecha sin hora (no es un instante): no aplica UTC.
    public DateTime FechaNacimiento { get; set; }

    public bool Activo { get; set; } = true;
}
