using LaCentral.UseCases.Iva;
using Microsoft.EntityFrameworkCore;
using LaCentral.Data;
using LaCentral.Data.Models;
using LaCentral.Data.Repositorios;
using LaCentral.UseCases;
using LaCentral.UseCases.Articulos;
using LaCentral.UseCases.Catalogo;
using LaCentral.UseCases.Clientes;
using LaCentral.UseCases.Comparador;
using LaCentral.UseCases.FacturasCompra;
using LaCentral.UseCases.FacturasVenta;
using LaCentral.UseCases.NotasCreditoCompra;
using LaCentral.UseCases.Proveedores;
using LaCentral.UseCases.Puertos;
using LaCentral.UseCases.Existencias;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using LaCentral.Api.Middleware;
using LaCentral.Api.Seguridad;
using System.Text;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<LaCentralDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Postgres")));

builder.Services.AddScoped<IServicioHash, ServicioHash>();
builder.Services.AddScoped<IUsuarioRepositorio, UsuarioRepositorio>();
builder.Services.AddScoped<IClienteRepositorio, ClienteRepositorio>();
builder.Services.AddScoped<IProveedorRepositorio, ProveedorRepositorio>();
builder.Services.AddScoped<IConsultaArticulosRepositorio, ArticuloRepositorio>();
builder.Services.AddScoped<IArticuloRepositorio, ArticuloRepositorio>();
builder.Services.AddScoped<IPreciosArticuloRepositorio, ArticuloRepositorio>();
builder.Services.AddScoped<IHistorialBajaRepositorio, HistorialBajaRepositorio>();
builder.Services.AddScoped<IFacturaCompraRepositorio, FacturaCompraRepositorio>();
builder.Services.AddScoped<IFacturaVentaRepositorio, FacturaVentaRepositorio>();
builder.Services.AddScoped<ITransferenciaRepositorio, TransferenciaRepositorio>();
builder.Services.AddScoped<INotaCreditoCompraRepositorio, NotaCreditoCompraRepositorio>();
builder.Services.AddScoped<IUnidadDeTrabajo, UnidadDeTrabajo>();
builder.Services.AddScoped<IGeneradorToken, GeneradorToken>();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IContextoUsuario, ContextoUsuario>();


// Casos de uso: se registran como clase concreta, sin interfaz.
// Los controladores los reciben por constructor.
builder.Services.AddScoped<CrearUsuarioUseCase>();
builder.Services.AddScoped<AutenticarUsuarioUseCase>();
builder.Services.AddScoped<DarDeBajaUsuarioUseCase>();
builder.Services.AddScoped<ReactivarUsuarioUseCase>();
builder.Services.AddScoped<RestablecerContrasenaUseCase>();
builder.Services.AddScoped<CrearClienteUseCase>();
builder.Services.AddScoped<ConsultarClientesUseCase>();
builder.Services.AddScoped<ObtenerClienteDetalleUseCase>();
builder.Services.AddScoped<CrearProveedorUseCase>();
builder.Services.AddScoped<ModificarProveedorUseCase>();
builder.Services.AddScoped<ConsultarProveedoresUseCase>();
builder.Services.AddScoped<ObtenerProveedorDetalleUseCase>();
builder.Services.AddScoped<DarDeBajaProveedorUseCase>();
builder.Services.AddScoped<ReactivarProveedorUseCase>();
builder.Services.AddScoped<ModificarClienteUseCase>();
builder.Services.AddScoped<DarDeBajaClienteUseCase>();
builder.Services.AddScoped<ReactivarClienteUseCase>();
builder.Services.AddScoped<CrearArticuloUseCase>();
builder.Services.AddScoped<ConsultarArticulosUseCase>();
builder.Services.AddScoped<ObtenerArticuloDetalleUseCase>();
builder.Services.AddScoped<ObtenerHistorialComprasUseCase>();
builder.Services.AddScoped<IHistorialComprasRepositorio, ArticuloRepositorio>();
builder.Services.AddScoped<ModificarArticuloUseCase>();
builder.Services.AddScoped<AsignarUbicacionArticuloUseCase>();
builder.Services.AddScoped<RetirarCodigoProveedorUseCase>();
builder.Services.AddScoped<CambiarAlicuotaIvaArticuloUseCase>();
// 058 CA-001 (D-S7-29): las alícuotas de IVA salen de la configuración.
builder.Services.AddSingleton(sp =>
    sp.GetRequiredService<IConfiguration>().GetSection("Iva:Alicuotas").Get<decimal[]>() is { Length: > 0 } alicuotas
        ? new AlicuotasIva(alicuotas)
        : AlicuotasIva.PorDefecto);
