# 16 - Servicio SOAP con CoreWCF y cliente .NET

Servicio SOAP de cuentas hospedado en ASP.NET Core con CoreWCF 1.9.2 (BasicHttpBinding, WSDL en `?wsdl`, faults tipados), una librería de contratos compartida y un cliente de consola con `ChannelFactory`. Incluye cómo generar el cliente desde un WSDL con `dotnet-svcutil` y cómo llamarlo con un sobre SOAP crudo.

## Enunciado

> Muchas instituciones todavía integran sus sistemas por SOAP. Expón un servicio SOAP sencillo de cuentas y consúmelo desde .NET:
> - Servicio `IServicioCuentas` con BasicHttpBinding en el puerto 5160 y el WSDL publicado en `?wsdl`.
> - `ConsultarSaldo(numeroCuenta)` devuelve un `SaldoRespuesta`; `RegistrarDeposito(DepositoSolicitud)` devuelve un comprobante.
> - Los errores de negocio (cuenta inexistente, monto inválido) viajan como `FaultException<ErrorServicio>`.
> - Un cliente de consola consume el servicio con `ChannelFactory`, con la URL en configuración, timeouts y cierre correcto del canal.
> - Explica cómo agregar una referencia de servicio a partir de un WSDL y cómo probarlo con un sobre SOAP crudo.
> - Pruebas unitarias del servicio y una prueba de punta a punta.

## Copiar y pegar en 7 pasos

1. Contratos: copia `src/Contratos` (contrato + DataContracts). Cambia `Soap.Namespace`, las operaciones y los mensajes donde dice `CAMBIA AQUÍ`. Paquete: `System.ServiceModel.Primitives` 8.1.2.
2. Servidor: `dotnet new web -n ServidorSoap -f net8.0`, `dotnet add package CoreWCF.Http --version 1.9.2`, `dotnet add package CoreWCF.Primitives --version 1.9.2` y la referencia a Contratos.
3. Copia `Program.cs`, `ServicioCuentas.cs`, `RepositorioCuentas.cs` y `LogErroresBehavior.cs` de `src/ServidorSoap`. Ajusta `RutaServicio` y las reglas de negocio.
4. `dotnet run --project src/ServidorSoap` y abre `http://localhost:5160/ServicioCuentas.svc?wsdl`.
5. Cliente que comparte la librería de contratos: copia `src/ClienteSoap` (paquetes `System.ServiceModel.Http` y `System.ServiceModel.Primitives` 8.1.2 y `Microsoft.Extensions.Hosting` 8.0.1) y pon la URL en su `appsettings.json`.
6. Cliente que solo tiene el WSDL (otra empresa u otro sistema): genera el proxy con `dotnet-svcutil` (sección "Agregar la referencia desde un WSDL").
7. Tests: copia `tests/ServidorSoap.Tests` y corre `dotnet test`.

## Archivos clave

| Archivo | Para qué sirve | Qué tocar si lo reutilizo |
|---|---|---|
| [src/Contratos/IServicioCuentas.cs](src/Contratos/IServicioCuentas.cs) | Contrato compartido: `[ServiceContract]`, `[OperationContract]`, `[FaultContract]` | Operaciones y namespace |
| [src/Contratos/Mensajes.cs](src/Contratos/Mensajes.cs) | DataContracts (`SaldoRespuesta`, `DepositoSolicitud`, `ComprobanteDeposito`, `ErrorServicio`) y códigos de error | Campos y `Order` |
| [src/ServidorSoap/Program.cs](src/ServidorSoap/Program.cs) | Hospeda CoreWCF: servicios, endpoint BasicHttpBinding, WSDL; `CrearApp` lo usan los tests | `RutaServicio`, seguridad del binding |
| [src/ServidorSoap/ServicioCuentas.cs](src/ServidorSoap/ServicioCuentas.cs) | Implementación: valida, consulta, deposita y lanza `FaultException<ErrorServicio>` | Reglas de negocio |
| [src/ServidorSoap/RepositorioCuentas.cs](src/ServidorSoap/RepositorioCuentas.cs) | Cuentas en memoria con lock | Cambiar por EF Core o Dapper |
| [src/ServidorSoap/LogErroresBehavior.cs](src/ServidorSoap/LogErroresBehavior.cs) | `IErrorHandler`: deja en el log las excepciones no controladas | Nada |
| [src/ServidorSoap/ServidorSoap.http](src/ServidorSoap/ServidorSoap.http) | Sobres SOAP crudos listos para enviar desde VS o VS Code | Puerto |
| [src/ClienteSoap/Program.cs](src/ClienteSoap/Program.cs) | `ChannelFactory<IServicioCuentas>`, timeouts, fault tipado y Close/Abort | Llamadas |
| [src/ClienteSoap/appsettings.json](src/ClienteSoap/appsettings.json) | URL del servicio y timeout | URL |
| [soap/consultar-saldo.xml](soap/consultar-saldo.xml) / [soap/registrar-deposito.xml](soap/registrar-deposito.xml) | Sobres para curl o Postman | Datos |
| [tests/ServidorSoap.Tests/ServicioCuentasTests.cs](tests/ServidorSoap.Tests/ServicioCuentasTests.cs) | Unitarios de la implementación (datos y faults) | Casos |
| [tests/ServidorSoap.Tests/ServidorSoapFixture.cs](tests/ServidorSoap.Tests/ServidorSoapFixture.cs) | Levanta el servidor real en un puerto libre | Nada |
| [tests/ServidorSoap.Tests/PuntaAPuntaTests.cs](tests/ServidorSoap.Tests/PuntaAPuntaTests.cs) | Llama por HTTP con `ChannelFactory` y revisa el WSDL | Casos |

