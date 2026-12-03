// PARA USAR ESTE ARCHIVO
// Qué hace: tests unitarios de TransferenciaService: Moq para lo externo (lista de sanciones, correo),
//           RelojFalso para la hora y SQLite en memoria para la BD (el DbContext no se mockea).
// Dónde va: proyecto de tests, Unitarios/
// Depende de: Ayudas/ (BaseDeDatosEnMemoria, CuentaBuilder, DatosDePrueba, RelojFalso).
// OJO: xUnit crea una instancia NUEVA de esta clase por cada test: el constructor (y los inicializadores de campos)
//      es la preparación de cada test y Dispose() la limpieza. Mocks y base nunca se comparten entre tests.
// OJO: los métodos de las interfaces tienen "CancellationToken ct = default". En Setup/Verify hay que pasarlo
//      siempre (It.IsAny<CancellationToken>()): si se omite no compila (CS0854, árbol de expresión con
//      argumentos opcionales).

using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Transferencias.Api.Application;
using Transferencias.Api.Domain;
using Transferencias.Tests.Ayudas;

namespace Transferencias.Tests.Unitarios;

public class TransferenciaServiceTests : IDisposable
{
    private static readonly DateTimeOffset Ahora = new(2026, 3, 16, 14, 30, 0, TimeSpan.Zero);

    private readonly BaseDeDatosEnMemoria _bd = new();
    private readonly RelojFalso _reloj = new(Ahora);
    private readonly Mock<IListaSancionesClient> _listaSanciones = new();   // Loose: lo que no tiene Setup devuelve false
    private readonly Mock<INotificador> _notificador = new();
    private readonly ReglasTransferencia _reglas = new() { LimiteDiario = 50_000m, MontoConsultaSanciones = 10_000m };

    public void Dispose() => _bd.Dispose();

    // CAMBIA AQUÍ: si el servicio recibe otra dependencia, se agrega solo en este método.
    // OJO: el ILogger tampoco se mockea: NullLogger no hace nada y no falla.
    private TransferenciaService CrearServicio(IListaSancionesClient? listaSanciones = null) =>
        new(_bd.Contexto, _reloj, listaSanciones ?? _listaSanciones.Object, _notificador.Object,
            Options.Create(_reglas), NullLogger<TransferenciaService>.Instance);

    private async Task<(Cuenta Origen, Cuenta Destino)> CrearCuentasAsync(decimal saldoOrigen = 1_000m, decimal saldoDestino = 0m)
    {
        var origen = new CuentaBuilder().ConTitular("Ana Perez").ConEmail("ana.perez@correo.com").ConSaldo(saldoOrigen).Construir();
        var destino = new CuentaBuilder().ConTitular("Maria Gomez").ConEmail("maria.gomez@correo.com").ConSaldo(saldoDestino).Construir();
        await _bd.GuardarAsync(origen, destino);
        return (origen, destino);
    }

