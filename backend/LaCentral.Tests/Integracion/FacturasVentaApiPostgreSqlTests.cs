using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using LaCentral.Api.Seguridad;
using LaCentral.Data.Models;
using LaCentral.Tests.Infraestructura;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit.Abstractions;

namespace LaCentral.Tests.Integracion;

/// <summary>
/// POST /api/facturas-venta (HU-FVE-01) POST /api/facturas-venta/{id}/anulacion (HU-FVE-04) las consultas GET (HU-FVE-02) y PUT /api/facturas-venta/{id} (HU-FVE-03) de punta a punta: JWT real, controlador, caso de uso,
/// repositorio y PostgreSQL en un esquema aislado. El usuario sale del token.
/// </summary>
[Trait("Proveedor", "PostgreSQL")]
[Trait("Base", "PostgreSQL")]
public class FacturasVentaApiPostgreSqlTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string JwtKey = "ClaveSecretaDePruebaMuyLargaParaQueNoFalle123!";
    private const string JwtIssuer = "LaCentralTests";
    private const string JwtAudience = "LaCentralTestsAudience";

    private static readonly Dictionary<string, string?> ConfiguracionJwt = new()
    {
        ["Jwt:Key"] = JwtKey, ["Jwt:Issuer"] = JwtIssuer, ["Jwt:Audience"] = JwtAudience
    };

    private readonly WebApplicationFactory<Program> _factory;
    private readonly ITestOutputHelper _salida;

    public FacturasVentaApiPostgreSqlTests(WebApplicationFactory<Program> factory, ITestOutputHelper salida)
        => (_factory, _salida) = (factory, salida);

    private HttpClient Cliente(PostgreSqlPruebas fixture, string? rol, int usuarioId = 1)
    {
        var cliente = fixture.Liberar(_factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(ConfiguracionJwt));
            builder.ConfigureTestServices(servicios =>
            {
                servicios.RemoveAll<DbContextOptions<LaCentralDbContext>>();
                servicios.RemoveAll<IDbContextOptionsConfiguration<LaCentralDbContext>>();
                servicios.AddDbContext<LaCentralDbContext>(o => o.UseNpgsql(fixture.ConexionAislada));
            });
        })).CreateClient();

        if (rol is not null)
        {
            var token = new GeneradorToken(new ConfigurationBuilder().AddInMemoryCollection(ConfiguracionJwt).Build())
                .GenerarToken(usuarioId, "test.ventas", rol, 1);
            cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
        return cliente;
    }

    private sealed record Sembrado(int UsuarioId, int ClienteId, int ArticuloId, short SucursalId);

    private static async Task<Sembrado> SembrarAsync(PostgreSqlPruebas fixture)
    {
        var usuarioId = await fixture.CrearUsuarioAsync("test.ventas");
        await using var contexto = fixture.CrearContexto();
        var sucursal = await contexto.Sucursal.Where(s => !s.EsReclamos).OrderBy(s => s.Id).Select(s => s.Id).FirstAsync();
        var cliente = new Cliente { Codigo = "CLI-API-FVE", RazonSocial = "Cliente API", Activo = true };
        contexto.Cliente.Add(cliente);
        var articulo = new Articulo
        {
            CodigoInterno = "API-FVE-1", Nombre = "Artículo API", Activo = true,
            Stock = { new Stock { SucursalId = sucursal, Cantidad = 10m } }
        };
        contexto.Articulo.Add(articulo);
        await contexto.SaveChangesAsync();
        return new(usuarioId, cliente.Id, articulo.Id, sucursal);
    }

    private static object Cuerpo(Sembrado s, string numero = "0003-00000045") => new
    {
        clienteId = s.ClienteId,
        numero,
        fecha = "2026-12-01",
        sucursalId = s.SucursalId,
        medioCobro = "EFECTIVO",
        lineas = new[] { new { articuloId = s.ArticuloId, cantidad = 4m, precioUnitario = 125.5m } }
    };

    [PostgreSqlFact]
    public async Task Post_Valida_201ConIdTotalYLocation_YLaVentaQuedaEscritaConElUsuarioDelTokenYElStockDescontado()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, "OPERADOR", s.UsuarioId);

        var respuesta = await cliente.PostAsJsonAsync("/api/facturas-venta", Cuerpo(s));

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        var id = json.GetProperty("id").GetInt32();
        Assert.Equal(502m, json.GetProperty("total").GetDecimal());
        Assert.Equal($"/api/facturas-venta/{id}", respuesta.Headers.Location?.OriginalString);

        await using var relectura = fixture.CrearContexto();
        var factura = await relectura.FacturaVenta.AsNoTracking().SingleAsync(f => f.Id == id);
        Assert.Equal((s.UsuarioId, "ACTIVA", "EFECTIVO"), (factura.UsuarioId, factura.Estado, factura.MedioCobro));
        Assert.Equal(6m, await relectura.Stock.Where(x => x.ArticuloId == s.ArticuloId && x.SucursalId == s.SucursalId)
            .Select(x => x.Cantidad).SingleAsync());
    }

    [PostgreSqlFact]
    public async Task Post_NumeroActivoRepetido_409QueNombraLaFacturaConLaQueChoca()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, "ADMINISTRADOR", s.UsuarioId);
        var primera = await cliente.PostAsJsonAsync("/api/facturas-venta", Cuerpo(s));
        Assert.Equal(HttpStatusCode.Created, primera.StatusCode);
        var idPrimera = (await primera.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

        var respuesta = await cliente.PostAsJsonAsync("/api/facturas-venta", Cuerpo(s));

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
        var problema = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains($"Id {idPrimera}", problema.GetProperty("detail").GetString());
        await using var relectura = fixture.CrearContexto();
        Assert.Equal(1, await relectura.FacturaVenta.CountAsync());
    }

    [PostgreSqlFact]
    public async Task Post_SinLineas_400ConMensaje()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, "OPERADOR", s.UsuarioId);

        var respuesta = await cliente.PostAsJsonAsync("/api/facturas-venta", new
        {
            clienteId = s.ClienteId, numero = "1", fecha = "2026-12-01", sucursalId = s.SucursalId,
            medioCobro = "EFECTIVO", lineas = Array.Empty<object>()
        });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        var problema = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("al menos un artículo", problema.GetProperty("detail").GetString());
    }

    [PostgreSqlFact]
    public async Task Post_SinSesion_401YNoEscribe()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, rol: null);

        var respuesta = await cliente.PostAsJsonAsync("/api/facturas-venta", Cuerpo(s));

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        await using var relectura = fixture.CrearContexto();
        Assert.Equal(0, await relectura.FacturaVenta.CountAsync());
    }

    // ---- HU-FVE-04 (024): anulación ----

    private static async Task<int> VenderAsync(HttpClient cliente, Sembrado s)
    {
        var respuesta = await cliente.PostAsJsonAsync("/api/facturas-venta", Cuerpo(s));
        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        return (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
    }

    private static async Task<(string Estado, decimal Stock)> EstadoYStockAsync(PostgreSqlPruebas fixture, Sembrado s, int id)
    {
        await using var relectura = fixture.CrearContexto();
        return (await relectura.FacturaVenta.Where(f => f.Id == id).Select(f => f.Estado).SingleAsync(),
            await relectura.Stock.Where(x => x.ArticuloId == s.ArticuloId && x.SucursalId == s.SucursalId).Select(x => x.Cantidad).SingleAsync());
    }

    [PostgreSqlFact]
    public async Task Anular_Administrador_204_ConElUsuarioDelToken_YElStockVuelve_YOtraVez409()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, "ADMINISTRADOR", s.UsuarioId);
        var id = await VenderAsync(cliente, s);

        var respuesta = await cliente.PostAsJsonAsync($"/api/facturas-venta/{id}/anulacion", new { motivo = "No retiró" });

        Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);
        Assert.Equal(("ANULADA", 10m), await EstadoYStockAsync(fixture, s, id));
        await using (var relectura = fixture.CrearContexto())
            Assert.Equal(s.UsuarioId, await relectura.FacturaVenta.Where(f => f.Id == id).Select(f => f.UsuarioAnulacionId).SingleAsync());

        var otraVez = await cliente.PostAsJsonAsync($"/api/facturas-venta/{id}/anulacion", new { motivo = "No retiró" });
        Assert.Equal(HttpStatusCode.Conflict, otraVez.StatusCode);
        Assert.Equal(("ANULADA", 10m), await EstadoYStockAsync(fixture, s, id));
    }

    [PostgreSqlFact]
    public async Task Anular_Operador_403YNoCambiaNada()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, "OPERADOR", s.UsuarioId);
        var id = await VenderAsync(cliente, s);

        var respuesta = await cliente.PostAsJsonAsync($"/api/facturas-venta/{id}/anulacion", new { motivo = "No retiró" });

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
        Assert.Equal(("ACTIVA", 6m), await EstadoYStockAsync(fixture, s, id));
    }

    [PostgreSqlFact]
    public async Task Anular_SinMotivo_400ConMensajeYNoCambiaNada()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, "ADMINISTRADOR", s.UsuarioId);
        var id = await VenderAsync(cliente, s);

        var respuesta = await cliente.PostAsJsonAsync($"/api/facturas-venta/{id}/anulacion", new { motivo = "  " });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        var problema = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("motivo", problema.GetProperty("detail").GetString());
        Assert.Equal(("ACTIVA", 6m), await EstadoYStockAsync(fixture, s, id));
    }

    /// <summary>Sin cuerpo lo frena el model binding (400) antes del caso de uso: no hay pedido nulo.</summary>
    [PostgreSqlFact]
    public async Task Anular_SinCuerpo_400YNoCambiaNada()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, "ADMINISTRADOR", s.UsuarioId);
        var id = await VenderAsync(cliente, s);

        var respuesta = await cliente.PostAsync($"/api/facturas-venta/{id}/anulacion",
            new StringContent("", System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal(("ACTIVA", 6m), await EstadoYStockAsync(fixture, s, id));
    }

    [PostgreSqlFact]
    public async Task Anular_FacturaInexistente_404()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, "ADMINISTRADOR", s.UsuarioId);

        var respuesta = await cliente.PostAsJsonAsync("/api/facturas-venta/999999/anulacion", new { motivo = "No retiró" });

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
    }

    [PostgreSqlFact]
    public async Task Anular_SinSesion_401YNoCambiaNada()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        int id;
        using (var vendedor = Cliente(fixture, "OPERADOR", s.UsuarioId))
            id = await VenderAsync(vendedor, s);
        using var cliente = Cliente(fixture, rol: null);

        var respuesta = await cliente.PostAsJsonAsync($"/api/facturas-venta/{id}/anulacion", new { motivo = "No retiró" });

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        Assert.Equal(("ACTIVA", 6m), await EstadoYStockAsync(fixture, s, id));
    }

    // ---- HU-FVE-02 (022): consulta ----

    [PostgreSqlFact]
    public async Task Get_ElLocationDelAlta_DevuelveLaFacturaConSusLineas()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, "OPERADOR", s.UsuarioId);
        var alta = await cliente.PostAsJsonAsync("/api/facturas-venta", Cuerpo(s));

        var respuesta = await cliente.GetAsync(alta.Headers.Location);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(("0003-00000045", "Cliente API", 502m, false),
            (json.GetProperty("numero").GetString(), json.GetProperty("cliente").GetString(),
             json.GetProperty("total").GetDecimal(), json.GetProperty("anulada").GetBoolean()));
        var linea = Assert.Single(json.GetProperty("lineas").EnumerateArray());
        Assert.Equal(("API-FVE-1", 4m, 502m),
            (linea.GetProperty("codigo").GetString(), linea.GetProperty("cantidad").GetDecimal(), linea.GetProperty("subtotal").GetDecimal()));
    }

    [PostgreSqlFact]
    public async Task Get_Inexistente_404()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, "OPERADOR", s.UsuarioId);

        Assert.Equal(HttpStatusCode.NotFound, (await cliente.GetAsync("/api/facturas-venta/999999")).StatusCode);
    }

    [PostgreSqlFact]
    public async Task Listado_FiltraPorClienteYNumero_YMarcaLaAnulada()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, "ADMINISTRADOR", s.UsuarioId);
        var id = await VenderAsync(cliente, s);
        await cliente.PostAsJsonAsync($"/api/facturas-venta/{id}/anulacion", new { motivo = "No retiró" });
        await cliente.PostAsJsonAsync("/api/facturas-venta", Cuerpo(s, "0003-00000046"));

        var respuesta = await cliente.GetAsync($"/api/facturas-venta?clienteId={s.ClienteId}&numero=0003-00000045&desde=2026-12-01&hasta=2026-12-01");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, json.GetProperty("total").GetInt32());
        var fila = Assert.Single(json.GetProperty("items").EnumerateArray());
        Assert.Equal((id, true), (fila.GetProperty("id").GetInt32(), fila.GetProperty("anulada").GetBoolean()));
    }

    [PostgreSqlFact]
    public async Task Listado_RangoInvertido_400()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, "OPERADOR", s.UsuarioId);

        var respuesta = await cliente.GetAsync("/api/facturas-venta?desde=2026-12-31&hasta=2026-12-01");

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [PostgreSqlFact]
    public async Task Consultas_SinSesion_401()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        using var cliente = Cliente(fixture, rol: null);

        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.GetAsync("/api/facturas-venta")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.GetAsync("/api/facturas-venta/1")).StatusCode);
    }

    // ---- HU-FVE-03 (023): modificación acotada ----

    private static async Task<short> OtraSalidaAsync(PostgreSqlPruebas fixture, Sembrado s)
    {
        await using var contexto = fixture.CrearContexto();
        return await contexto.Sucursal.Where(x => !x.EsReclamos && x.Id != s.SucursalId).OrderBy(x => x.Id).Select(x => x.Id).FirstAsync();
    }

    [PostgreSqlFact]
    public async Task Put_Operador_204_CambiaSalidaYReferencias_YMueveElStock()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        var otra = await OtraSalidaAsync(fixture, s);
        using var cliente = Cliente(fixture, "OPERADOR", s.UsuarioId);
        var id = await VenderAsync(cliente, s);

        var respuesta = await cliente.PutAsJsonAsync($"/api/facturas-venta/{id}",
            new { sucursalId = otra, ordenCompra = "OC-7", movil = "M-7", clienteId = s.ClienteId });

        Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);
        await using var relectura = fixture.CrearContexto();
        var factura = await relectura.FacturaVenta.AsNoTracking().SingleAsync(f => f.Id == id);
        Assert.Equal((otra, "OC-7", "M-7"), (factura.SucursalId, factura.OrdenCompra, factura.Movil));
        var stock = await relectura.Stock.AsNoTracking().Where(x => x.ArticuloId == s.ArticuloId)
            .ToDictionaryAsync(x => x.SucursalId, x => x.Cantidad);
        Assert.Equal((10m, -4m), (stock[s.SucursalId], stock[otra]));
    }

    [PostgreSqlFact]
    public async Task Put_ConLineas_400QueDiceQueSeAnula_YNoCambiaNada()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, "OPERADOR", s.UsuarioId);
        var id = await VenderAsync(cliente, s);

        var respuesta = await cliente.PutAsJsonAsync($"/api/facturas-venta/{id}", new
        {
            sucursalId = s.SucursalId,
            lineas = new[] { new { articuloId = s.ArticuloId, cantidad = 1m, precioUnitario = 1m } }
        });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        var problema = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("anul", problema.GetProperty("detail").GetString());
        Assert.Equal(("ACTIVA", 6m), await EstadoYStockAsync(fixture, s, id));
    }

    [PostgreSqlFact]
    public async Task Put_Anulada_409_YInexistente_404()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, "ADMINISTRADOR", s.UsuarioId);
        var id = await VenderAsync(cliente, s);
        await cliente.PostAsJsonAsync($"/api/facturas-venta/{id}/anulacion", new { motivo = "No retiró" });

        var anulada = await cliente.PutAsJsonAsync($"/api/facturas-venta/{id}", new { sucursalId = s.SucursalId });
        var inexistente = await cliente.PutAsJsonAsync("/api/facturas-venta/999999", new { sucursalId = s.SucursalId });

        Assert.Equal((HttpStatusCode.Conflict, HttpStatusCode.NotFound), (anulada.StatusCode, inexistente.StatusCode));
    }

    [PostgreSqlFact]
    public async Task Put_SinSesion_401()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        using var cliente = Cliente(fixture, rol: null);

        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.PutAsJsonAsync("/api/facturas-venta/1", new { sucursalId = 1 })).StatusCode);
    }
}