Paquetes: CoreWCF.Http y CoreWCF.Primitives 1.9.2 (la última 1.x; apunta a netstandard2.0 y corre en net8.0). `CoreWCF.Metadata` no existe como paquete: el WSDL (`AddServiceModelMetadata`) viene en CoreWCF.Primitives. CoreWCF reconoce los atributos de `System.ServiceModel`, por eso el contrato se comparte tal cual.

### Agregar la referencia desde un WSDL

Visual Studio: clic derecho en el proyecto → **Add** → **Connected Service** → **WCF Web Service** (en versiones viejas, **Add Service Reference**) → pega `http://localhost:5160/ServicioCuentas.svc?wsdl` → **Go** → escribe el namespace (por ejemplo `ServicioCuentasRef`) → **Finish**. Crea `Connected Services/ServicioCuentasRef/Reference.cs` y agrega los paquetes `System.ServiceModel.*`.

CLI (probado con dotnet-svcutil 8.0.0 contra este servicio):

```bash
dotnet tool install --global dotnet-svcutil
cd src/MiCliente                       # la carpeta del .csproj que va a consumir el servicio
dotnet-svcutil http://localhost:5160/ServicioCuentas.svc?wsdl --namespace "*,ServicioCuentasRef"
# También acepta un archivo: dotnet-svcutil servicio.wsdl (si trae ?xsd=xsd0, baja también los .xsd)
```

Crea `ServiceReference/Reference.cs` y `dotnet-svcutil.params.json`, y agrega `System.ServiceModel.Http`, `.NetTcp` y `.Primitives` 8.* al `.csproj`. Se usa así:

```csharp
var cliente = new ServicioCuentasRef.ServicioCuentasClient(
    ServicioCuentasRef.ServicioCuentasClient.EndpointConfiguration.BasicHttpBinding_IServicioCuentas,
    "http://localhost:5160/ServicioCuentas.svc");            // CAMBIA AQUÍ: la URL real
try
{
    var saldo = await cliente.ConsultarSaldoAsync("1001-0001");
    await cliente.CloseAsync();
}
catch (System.ServiceModel.FaultException<ServicioCuentasRef.ErrorServicio> ex)
{
    Console.WriteLine(ex.Detail.Codigo);                       // el fault llega tipado también aquí
    cliente.Abort();
}
```

`ChannelFactory` (lo de `ClienteSoap`) se usa cuando tienes la librería de contratos; el proxy de svcutil (`ClientBase`), cuando solo tienes el WSDL.

### Llamarlo con un sobre SOAP crudo (curl o Postman)

Siempre es `POST` a la URL del servicio con `Content-Type: text/xml; charset=utf-8` y el header `SOAPAction` (sale del WSDL, atributo `soapAction` de cada operación):

```bash
curl -X POST http://localhost:5160/ServicioCuentas.svc \
  -H "Content-Type: text/xml; charset=utf-8" \
  -H "SOAPAction: \"http://bancoejemplo.com.do/cuentas/v1/IServicioCuentas/ConsultarSaldo\"" \
  --data-binary @soap/consultar-saldo.xml
```

En Postman: método POST, Body → raw → XML con el sobre de [soap/consultar-saldo.xml](soap/consultar-saldo.xml), y en Headers `Content-Type` y `SOAPAction`. En Windows PowerShell 5.1 escribe `curl.exe` (`curl` solo es un alias de `Invoke-WebRequest`). Usa `--data-binary` y no `-d`, porque `-d` quita los saltos de línea del archivo.