    private void ListaSancionesResponde(bool enLista) =>
        _listaSanciones
            .Setup(l => l.EstaEnListaAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(enLista);

    // ---------------------------------------------------------------- caso feliz y datos de entrada

    [Fact]
    public async Task TransferirAsync_DatosValidos_MueveElDineroYDevuelveLaTransferencia()
    {
        // Arrange
        var (origen, destino) = await CrearCuentasAsync(saldoOrigen: 1_000m, saldoDestino: 200m);
        var servicio = CrearServicio();

        // Act
        var resultado = await servicio.TransferirAsync(DatosDePrueba.Transferencia(origen.Id, destino.Id, 300m, "Pago de alquiler"));

        // Assert
        // BeEquivalentTo con un objeto anónimo compara solo las propiedades que pones (el Id lo pone la base).
        resultado.Should().BeEquivalentTo(new
        {
            CuentaOrigenId = origen.Id,
            CuentaDestinoId = destino.Id,
            Monto = 300m,
            Concepto = "Pago de alquiler",
            FechaUtc = Ahora.UtcDateTime
        });
        resultado.Id.Should().BePositive();
        (await _bd.SaldoDeAsync(origen.Id)).Should().Be(700m);
        (await _bd.SaldoDeAsync(destino.Id)).Should().Be(500m);
    }

    // OJO: un decimal NO puede ir en [InlineData]. Los argumentos de un atributo tienen que ser constantes de tipos
    //      que el CLR conoce (int, double, string, bool, enum, Type...) y decimal no es uno de ellos:
    //      [InlineData(10.5m)] no compila (CS0182) y [InlineData(10.5)] compila, pero el valor viaja como double.
    //      Para dinero: TheoryData<decimal, ...> + [MemberData]. Bonus: TheoryData revisa los tipos al compilar.
    public static TheoryData<decimal, decimal, decimal> SaldosDespuesDeTransferir => new()
    {
        // saldo inicial, monto, saldo que queda
        { 1_000m, 1_000m, 0m },                   // deja la cuenta exactamente en cero
        { 1_000m, 0.01m, 999.99m },               // el monto mínimo
        { 25_000.50m, 9_999.99m, 15_000.51m }     // justo debajo del monto que consulta la lista de sanciones
    };

    [Theory]
    [MemberData(nameof(SaldosDespuesDeTransferir))]
    public async Task TransferirAsync_VariosMontos_DejaElSaldoCorrecto(decimal saldoInicial, decimal monto, decimal saldoEsperado)
    {
        // Arrange
        var (origen, destino) = await CrearCuentasAsync(saldoOrigen: saldoInicial);
        var servicio = CrearServicio();

        // Act
        await servicio.TransferirAsync(DatosDePrueba.Transferencia(origen.Id, destino.Id, monto));

        // Assert
        (await _bd.SaldoDeAsync(origen.Id)).Should().Be(saldoEsperado);
        (await _bd.SaldoDeAsync(destino.Id)).Should().Be(monto);
    }

    public static TheoryData<decimal> MontosInvalidos => new() { 0m, -0.01m, -500m, 10.001m };

    [Theory]
    [MemberData(nameof(MontosInvalidos))]
    public async Task TransferirAsync_MontoInvalido_LanzaErrorDeValidacion(decimal monto)
    {
        // Arrange
        var (origen, destino) = await CrearCuentasAsync();
        var servicio = CrearServicio();

        // Act
        var accion = () => servicio.TransferirAsync(DatosDePrueba.Transferencia(origen.Id, destino.Id, monto));

        // Assert
        await accion.Should().ThrowAsync<ErrorNegocioException>()
            .Where(e => e.Tipo == TipoError.Validacion && e.Codigo == "MONTO_INVALIDO");
        (await _bd.SaldoDeAsync(origen.Id)).Should().Be(1_000m);
    }

    // Con enteros y textos [InlineData] sirve sin problema.
    [Theory]
    [InlineData(99, 2, "No existe la cuenta de origen 99.")]
    [InlineData(1, 99, "No existe la cuenta de destino 99.")]
    public async Task TransferirAsync_CuentaQueNoExiste_LanzaNoEncontrado(int origenId, int destinoId, string mensajeEsperado)
    {
        // Arrange
        await _bd.GuardarAsync(new CuentaBuilder().ConId(1).Construir(), new CuentaBuilder().ConId(2).Construir());
        var servicio = CrearServicio();

        // Act
        var accion = () => servicio.TransferirAsync(DatosDePrueba.Transferencia(origenId, destinoId, 100m));

        // Assert
        await accion.Should().ThrowAsync<ErrorNegocioException>()
            .WithMessage(mensajeEsperado)
            .Where(e => e.Tipo == TipoError.NoEncontrado);
    }

    [Fact]
    public async Task TransferirAsync_MismaCuenta_LanzaErrorDeValidacion()
    {
        // Arrange
        var (origen, _) = await CrearCuentasAsync();
        var servicio = CrearServicio();

        // Act
        var accion = () => servicio.TransferirAsync(DatosDePrueba.Transferencia(origen.Id, origen.Id, 100m));

        // Assert
        await accion.Should().ThrowAsync<ErrorNegocioException>()
            .WithMessage("*deben ser distintas*");   // WithMessage acepta comodines: * = cualquier texto
    }

    [Fact]
    public async Task TransferirAsync_SaldoInsuficiente_LanzaErrorYNoMueveDineroNiNotifica()
    {
        // Arrange
        var (origen, destino) = await CrearCuentasAsync(saldoOrigen: 100m);
        var servicio = CrearServicio();

        // Act
        var accion = () => servicio.TransferirAsync(DatosDePrueba.Transferencia(origen.Id, destino.Id, 150m));

        // Assert
        await accion.Should().ThrowAsync<ErrorNegocioException>()
            .WithMessage("Saldo insuficiente: disponible 100.00, solicitado 150.00.");
        (await _bd.SaldoDeAsync(origen.Id)).Should().Be(100m);
        (await _bd.TransferenciasAsync()).Should().BeEmpty();
        _notificador.Verify(n => n.EnviarAsync(It.IsAny<Notificacion>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ---------------------------------------------------------------- límite diario (aquí entra el reloj falso)

    public static TheoryData<decimal, decimal> TransferenciasDentroDelLimite => new()
    {
        // ya transferido hoy, monto nuevo
        { 10_000m, 0.01m },
        { 40_000m, 10_000m },       // llega justo al límite de 50,000
        { 49_999.99m, 0.01m }       // el último centavo
    };

    [Theory]
    [MemberData(nameof(TransferenciasDentroDelLimite))]
    public async Task TransferirAsync_SumaDelDiaHastaElLimite_Transfiere(decimal yaTransferidoHoy, decimal monto)
    {
        // Arrange
        var (origen, destino) = await CrearCuentasAsync(saldoOrigen: 100_000m);
        await _bd.GuardarAsync(DatosDePrueba.TransferenciaHecha(origen.Id, destino.Id, yaTransferidoHoy, Ahora.UtcDateTime.AddHours(-2)));
        ListaSancionesResponde(enLista: false);
        var servicio = CrearServicio();

        // Act
        var resultado = await servicio.TransferirAsync(DatosDePrueba.Transferencia(origen.Id, destino.Id, monto));

        // Assert
        resultado.Monto.Should().Be(monto);
        (await _bd.SaldoDeAsync(origen.Id)).Should().Be(100_000m - monto);
    }

    [Fact]
    public async Task TransferirAsync_SuperaElLimiteDiario_LanzaErrorDeLimite()
    {
        // Arrange
        var (origen, destino) = await CrearCuentasAsync(saldoOrigen: 100_000m);
        await _bd.GuardarAsync(DatosDePrueba.TransferenciaHecha(origen.Id, destino.Id, 45_000m, Ahora.UtcDateTime.AddHours(-1)));
        var servicio = CrearServicio();

        // Act
        var accion = () => servicio.TransferirAsync(DatosDePrueba.Transferencia(origen.Id, destino.Id, 5_000.01m));

        // Assert
        await accion.Should().ThrowAsync<ErrorNegocioException>()
            .WithMessage("Se supera el límite diario de 50,000.00: hoy ya se transfirió 45,000.00.")
            .Where(e => e.Tipo == TipoError.ReglaDeNegocio && e.Codigo == "LIMITE_DIARIO");
    }

    [Fact]
    public async Task TransferirAsync_LimiteUsadoAntesDeMedianoche_PermiteTransferirDespuesDeMedianoche()
    {
        // Arrange: a las 23:55 UTC la cuenta usa todo su límite del día.
        _reloj.Fijar(new DateTimeOffset(2026, 3, 16, 23, 55, 0, TimeSpan.Zero));
        var (origen, destino) = await CrearCuentasAsync(saldoOrigen: 100_000m);
        ListaSancionesResponde(enLista: false);
        var servicio = CrearServicio();
        await servicio.TransferirAsync(DatosDePrueba.Transferencia(origen.Id, destino.Id, 50_000m));

        // Act: el reloj falso avanza 10 minutos (00:05 del día siguiente) sin esperar de verdad.
        _reloj.Avanzar(TimeSpan.FromMinutes(10));
        var resultado = await servicio.TransferirAsync(DatosDePrueba.Transferencia(origen.Id, destino.Id, 100m));

        // Assert
        resultado.FechaUtc.Should().Be(new DateTime(2026, 3, 17, 0, 5, 0, DateTimeKind.Utc));
        (await _bd.SaldoDeAsync(origen.Id)).Should().Be(49_900m);
    }

    // ---------------------------------------------------------------- lista de sanciones (servicio HTTP externo)

    public static TheoryData<decimal, int> ConsultasSegunMonto => new()
    {
        // monto, veces que se consulta la lista
        { 9_999.99m, 0 },
        { 10_000m, 1 },     // el umbral se incluye
        { 25_000m, 1 }
    };

    [Theory]
    [MemberData(nameof(ConsultasSegunMonto))]
    public async Task TransferirAsync_SegunElMonto_ConsultaLaListaSoloSiEsAlto(decimal monto, int vecesEsperadas)
    {
        // Arrange
        var (origen, destino) = await CrearCuentasAsync(saldoOrigen: 30_000m);
        ListaSancionesResponde(enLista: false);
        var servicio = CrearServicio();

        // Act
        await servicio.TransferirAsync(DatosDePrueba.Transferencia(origen.Id, destino.Id, monto));

        // Assert: se consulta por el titular de la cuenta DESTINO (un valor fijo se compara con Equals).
        _listaSanciones.Verify(l => l.EstaEnListaAsync("Maria Gomez", It.IsAny<CancellationToken>()), Times.Exactly(vecesEsperadas));
    }

    [Fact]
    public async Task TransferirAsync_DestinoEnListaDeSanciones_LanzaErrorYNoMueveDinero()
    {
        // Arrange
        var (origen, destino) = await CrearCuentasAsync(saldoOrigen: 20_000m);
        _listaSanciones
            .Setup(l => l.EstaEnListaAsync("Maria Gomez", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var servicio = CrearServicio();

        // Act
        var accion = () => servicio.TransferirAsync(DatosDePrueba.Transferencia(origen.Id, destino.Id, 12_000m));

        // Assert
        await accion.Should().ThrowAsync<ErrorNegocioException>()
            .Where(e => e.Tipo == TipoError.ReglaDeNegocio && e.Codigo == "DESTINO_EN_REVISION");
        (await _bd.SaldoDeAsync(origen.Id)).Should().Be(20_000m);
        (await _bd.SaldoDeAsync(destino.Id)).Should().Be(0m);
    }

    [Fact]
    public async Task TransferirAsync_ListaDeSancionesNoResponde_LanzaServicioNoDisponible()
    {
        // Arrange: ThrowsAsync simula que el servicio externo está caído.
        var (origen, destino) = await CrearCuentasAsync(saldoOrigen: 20_000m);
        _listaSanciones
            .Setup(l => l.EstaEnListaAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Connection refused (localhost:5251)"));
        var servicio = CrearServicio();

        // Act
        var accion = () => servicio.TransferirAsync(DatosDePrueba.Transferencia(origen.Id, destino.Id, 12_000m));

        // Assert
        var error = await accion.Should().ThrowAsync<ErrorNegocioException>();
        error.Which.Tipo.Should().Be(TipoError.ServicioNoDisponible);
        error.WithInnerException<HttpRequestException>();
        (await _bd.TransferenciasAsync()).Should().BeEmpty();
    }

    // ---------------------------------------------------------------- MockBehavior: Loose (por defecto) contra Strict

    [Fact]
    public async Task TransferirAsync_MontoBajoConMockStrict_NoLlamaALaListaDeSanciones()
    {
        // Arrange: Strict sin ningún Setup = "este servicio no se debe llamar". Si el código lo llamara,
        //          Moq lanzaría MockException y el test fallaría. (Con Loose sería Verify(..., Times.Never)).
        var listaEstricta = new Mock<IListaSancionesClient>(MockBehavior.Strict);
        var (origen, destino) = await CrearCuentasAsync(saldoOrigen: 5_000m);
        var servicio = CrearServicio(listaEstricta.Object);

        // Act
        var accion = () => servicio.TransferirAsync(DatosDePrueba.Transferencia(origen.Id, destino.Id, 500m));

        // Assert
        await accion.Should().NotThrowAsync();
    }

    [Fact]
    public async Task TransferirAsync_MockLooseSinSetup_DevuelveFalseYTransfiere()
    {
        // Arrange: Loose responde valores vacíos a lo que no tiene Setup (false, 0, null, Task completada).
        //          Es cómodo, pero un Setup olvidado pasa desapercibido: aquí la lista "dice" false sin que nadie lo pidiera.
        var (origen, destino) = await CrearCuentasAsync(saldoOrigen: 20_000m);
        var servicio = CrearServicio();

        // Act
        var resultado = await servicio.TransferirAsync(DatosDePrueba.Transferencia(origen.Id, destino.Id, 15_000m));

        // Assert
        resultado.Monto.Should().Be(15_000m);
        _listaSanciones.Verify(l => l.EstaEnListaAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task TransferirAsync_MockStrictSinSetup_LanzaMockException()
    {
        // Arrange: el mismo caso que el anterior, pero Strict: toda llamada sin Setup lanza MockException.
        var listaEstricta = new Mock<IListaSancionesClient>(MockBehavior.Strict);
        var (origen, destino) = await CrearCuentasAsync(saldoOrigen: 20_000m);
        var servicio = CrearServicio(listaEstricta.Object);

        // Act
        var accion = () => servicio.TransferirAsync(DatosDePrueba.Transferencia(origen.Id, destino.Id, 15_000m));

        // Assert
        await accion.Should().ThrowAsync<MockException>()
            .WithMessage("*invocation failed with mock behavior Strict*");
        (await _bd.TransferenciasAsync()).Should().BeEmpty();
    }

    // ---------------------------------------------------------------- notificación (correo)

    [Fact]
    public async Task TransferirAsync_TransferenciaHecha_NotificaUnaVezAlTitularDeOrigen()
    {
        // Arrange
        var (origen, destino) = await CrearCuentasAsync();
        var servicio = CrearServicio();

        // Act
        await servicio.TransferirAsync(DatosDePrueba.Transferencia(origen.Id, destino.Id, 300m));

        // Assert: It.Is revisa el argumento con una condición.
        _notificador.Verify(n => n.EnviarAsync(
                It.Is<Notificacion>(x => x.Para == "ana.perez@correo.com" && x.Asunto == "Transferencia realizada"),
                It.IsAny<CancellationToken>()),
            Times.Once);
        _notificador.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task TransferirAsync_TransferenciaHecha_ElMensajeLlevaMontoCuentaYSaldo()
    {
        // Arrange: Callback guarda el argumento que recibió el mock para revisarlo completo en el Assert.
        Notificacion? enviada = null;
        _notificador
            .Setup(n => n.EnviarAsync(It.IsAny<Notificacion>(), It.IsAny<CancellationToken>()))
            .Callback<Notificacion, CancellationToken>((notificacion, _) => enviada = notificacion)
            .Returns(Task.CompletedTask);
        var (origen, destino) = await CrearCuentasAsync(saldoOrigen: 10_000m);
        var servicio = CrearServicio();

        // Act
        await servicio.TransferirAsync(DatosDePrueba.Transferencia(origen.Id, destino.Id, 1_500m));

        // Assert
        enviada.Should().NotBeNull();
        enviada!.Mensaje.Should().Be($"Transferiste 1,500.00 a la cuenta {destino.NumeroCuenta}. Saldo disponible: 8,500.00.");
    }

    [Fact]
    public async Task TransferirAsync_NotificadorFalla_LaTransferenciaQuedaHecha()
    {
        // Arrange
        _notificador
            .Setup(n => n.EnviarAsync(It.IsAny<Notificacion>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Servidor de correo no disponible"));
        var (origen, destino) = await CrearCuentasAsync();
        var servicio = CrearServicio();

        // Act
        var accion = () => servicio.TransferirAsync(DatosDePrueba.Transferencia(origen.Id, destino.Id, 300m));

        // Assert
        await accion.Should().NotThrowAsync();
        (await _bd.SaldoDeAsync(origen.Id)).Should().Be(700m);
        (await _bd.TransferenciasAsync()).Should().ContainSingle();
    }

    // ---------------------------------------------------------------- colecciones y consulta

    [Fact]
    public async Task TransferirAsync_DosTransferencias_GuardaAmbasConLaHoraDelReloj()
    {
        // Arrange
        var (origen, destino) = await CrearCuentasAsync(saldoOrigen: 1_000m);
        var servicio = CrearServicio();

        // Act
        await servicio.TransferirAsync(DatosDePrueba.Transferencia(origen.Id, destino.Id, 100m, "Primera"));
        _reloj.Avanzar(TimeSpan.FromMinutes(30));
        await servicio.TransferirAsync(DatosDePrueba.Transferencia(origen.Id, destino.Id, 200m, "Segunda"));

        // Assert: aserciones de colecciones.
        var guardadas = await _bd.TransferenciasAsync();
        guardadas.Should().HaveCount(2)
            .And.OnlyContain(t => t.CuentaOrigenId == origen.Id)
            .And.BeInAscendingOrder(t => t.FechaUtc);
        guardadas.Select(t => t.Concepto).Should().Equal("Primera", "Segunda");           // mismo orden
        guardadas.Select(t => t.Monto).Should().BeEquivalentTo(new[] { 200m, 100m });   // sin importar el orden
        guardadas.Select(t => t.FechaUtc).Should().Contain(Ahora.UtcDateTime.AddMinutes(30));
    }

    [Fact]
    public async Task ObtenerAsync_IdQueNoExiste_DevuelveNull()
    {
        // Arrange
        var servicio = CrearServicio();

        // Act
        var resultado = await servicio.ObtenerAsync(12345);

        // Assert
        resultado.Should().BeNull();
    }
}