builder.Services.AddScoped<DarDeBajaArticuloUseCase>();
builder.Services.AddScoped<ReactivarArticuloUseCase>();
builder.Services.AddScoped<CalcularPreciosArticuloUseCase>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<RegistrarFacturaCompraUseCase>();
builder.Services.AddScoped<RegistrarFacturaVentaUseCase>();
builder.Services.AddScoped<AnularFacturaVentaUseCase>();
builder.Services.AddScoped<ConsultarFacturasVentaUseCase>();
builder.Services.AddScoped<ModificarFacturaVentaUseCase>();
builder.Services.AddScoped<ConsultarDisponibilidadVentaUseCase>();
builder.Services.AddScoped<RegistrarTransferenciaUseCase>();
builder.Services.AddScoped<ConsultarTotalesFacturaCompraUseCase>();
builder.Services.AddScoped<ConsultarFacturasCompraUseCase>();
builder.Services.AddScoped<AnularFacturaCompraUseCase>();
builder.Services.AddScoped<CorregirDestinoFacturaCompraUseCase>();
builder.Services.AddScoped<ConsultarDestinoFacturaCompraUseCase>();
builder.Services.AddScoped<RegistrarNotaCreditoCompraUseCase>();
builder.Services.AddScoped<AnularNotaCreditoCompraUseCase>();
builder.Services.AddScoped<ConsultarNotasCreditoCompraUseCase>();
builder.Services.AddScoped<InterpretarFacturaPdfUseCase>();
builder.Services.AddScoped<InterpretarNotaCreditoPdfUseCase>();
builder.Services.AddScoped<ILectorTextoPdf, LaCentral.Api.Pdf.LectorTextoPdf>();
// 053 · D-S7-11: el umbral de parecido es configurable (Catalogo:UmbralParecido); 0,3 por defecto.
builder.Services.AddSingleton(sp => new OpcionesCandidatos(
    sp.GetRequiredService<IConfiguration>().GetValue("Catalogo:UmbralParecido", 0.3)));
builder.Services.AddScoped<ICatalogoCandidatosRepositorio, CatalogoCandidatosRepositorio>();
builder.Services.AddScoped<BuscarCandidatosUseCase>();
builder.Services.AddScoped<ICatalogoVinculacionRepositorio, CatalogoVinculacionRepositorio>();
builder.Services.AddScoped<VincularFilaCatalogoUseCase>();
builder.Services.AddScoped<CrearYVincularArticuloUseCase>();
builder.Services.AddScoped<DesvincularCodigoUseCase>();
builder.Services.AddScoped<IComparadorRepositorio, ComparadorRepositorio>();
builder.Services.AddScoped<ObtenerComparadorUseCase>();


builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true, // Acá se cumple tu prueba de token vencido
            ValidateIssuerSigningKey = true,
            
            // Mapeo directo a tu appsettings.json
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"] ?? string.Empty))
        };
    });

builder.Services.AddOpenApi(opciones =>
{
    // Suma el esquema Bearer al documento: es lo que habilita el
    // botón Authorize de Swagger para probar endpoints protegidos.
    opciones.AddDocumentTransformer<SeguridadOpenApi>();
});
// Los enums viajan por nombre (Modalidad, BasePrecio, RazonAusenciaPrecio): un número
// no dice nada en el cliente y cambia si alguien reordena el enum.
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// ALTO 6: ninguna excepción sale con stack trace ni detalles internos.
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ManejadorExcepcionesGlobal>();

var app = builder.Build();

// Primero en el pipeline: tiene que envolver a todo lo demás. También gana
// sobre la página de excepciones del desarrollador en Development.
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "La Central · API v1");
        options.RoutePrefix = "swagger";
    });
}

app.UseHttpsRedirection();

app.UseAuthentication(); 
app.UseAuthorization();

app.MapControllers();
app.Run();


public partial class Program { }