Respuesta de un fault (HTTP 500, como manda SOAP 1.1):

```xml
<s:Fault>
  <faultcode>s:Client</faultcode>
  <faultstring xml:lang="en-US">La cuenta 9999-9999 no existe.</faultstring>
  <detail>
    <ErrorServicio xmlns="http://bancoejemplo.com.do/cuentas/v1">
      <Codigo>CUENTA_NO_EXISTE</Codigo><Mensaje>La cuenta 9999-9999 no existe.</Mensaje>
    </ErrorServicio>
  </detail>
</s:Fault>
```

### SOAP vs REST

| | SOAP | REST |
|---|---|---|
| Formato | XML dentro de un sobre (`Envelope`, `Header`, `Body`) | JSON casi siempre (o lo que sea) |
| Contrato | WSDL obligatorio y tipado (XSD) | OpenAPI/Swagger opcional |
| Cómo se llama | siempre `POST`; la operación va en `SOAPAction` y en el cuerpo | verbos HTTP sobre recursos (`GET api/cuentas/1`) |
| Errores | `<s:Fault>` en el cuerpo con HTTP 500 | códigos HTTP (400, 404, 409, 500) + ProblemDetails |
| Estándares extra | WS-Security (firma y cifrado del mensaje), WS-ReliableMessaging, transacciones | HTTPS, OAuth2/JWT |
| Caché HTTP | no (todo es POST) | sí, con GET |
| Dónde se ve | bancos, gobierno, core bancario, integraciones entre instituciones | web, móvil, microservicios |

### Qué es el WSDL

Un XML que describe el servicio completo, para que una herramienta arme el cliente sola: `types` (los XSD de cada mensaje), `message` y `portType` (las operaciones con su entrada, salida y faults), `binding` (SOAP 1.1 o 1.2, `document/literal`, el `soapAction` de cada operación) y `service` (la URL). Aquí se publica en `?wsdl` y los esquemas en `?xsd=xsd0`. El servicio y el binding usan el mismo namespace que el contrato para que el WSDL salga en un solo documento, sin `wsdl:import`.

### Bindings

| Binding | Qué es | Cuándo |
|---|---|---|
| `BasicHttpBinding` | SOAP 1.1 por HTTP, `text/xml` | el más compatible (.NET Framework, Java, PHP, SoapUI); el de este proyecto |
| `BasicHttpBinding(BasicHttpSecurityMode.Transport)` | lo mismo por HTTPS | producción |
| `WSHttpBinding` | SOAP 1.2 + WS-* (seguridad de mensaje, sesiones), `application/soap+xml` | cuando el otro lado exige WS-Security |
| `NetTcpBinding` | binario por TCP (paquete CoreWCF.NetTcp) | .NET con .NET dentro de la red, más rápido |

Cliente y servidor tienen que usar el mismo binding: un `text/xml` contra un `application/soap+xml` responde 415.

### Faults

- `FaultException<ErrorServicio>` es un error esperado y declarado con `[FaultContract(typeof(ErrorServicio))]`: sale en el WSDL como `ErrorServicioFault` y el cliente lo atrapa tipado en `ex.Detail`. Un fault declarado no daña el canal.
- El servidor lanza `CoreWCF.FaultException<T>` y el cliente atrapa `System.ServiceModel.FaultException<T>`: no mezcles `using CoreWCF;` y `using System.ServiceModel;` en el mismo archivo.
- Una excepción no controlada llega como un `FaultException` genérico ("The server was unable to process the request due to an internal error...") salvo que actives `IncludeExceptionDetailInFaults` (solo en desarrollo). `LogErroresBehavior` la deja en el log del servidor.
- En el cliente: `FaultException<T>` → error de negocio; `CommunicationException` → red, URL o cuota; `TimeoutException` → no respondió a tiempo. Si algo falló, `Abort()`; si todo salió bien, `Close()`.

## Si da error

