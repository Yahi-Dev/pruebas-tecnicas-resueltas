// PARA USAR ESTE ARCHIVO
// Qué hace: ViewModel del formulario de Crear y Editar, con las validaciones de DataAnnotations (servidor y navegador)
//           y el mapeo manual con la entidad Cliente.
// Dónde va: Models/
// Depende de: Cliente, Validaciones/Cedulas.cs y Validaciones/MayorDeEdadAttribute.cs.
// OJO: el formulario recibe ESTE ViewModel y no la entidad: así nadie puede mandar campos que no están en el form
//      (overposting) y las reglas de pantalla no ensucian la entidad.

using System.ComponentModel.DataAnnotations;
using ClientesMvc.Validaciones;

namespace ClientesMvc.Models;

public class ClienteFormViewModel
{
    public int Id { get; set; }

    // CAMBIA AQUÍ: campos y reglas. [Display] es el texto del <label> y el nombre que sale en los mensajes.
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(60, ErrorMessage = "El nombre admite máximo {1} caracteres.")]
    public string Nombre { get; set; } = "";

    [Required(ErrorMessage = "El apellido es obligatorio.")]
    [StringLength(60, ErrorMessage = "El apellido admite máximo {1} caracteres.")]
    public string Apellido { get; set; } = "";

    [Required(ErrorMessage = "La cédula es obligatoria.")]
    [RegularExpression(Cedulas.Patron, ErrorMessage = "La cédula tiene 11 dígitos: 00112345678 o 001-1234567-8.")]
    [Display(Name = "Cédula")]
    public string Cedula { get; set; } = "";

    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress(ErrorMessage = "El correo no tiene un formato válido.")]
    [StringLength(100, ErrorMessage = "El correo admite máximo {1} caracteres.")]
    [Display(Name = "Correo")]
    public string Email { get; set; } = "";

    [RegularExpression(@"^[0-9()+\-\s]{7,20}$", ErrorMessage = "El teléfono solo admite números, espacios, guiones y paréntesis.")]
    [Display(Name = "Teléfono")]
    public string? Telefono { get; set; }

    // OJO: DateTime? (no DateTime) para que un campo vacío diga "es obligatoria" y no "The value '' is invalid".
    [Required(ErrorMessage = "La fecha de nacimiento es obligatoria.")]
    [DataType(DataType.Date)]
    [MayorDeEdad(18)]
    [Display(Name = "Fecha de nacimiento")]
    public DateTime? FechaNacimiento { get; set; }

    // OJO: un bool nunca es null, así que MVC le pone un [Required] implícito con el mensaje en inglés
    //      ("The Activo field is required."). Escribirlo deja el mensaje en español.
    [Required(ErrorMessage = "Indica si el cliente está activo.")]
    public bool Activo { get; set; } = true;

    // Mapeo manual entidad -> ViewModel (Editar).
    public static ClienteFormViewModel DesdeEntidad(Cliente cliente) => new()
    {
        Id = cliente.Id,
        Nombre = cliente.Nombre,
        Apellido = cliente.Apellido,
        Cedula = Cedulas.Formatear(cliente.Cedula),
        Email = cliente.Email,
        Telefono = cliente.Telefono,
        FechaNacimiento = cliente.FechaNacimiento,
        Activo = cliente.Activo
    };

    // Mapeo manual ViewModel -> entidad (Crear y Editar). La cédula se guarda sin guiones.
    public void CopiarA(Cliente cliente)
    {
        cliente.Nombre = Nombre.Trim();
        cliente.Apellido = Apellido.Trim();
        cliente.Cedula = Cedulas.Normalizar(Cedula);
        cliente.Email = Email.Trim().ToLowerInvariant();
        cliente.Telefono = string.IsNullOrWhiteSpace(Telefono) ? null : Telefono.Trim();
        cliente.FechaNacimiento = FechaNacimiento!.Value.Date;
        cliente.Activo = Activo;
    }
}
