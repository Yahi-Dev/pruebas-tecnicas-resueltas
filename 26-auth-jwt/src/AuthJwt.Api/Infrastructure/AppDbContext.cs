// PARA USAR ESTE ARCHIVO
// Qué hace: contexto de EF Core con la tabla Usuarios (email único, largos y fechas en UTC).
// Dónde va: Infrastructure/
// Depende de: Domain/Usuario.cs.
// Registrar: builder.Services.AddBaseDeDatos(builder.Configuration); (Infrastructure/BaseDeDatosExtensions.cs)

using AuthJwt.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace AuthJwt.Api.Infrastructure;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    // CAMBIA AQUÍ: si tu API ya tiene un AppDbContext, agrega solo este DbSet y el bloque de Usuario.
    public DbSet<Usuario> Usuarios => Set<Usuario>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Usuario>(entidad =>
        {
            entidad.ToTable("Usuarios");
            entidad.HasKey(u => u.Id);

            // OJO: el índice único es la última defensa contra dos registros simultáneos con el mismo email.
            entidad.HasIndex(u => u.Email).IsUnique();
            entidad.Property(u => u.Email).HasMaxLength(150).IsRequired();
            entidad.Property(u => u.NombreCompleto).HasMaxLength(100).IsRequired();

            // El hash de PasswordHasher (PBKDF2) ocupa 84 caracteres; 200 deja margen si cambias de algoritmo.
            entidad.Property(u => u.PasswordHash).HasMaxLength(200).IsRequired();
            entidad.Property(u => u.Rol).HasMaxLength(20).IsRequired();

            // La BD devuelve el DateTime sin Kind; así sale en el JSON con "Z" (UTC).
            entidad.Property(u => u.FechaCreacion)
                .HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
        });
    }
}