| Error | Causa | Solución |
|---|---|---|
| `System.InvalidOperationException: No service for type 'CoreWCF.Configuration.ServiceBuilder' has been registered.` | Falta `builder.Services.AddServiceModelServices();` | Agrégalo antes de `builder.Build()` |
| `System.InvalidOperationException: No service for type 'CoreWCF.Description.ServiceMetadataBehavior' has been registered.` | Falta `builder.Services.AddServiceModelMetadata();` (es lo que publica el WSDL) | Agrégalo antes de `builder.Build()` |
| `HTTP/1.1 400 Bad Request` con `Content-Length: 0` al mandar un sobre a mano (CoreWCF no deja nada en el log) | `SOAPAction` falta o no coincide con el WSDL, el elemento de la operación no trae el `xmlns` del contrato, falta un `[DataMember(IsRequired = true)]` o los elementos van en otro orden | Copia el sobre de `soap/*.xml`, toma el `soapAction` del WSDL y respeta el orden del DataContract |
| `HTTP/1.1 415 Unsupported Media Type` | `Content-Type` distinto de `text/xml` (por ejemplo `application/soap+xml`, que es SOAP 1.2, o `application/json`) | Con BasicHttpBinding: `Content-Type: text/xml; charset=utf-8` |
| `No connection could be made because the target machine actively refused it. (localhost:5160)` (`CommunicationException`) | El servidor no está corriendo o la URL o el puerto están mal | `dotnet run --project src/ServidorSoap`; revisa `ServicioCuentas:Url` |
| `The server was unable to process the request due to an internal error.  For more information about the error, either turn on IncludeExceptionDetailInFaults...` | Excepción no controlada en el servicio (no es `FaultException`) | Revisa el log del servidor; si es un error de negocio, lánzalo como `FaultException<ErrorServicio>` |
| `The maximum message size quota for incoming messages (65536) has been exceeded. To increase the quota, use the MaxReceivedMessageSize property on the appropriate binding element.` | La respuesta pesa más de 64 KB | Sube `MaxReceivedMessageSize` en el binding del cliente |
| El `catch (FaultException<ErrorServicio>)` no atrapa nada y llega un `FaultException` sin detalle | Falta `[FaultContract(typeof(ErrorServicio))]` en la operación, o el servicio lanzó otra excepción | Declara el fault en el contrato y lanza `FaultException<ErrorServicio>` |
| `The communication object, System.ServiceModel.Channels.ServiceChannel, cannot be used for communication because it is in the Faulted state.` | Se reusó o se cerró con `using` un canal que falló (pasa sobre todo con bindings con sesión: NetTcp, WSHttp) | Patrón Close/Abort de `ClienteSoap/Program.cs` y un canal nuevo |
| `Failed to bind to address http://127.0.0.1:5160: address already in use.` | Ya hay otra instancia del servidor corriendo | Ciérrala o cambia el puerto en `Properties/launchSettings.json` y en la URL del cliente |

## Cómo lo explico al evaluador

- Hospedé el servicio con CoreWCF dentro de ASP.NET Core: es el mismo modelo de WCF (contrato, DataContract, binding, faults) pero en .NET 8, con la DI de ASP.NET Core y Kestrel; el WSDL lo publica `AddServiceModelMetadata`.
- Puse el contrato en una librería compartida con los atributos de System.ServiceModel, que CoreWCF también reconoce; así servidor y cliente usan las mismas clases y el cliente es un `ChannelFactory` sin código generado. Si el consumidor solo tiene el WSDL, genera el proxy con `dotnet-svcutil` o Connected Services.
- Los errores de negocio son `FaultException<ErrorServicio>` declarados en el contrato, así el cliente recibe un código tipado; lo inesperado lo registra un `IErrorHandler` y al cliente le llega un fault genérico sin detalles internos.
- En el cliente configuré timeouts y tamaño máximo en el binding y cierro el canal con Close o Abort según cómo terminó, en vez de `using`.

## Comandos

```bash
dotnet restore
dotnet build
dotnet test                                    # 13 tests: unitarios + punta a punta con el servidor real

# Terminal 1: servidor
dotnet run --project src/ServidorSoap          # http://localhost:5160/ServicioCuentas.svc?wsdl
# Terminal 2: cliente
dotnet run --project src/ClienteSoap
dotnet run --project src/ClienteSoap -- --ServicioCuentas:Url=http://otro-servidor/ServicioCuentas.svc

# Sobre crudo (en PowerShell: curl.exe)
curl -X POST http://localhost:5160/ServicioCuentas.svc -H "Content-Type: text/xml; charset=utf-8" -H "SOAPAction: \"http://bancoejemplo.com.do/cuentas/v1/IServicioCuentas/RegistrarDeposito\"" --data-binary @soap/registrar-deposito.xml

# Proxy desde el WSDL
dotnet tool install --global dotnet-svcutil
dotnet-svcutil http://localhost:5160/ServicioCuentas.svc?wsdl --namespace "*,ServicioCuentasRef"

# Paquetes
dotnet add package CoreWCF.Http --version 1.9.2
dotnet add package CoreWCF.Primitives --version 1.9.2
dotnet add package System.ServiceModel.Http --version 8.1.2
dotnet add package System.ServiceModel.Primitives --version 8.1.2
```
