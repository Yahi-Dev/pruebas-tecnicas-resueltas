using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Patrones.Datos;
using Patrones.Singleton;

namespace Patrones.Tests;

public class SingletonTests : BaseDePrueba
{
    [Fact]
    public void TasaDeCambio_PedidaEnDosScopes_EsLaMismaInstancia()
    {
        // Arrange
        using var peticionA = NuevoScope();
        using var peticionB = NuevoScope();

        // Act
        var tasaA = peticionA.ServiceProvider.GetRequiredService<TasaDeCambio>();
        var tasaB = peticionB.ServiceProvider.GetRequiredService<TasaDeCambio>();

        // Assert
        tasaA.Should().BeSameAs(tasaB);
    }

    [Fact]
    public void Actualizar_DesdeUnScope_LaVenTodosLosDemas()
    {
        // Arrange: el proceso que carga la tasa corre en su propio scope.
        using (var proceso = NuevoScope())
            proceso.ServiceProvider.GetRequiredService<TasaDeCambio>().Actualizar(61.25m, new DateOnly(2026, 12, 4));

        // Act
        using var peticion = NuevoScope();
        var actual = peticion.ServiceProvider.GetRequiredService<TasaDeCambio>().Actual;

        // Assert
        actual.Should().Be(new Cotizacion(61.25m, new DateOnly(2026, 12, 4)));
    }

    [Fact]
    public void TasaDeCambio_RegistradaComoScoped_CadaPeticionTieneSuCopiaVacia()
    {
        // Arrange: el error típico: AddScoped donde iba AddSingleton.
        var services = new ServiceCollection();
        services.AddScoped<TasaDeCambio>();
        using var proveedor = services.BuildServiceProvider();
        using (var proceso = proveedor.CreateScope())
            proceso.ServiceProvider.GetRequiredService<TasaDeCambio>().Actualizar(61.25m, new DateOnly(2026, 12, 4));

        // Act
        using var peticion = proveedor.CreateScope();
        var leer = () => peticion.ServiceProvider.GetRequiredService<TasaDeCambio>().Actual;

        // Assert
        leer.Should().Throw<InvalidOperationException>().WithMessage("La tasa de cambio no se ha cargado todavía.*");
    }

    [Fact]
    public void Singleton_QueRecibeElDbContext_FallaAlArrancar()
    {
        // Arrange: el otro error típico: un Singleton que se queda con algo Scoped (dependencia cautiva).
        var services = new ServiceCollection();
        services.AddDbContext<AppDbContext>(opciones => opciones.UseSqlite("DataSource=:memory:"));
        services.AddSingleton<CacheDeCuentasMalHecha>();

        // Act
        var construir = () => services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });

        // Assert
        construir.Should().Throw<AggregateException>()
            .WithMessage("*Cannot consume scoped service 'Patrones.Datos.AppDbContext' from singleton*");
    }

    [Fact]
    public void ADolares_ConLaTasaCargada_ConvierteYRedondeaADosDecimales()
    {
        // Arrange
        var tasa = Proveedor.GetRequiredService<TasaDeCambio>();

        // Act
        var dolares = tasa.ADolares(650_000m);

        // Assert
        dolares.Should().Be(10_833.33m);
    }

    [Fact]
    public void Actualizar_TasaEnCero_LanzaArgumentOutOfRange()
    {
        // Arrange
        var tasa = new TasaDeCambio();

        // Act
        var actualizar = () => tasa.Actualizar(0m, new DateOnly(2026, 12, 3));

        // Assert
        actualizar.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("pesosPorDolar");
    }

    private sealed class CacheDeCuentasMalHecha(AppDbContext db)
    {
        public AppDbContext Db { get; } = db;
    }
}
