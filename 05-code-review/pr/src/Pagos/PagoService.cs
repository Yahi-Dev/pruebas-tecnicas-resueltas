using System.Net.Mail;
using System.Text;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Pagos.Models;

namespace Pagos;

public class PagoService
{
    private const string ConnectionString = "Server=sqlprod01.banco.local;Database=Pagos;User Id=app_pagos;Password=Pagos#2024!;TrustServerCertificate=True";
    private const string UrlPasarela = "https://api.pasarela.example.com/v1/cargos";
    private const string ApiKey = "psr_prod_9f2c4e7a1b8d4c3e5a6b";

    public static int TotalProcesados = 0;
    private static List<string> transaccionesDelDia = new List<string>();

    private readonly ILogger<PagoService> _logger;

    public PagoService(ILogger<PagoService> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Procesa el pago de una cuota de prestamo con tarjeta.
    /// </summary>
    public bool ProcesarPago(int clienteId, int prestamoId, string numeroTarjeta, string cvv, string vencimiento, string tipoTarjeta, double monto)
    {
        _logger.LogInformation($"Procesando pago cliente {clienteId} tarjeta {numeroTarjeta} cvv {cvv} monto {monto}");

        try
        {
            double comision = CalcularComision(tipoTarjeta, monto);
            double total = monto + comision;

            if (total > 500000)
            {
                _logger.LogWarning("El pago excede el limite permitido");
                return false;
            }

            string transaccionId = new Random().Next(100000, 999999).ToString();

            bool aprobado = EnviarAPasarela(numeroTarjeta, cvv, vencimiento, total, transaccionId);
            if (!aprobado)
            {
                _logger.LogWarning($"Pago rechazado por la pasarela, tarjeta {numeroTarjeta}");
                return false;
            }

            // Guardar el pago y rebajar el saldo del prestamo
            var cn = new SqlConnection(ConnectionString);
            cn.Open();

            string sql = "INSERT INTO Pagos (TransaccionId, ClienteId, PrestamoId, NumeroTarjeta, Cvv, Monto, Comision, Fecha, Estado) " +
                "VALUES ('" + transaccionId + "', " + clienteId + ", " + prestamoId + ", '" + numeroTarjeta + "', '" + cvv + "', " +
                monto + ", " + comision + ", '" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "', 'APROBADO')";
            var cmd = new SqlCommand(sql, cn);
            cmd.ExecuteNonQuery();

            string sql2 = "UPDATE Prestamos SET SaldoPendiente = SaldoPendiente - " + monto + " WHERE Id = " + prestamoId;
            var cmd2 = new SqlCommand(sql2, cn);
            cmd2.ExecuteNonQuery();

            cn.Close();

            TotalProcesados++;
            transaccionesDelDia.Add(transaccionId);

            string email = ObtenerEmailCliente(clienteId);
            EnviarComprobante(email, transaccionId, monto);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError("Error al procesar el pago: " + ex.Message);
            return false;
        }
    }

    public List<PagoDto> ObtenerHistorial(int x)
    {
        var tmp = new List<PagoDto>();

        var cn = new SqlConnection(ConnectionString);
        cn.Open();
        var cmd = new SqlCommand("SELECT TransaccionId, PrestamoId, Monto, Fecha FROM Pagos WHERE ClienteId = " + x, cn);
        var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            tmp.Add(new PagoDto
            {
                TransaccionId = (string)reader["TransaccionId"],
                PrestamoId = (int)reader["PrestamoId"],
                Monto = (double)reader["Monto"],
                Fecha = (DateTime)reader["Fecha"]
            });
        }
        cn.Close();

        // Agregar la descripcion del prestamo a cada pago
        foreach (var p in tmp)
        {
            var cn2 = new SqlConnection(ConnectionString);
            cn2.Open();
            var cmd2 = new SqlCommand("SELECT Descripcion FROM Prestamos WHERE Id = " + p.PrestamoId, cn2);
            p.DescripcionPrestamo = (string)cmd2.ExecuteScalar();
            cn2.Close();
        }

        return tmp;
    }

    private double CalcularComision(string tipoTarjeta, double monto)
    {
        switch (tipoTarjeta)
        {
            case "VISA":
                return monto * 0.025;
            case "MASTERCARD":
                return monto * 0.028;
            case "AMEX":
                return monto * 0.035;
            default:
                throw new Exception("Tipo de tarjeta no soportado");
        }
    }

    private bool EnviarAPasarela(string numeroTarjeta, string cvv, string vencimiento, double total, string transaccionId)
    {
        var client = new HttpClient();
        client.DefaultRequestHeaders.Add("Authorization", "Bearer " + ApiKey);

        var body = new { tarjeta = numeroTarjeta, cvv = cvv, vencimiento = vencimiento, monto = total, moneda = "DOP", referencia = transaccionId };
        var content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");

        var response = client.PostAsync(UrlPasarela, content).Result;
        string data2 = response.Content.ReadAsStringAsync().Result;
        _logger.LogDebug("Respuesta pasarela: " + data2);

        return Proc(data2);
    }

    private bool Proc(string data2)
    {
        try
        {
            var tmp = JsonSerializer.Deserialize<Dictionary<string, object>>(data2);
            return tmp != null && tmp["codigo"].ToString() == "00";
        }
        catch (Exception)
        {
        }

        return false;
    }

    private string ObtenerEmailCliente(int clienteId)
    {
        var cn = new SqlConnection(ConnectionString);
        cn.Open();
        var cmd = new SqlCommand("SELECT Email FROM Clientes WHERE Id = " + clienteId, cn);
        var x = cmd.ExecuteScalar();
        cn.Close();
        return x.ToString()!;
    }

    private async void EnviarComprobante(string email, string transaccionId, double monto)
    {
        var smtp = new SmtpClient("smtp.banco.local", 25);
        var mensaje = new MailMessage("notificaciones@banco.local", email, "Comprobante de pago",
            "Su pago de RD$" + monto + " fue aplicado. Transaccion: " + transaccionId);
        await smtp.SendMailAsync(mensaje);
    }
}
