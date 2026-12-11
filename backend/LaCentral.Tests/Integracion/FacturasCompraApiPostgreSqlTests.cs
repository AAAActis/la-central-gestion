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
/// POST /api/facturas-compra de punta a punta: JWT real, controlador, caso de uso,
/// repositorio y PostgreSQL en un esquema aislado. El usuario sale del token.
/// </summary>
[Trait("Proveedor", "PostgreSQL")]
[Trait("Base", "PostgreSQL")]
public class FacturasCompraApiPostgreSqlTests : IClassFixture<WebApplicationFactory<Program>>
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

    public FacturasCompraApiPostgreSqlTests(WebApplicationFactory<Program> factory, ITestOutputHelper salida)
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
                .GenerarToken(usuarioId, "test.compras", rol, 1);
            cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
        return cliente;
    }

    private sealed record Sembrado(int UsuarioId, int ProveedorId, int ArticuloId, short SucursalId);

    private static async Task<Sembrado> SembrarAsync(PostgreSqlPruebas fixture)
    {
        var usuarioId = await fixture.CrearUsuarioAsync("test.compras");
        await using var contexto = fixture.CrearContexto();
        var sucursal = await contexto.Sucursal.OrderBy(s => s.Id).Select(s => s.Id).FirstAsync();
        var proveedor = new Proveedor { Codigo = "PRV-API-FCO", RazonSocial = "Proveedor API", Activo = true };
        contexto.Proveedor.Add(proveedor);
        var articulo = new Articulo
        {
            CodigoInterno = "API-FCO-1", Nombre = "Artículo API", Activo = true,
            Stock = { new Stock { SucursalId = sucursal, Cantidad = 1m } }
        };
        contexto.Articulo.Add(articulo);
        await contexto.SaveChangesAsync();
        return new(usuarioId, proveedor.Id, articulo.Id, sucursal);
    }

    private static object Cuerpo(Sembrado s, string numero = "B-0002-00000045", bool conLineas = true) => new
    {
        proveedorId = s.ProveedorId,
        numero,
        fechaEmision = "2026-10-01",
        fechaVencimiento = "2026-10-31",
        percepcionIva = 21.5m,
        percepcionIibb = 3m,
        percepcionMunicipal = 0.5m,
        percepcionGanancias = 0m,
        tipoComprobante = "A",
        lineas = conLineas
            ? new[] { new { articuloId = s.ArticuloId, sucursalId = s.SucursalId, cantidad = 4m, precioUnitario = 50m, descuentoPorcentaje = 20m } }
            : Array.Empty<object>()
    };

    [PostgreSqlFact]
    public async Task Post_Valida_201ConIdYLocation_YLaCompraQuedaEscritaConElUsuarioDelToken()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, "OPERADOR", s.UsuarioId);

        var respuesta = await cliente.PostAsJsonAsync("/api/facturas-compra", Cuerpo(s));

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var id = (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        Assert.Equal($"/api/facturas-compra/{id}", respuesta.Headers.Location?.OriginalString);

        await using var relectura = fixture.CrearContexto();
        var factura = await relectura.FacturaCompra.AsNoTracking().SingleAsync(f => f.Id == id);
        Assert.Equal((s.ProveedorId, "B-0002-00000045", s.UsuarioId), (factura.ProveedorId, factura.Numero, factura.UsuarioId));
        Assert.Equal((new DateOnly(2026, 10, 1), (DateOnly?)new DateOnly(2026, 10, 31)), (factura.FechaEmision, factura.FechaVencimiento));
        Assert.Equal((21.5m, 3m, 0.5m, 0m),
            (factura.PercepcionIva, factura.PercepcionIibb, factura.PercepcionMunicipal, factura.PercepcionGanancias));
        Assert.Equal(5m, await relectura.Stock.Where(x => x.ArticuloId == s.ArticuloId && x.SucursalId == s.SucursalId)
            .Select(x => x.Cantidad).SingleAsync());
        Assert.Equal(40m, await relectura.Articulo.Where(a => a.Id == s.ArticuloId).Select(a => a.PrecioCosto).SingleAsync());
    }

    // HU-FCO-02 (026): la consulta por HTTP, con los filtros en la query.
    [PostgreSqlFact]
    public async Task Get_PorProveedorYRangoDeEmision_200ConLaPagina()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, "OPERADOR", s.UsuarioId);
        Assert.Equal(HttpStatusCode.Created, (await cliente.PostAsJsonAsync("/api/facturas-compra", Cuerpo(s))).StatusCode);

        var respuesta = await cliente.GetAsync(
            $"/api/facturas-compra?proveedorId={s.ProveedorId}&numero=B-0002-00000045&emisionDesde=2026-10-01&emisionHasta=2026-10-01&pagina=1&tamanoPagina=10");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var pagina = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, pagina.GetProperty("total").GetInt32());
        var fila = Assert.Single(pagina.GetProperty("items").EnumerateArray());
        Assert.Equal(("B-0002-00000045", "Proveedor API", false),
            (fila.GetProperty("numero").GetString(), fila.GetProperty("proveedor").GetString(), fila.GetProperty("anulada").GetBoolean()));
    }

    [PostgreSqlFact]
    public async Task Get_ConElRangoInvertido_400ConMensaje()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, "OPERADOR", s.UsuarioId);

        var respuesta = await cliente.GetAsync("/api/facturas-compra?vencimientoDesde=2026-10-31&vencimientoHasta=2026-10-01");

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Contains("El rango de vencimiento empieza después de terminar.", await respuesta.Content.ReadAsStringAsync());
    }

    // HU-FCO-04 (028) CA-006 y CA-007 (v1.2, D-S7-04): anula el ADMINISTRADOR del token, solo, sin autorizante.
    [PostgreSqlFact]
    public async Task PostAnulacion_DeUnAdministrador_204_YLaFacturaQuedaAnuladaConElUsuarioDelToken_SinAutorizante()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        int jefa;
        await using (var contexto = fixture.CrearContexto())
        {
            var admin = new Usuario
            {
                NombreUsuario = "jefa.api", HashContrasena = new ServicioHash().HashearClave("clave-jefa"),
                RolId = await contexto.Rol.Where(r => r.Nombre == "ADMINISTRADOR").Select(r => r.Id).SingleAsync(),
                SucursalId = s.SucursalId, Activo = true
            };
            contexto.Usuario.Add(admin);
            await contexto.SaveChangesAsync();
            jefa = admin.Id;
        }
        using var cliente = Cliente(fixture, "OPERADOR", s.UsuarioId);
        var alta = await cliente.PostAsJsonAsync("/api/facturas-compra", Cuerpo(s));
        var id = (await alta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

        // CA-007: el OPERADOR recibe 403 y no cambia nada.
        var delOperador = await cliente.PostAsJsonAsync($"/api/facturas-compra/{id}/anulacion", new { motivo = "Cargada dos veces" });
        Assert.Equal(HttpStatusCode.Forbidden, delOperador.StatusCode);
        await using (var antes = fixture.CrearContexto())
            Assert.Equal("ACTIVA", await antes.FacturaCompra.Where(f => f.Id == id).Select(f => f.Estado).SingleAsync());

        using var deLaJefa = Cliente(fixture, "ADMINISTRADOR", jefa);
        var respuesta = await deLaJefa.PostAsJsonAsync($"/api/facturas-compra/{id}/anulacion", new { motivo = "Cargada dos veces" });

        Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);
        await using var relectura = fixture.CrearContexto();
        var factura = await relectura.FacturaCompra.AsNoTracking().SingleAsync(f => f.Id == id);
        Assert.Equal(("ANULADA", "Cargada dos veces", (int?)jefa, (int?)null),
            (factura.Estado, factura.MotivoAnulacion, factura.UsuarioAnulacionId, factura.UsuarioAutorizacionId));
        Assert.Equal(1m, await relectura.Stock.Where(x => x.ArticuloId == s.ArticuloId && x.SucursalId == s.SucursalId)
            .Select(x => x.Cantidad).SingleAsync());
    }

    [PostgreSqlFact]
    public async Task PostAnulacion_DeUnaFacturaInexistente_404ConMensaje()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, "ADMINISTRADOR", s.UsuarioId);

        var respuesta = await cliente.PostAsJsonAsync("/api/facturas-compra/999999/anulacion", new { motivo = "Error" });

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
        Assert.Contains("La factura de compra indicada no existe.", await respuesta.Content.ReadAsStringAsync());
    }

    [PostgreSqlFact]
    public async Task Post_SinLineas_400YNoEscribe()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, "ADMINISTRADOR", s.UsuarioId);

        var respuesta = await cliente.PostAsJsonAsync("/api/facturas-compra", Cuerpo(s, conLineas: false));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        await using var relectura = fixture.CrearContexto();
        Assert.False(await relectura.FacturaCompra.AnyAsync());
    }

    [PostgreSqlFact]
    public async Task Post_SinFechaDeEmision_400YNoEscribe()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, "OPERADOR", s.UsuarioId);
        var cuerpo = JsonSerializer.SerializeToNode(Cuerpo(s))!.AsObject();
        cuerpo.Remove("fechaEmision");

        var respuesta = await cliente.PostAsJsonAsync("/api/facturas-compra", cuerpo);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        await using var relectura = fixture.CrearContexto();
        Assert.False(await relectura.FacturaCompra.AnyAsync());
    }

    // La base guarda 3 decimales de cantidad: 0,0004 se redondearía a 0 y violaría
    // fcd_cantidad_positiva (23514), que el manejador global informa como 500.
    [PostgreSqlFact]
    public Task Post_CantidadQueLaColumnaNoGuarda_400YNoEscribe() =>
        AfirmarRechazoSinEscrituraAsync(s => ("cantidad", 0.0004m));

    // Sin la validación del núcleo, la FK de sucursal (23503) sale como 500.
    [PostgreSqlFact]
    public Task Post_SucursalInexistente_400YNoEscribe() =>
        AfirmarRechazoSinEscrituraAsync(s => ("sucursalId", (decimal)short.MaxValue));

    [PostgreSqlFact]
    public async Task Post_EmisionFutura_400YNoEscribe()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, "OPERADOR", s.UsuarioId);
        var cuerpo = JsonSerializer.SerializeToNode(Cuerpo(s))!.AsObject();
        // Mañana en Argentina (UTC-3).
        var manana = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-3)).AddDays(1).ToString("yyyy-MM-dd");
        cuerpo["fechaEmision"] = manana;
        cuerpo["fechaVencimiento"] = manana;

        var respuesta = await cliente.PostAsJsonAsync("/api/facturas-compra", cuerpo);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Contains("La fecha de emisión", (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("detail").GetString());
        await using var relectura = fixture.CrearContexto();
        Assert.False(await relectura.FacturaCompra.AnyAsync());
        Assert.Equal(1m, await relectura.Stock.Where(x => x.ArticuloId == s.ArticuloId).SumAsync(x => x.Cantidad));
    }

    private async Task AfirmarRechazoSinEscrituraAsync(Func<Sembrado, (string Campo, decimal Valor)> cambio)
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, "OPERADOR", s.UsuarioId);
        var cuerpo = JsonSerializer.SerializeToNode(Cuerpo(s))!.AsObject();
        var (campo, valor) = cambio(s);
        cuerpo["lineas"]![0]![campo] = valor;

        var respuesta = await cliente.PostAsJsonAsync("/api/facturas-compra", cuerpo);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        await using var relectura = fixture.CrearContexto();
        Assert.False(await relectura.FacturaCompra.AnyAsync());
        Assert.Equal(1m, await relectura.Stock.Where(x => x.ArticuloId == s.ArticuloId).SumAsync(x => x.Cantidad));
    }

    // HU-FCO-01 CA5 y HU-ART-05 CA-001 en el mismo recorrido: un artículo dado de alta por
    // la API (nace con las seis filas, sin costo) se compra a 100 y la ficha muestra los
    // precios recalculados. Los ejemplos del plan, de punta a punta.
    [PostgreSqlFact]
    public async Task Post_Compra_LaFichaDelArticuloMuestraLosPreciosRecalculados()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, "OPERADOR", s.UsuarioId);
        var alta = await cliente.PostAsJsonAsync("/api/articulos", new { nombre = "Correa de distribución" });
        Assert.Equal(HttpStatusCode.Created, alta.StatusCode);
        var articuloId = (await alta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        var cuerpo = JsonSerializer.SerializeToNode(Cuerpo(s))!.AsObject();
        cuerpo["lineas"] = JsonSerializer.SerializeToNode(new[]
        {
            new { articuloId, sucursalId = s.SucursalId, cantidad = 1m, precioUnitario = 100m, descuentoPorcentaje = 0m }
        });

        var compra = await cliente.PostAsJsonAsync("/api/facturas-compra", cuerpo);
        var ficha = await cliente.GetAsync($"/api/articulos/{articuloId}");

        Assert.Equal(HttpStatusCode.Created, compra.StatusCode);
        Assert.Equal(HttpStatusCode.OK, ficha.StatusCode);
        var detalle = await ficha.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(100m, detalle.GetProperty("costoVigente").GetDecimal());
        var precios = detalle.GetProperty("precios").EnumerateArray().ToDictionary(
            p => p.GetProperty("modalidad").GetString()!,
            p => (Precio: p.GetProperty("precio").ValueKind == JsonValueKind.Null ? (decimal?)null : p.GetProperty("precio").GetDecimal(),
                  Razon: p.GetProperty("razonAusencia").ToString()));
        Assert.Equal(((decimal?)150m, ""), precios["Lista"]);
        Assert.Equal(((decimal?)100m, ""), precios["Costo"]);
        Assert.Equal(((decimal?)135m, ""), precios["EfectivoTransferencia"]);
        Assert.Equal(((decimal?)null, "TasaSinDefinir"), precios["Tarjeta3"]);
        Assert.Equal(((decimal?)null, "TasaSinDefinir"), precios["Tarjeta6"]);
        Assert.Equal(((decimal?)null, "CasoEspecialNoFijado"), precios["CasoEspecial"]);
    }

    // PostgreSQL no guarda el carácter NUL en un texto (22021): es un dato inválido, no un error del servidor.
    [PostgreSqlFact]
    public async Task Post_NumeroConCaracterNul_400YNoEscribe()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, "OPERADOR", s.UsuarioId);

        var respuesta = await cliente.PostAsJsonAsync("/api/facturas-compra", Cuerpo(s, numero: "A\u0000B"));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        var problema = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("caracteres no válidos", problema.GetProperty("detail").GetString());
        Assert.False(problema.TryGetProperty("errors", out _));
        await using var relectura = fixture.CrearContexto();
        Assert.False(await relectura.FacturaCompra.AnyAsync());
        Assert.Equal(1m, await relectura.Stock.Where(x => x.ArticuloId == s.ArticuloId).SumAsync(x => x.Cantidad));
    }

    [PostgreSqlFact]
    public async Task Post_NumeroActivoRepetido_409QueInformaLaFacturaEnConflicto()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, "OPERADOR", s.UsuarioId);
        var primera = await cliente.PostAsJsonAsync("/api/facturas-compra", Cuerpo(s));
        Assert.Equal(HttpStatusCode.Created, primera.StatusCode);
        var idPrimera = (await primera.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

        var respuesta = await cliente.PostAsJsonAsync("/api/facturas-compra", Cuerpo(s));

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
        Assert.Contains($"Id {idPrimera}", await respuesta.Content.ReadAsStringAsync());
        await using var relectura = fixture.CrearContexto();
        Assert.Equal(1, await relectura.FacturaCompra.CountAsync());
    }

    [PostgreSqlFact]
    public async Task Post_SinToken_401()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, rol: null);

        var respuesta = await cliente.PostAsJsonAsync("/api/facturas-compra", Cuerpo(s));

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [PostgreSqlFact]
    public async Task Post_RolSinPermiso_403()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, "INVITADO", s.UsuarioId);

        var respuesta = await cliente.PostAsJsonAsync("/api/facturas-compra", Cuerpo(s));

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
    }

    // ---- HU-FCO-06 (056) ----

    private static object CuerpoFco06(Sembrado s, string tipo, string numero) => new
    {
        proveedorId = s.ProveedorId,
        numero,
        tipoComprobante = tipo,
        fechaEmision = "2026-10-01",
        fechaVencimiento = "2026-10-31",
        fechaImputacion = "2026-11-03",
        percepcionIva = 10m,
        percepcionIibb = 2.5m,
        percepcionMunicipal = 0m,
        percepcionGanancias = 0m,
        lineas = new[]
        {
            new
            {
                articuloId = s.ArticuloId, sucursalId = s.SucursalId, cantidad = 2m, precioUnitario = 100m,
                descuentoPorcentaje = 10m, descuento2Porcentaje = 10m, descuento3Porcentaje = 0m
            }
        }
    };

    [PostgreSqlFact]
    public async Task Fco06_PostComprobanteB_201_YQuedanTipoImputacionYDescuentos()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, "OPERADOR", s.UsuarioId);

        var respuesta = await cliente.PostAsJsonAsync("/api/facturas-compra", CuerpoFco06(s, "B", "99-00000777"));

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var id = (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        await using var relectura = fixture.CrearContexto();
        var factura = await relectura.FacturaCompra.AsNoTracking().SingleAsync(f => f.Id == id);
        Assert.Equal(('B', "99-00000777", new DateOnly(2026, 11, 3)), (factura.TipoComprobante!.Value, factura.Numero, factura.FechaImputacion));
        var linea = await relectura.FacturaCompraDetalle.AsNoTracking().SingleAsync(d => d.FacturaCompraId == id);
        Assert.Equal((10m, 10m, 0m), (linea.DescuentoPorcentaje, linea.Descuento2Porcentaje, linea.Descuento3Porcentaje));
        Assert.Equal(81m, await relectura.Articulo.Where(a => a.Id == s.ArticuloId).Select(a => a.PrecioCosto).SingleAsync());
    }

    [PostgreSqlFact]
    public async Task Fco06_PostComprobanteBConNovecientosNoventaYNueve_400YNoEscribe()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, "OPERADOR", s.UsuarioId);

        var respuesta = await cliente.PostAsJsonAsync("/api/facturas-compra", CuerpoFco06(s, "B", "999-00000777"));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        await using var relectura = fixture.CrearContexto();
        Assert.False(await relectura.FacturaCompra.AnyAsync());
    }

    // CA-014 y CA-015: el total antes de confirmar, sin escribir nada.
    [PostgreSqlFact]
    public Task Fco06_PostCalculoComprobanteA_SumaIva_YNoEscribe() => CalculoAsync("A", "0001-00000001", 162m, 34.02m, 208.52m);

    [PostgreSqlFact]
    public Task Fco06_PostCalculoComprobanteB_SinIva_YNoEscribe() => CalculoAsync("B", "99-00000001", 162m, 0m, 174.5m);

    private async Task CalculoAsync(string tipo, string numero, decimal neto, decimal iva, decimal total)
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, "OPERADOR", s.UsuarioId);

        var respuesta = await cliente.PostAsJsonAsync("/api/facturas-compra/calculo", CuerpoFco06(s, tipo, numero));

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal((neto, iva, 12.5m, total),
            (cuerpo.GetProperty("neto").GetDecimal(), cuerpo.GetProperty("iva").GetDecimal(),
             cuerpo.GetProperty("percepciones").GetDecimal(), cuerpo.GetProperty("total").GetDecimal()));
        await using var relectura = fixture.CrearContexto();
        Assert.False(await relectura.FacturaCompra.AnyAsync());
        Assert.Equal(1m, await relectura.Stock.Where(x => x.ArticuloId == s.ArticuloId).Select(x => x.Cantidad).SingleAsync());
    }

    // D-S6-15: el cuarto descuento llega del cuerpo al caso de uso. /calculo no escribe, así que
    // no depende del script 10; el registro de la columna se prueba cuando esté aplicado.
    [PostgreSqlFact]
    public async Task Fco06_PostCalculo_ElCuartoDescuentoEntraEnElNeto()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, "OPERADOR", s.UsuarioId);
        var cuerpo = new
        {
            proveedorId = s.ProveedorId, numero = "99-00000001", tipoComprobante = "B", fechaEmision = "2026-10-01",
            percepcionIva = 0m, percepcionIibb = 0m, percepcionMunicipal = 0m, percepcionGanancias = 0m,
            lineas = new[]
            {
                new { articuloId = s.ArticuloId, sucursalId = s.SucursalId, cantidad = 2m, precioUnitario = 100m, descuentoPorcentaje = 0m, descuento4Porcentaje = 5m }
            }
        };

        var respuesta = await cliente.PostAsJsonAsync("/api/facturas-compra/calculo", cuerpo);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        // 2 × (100 − 5 %) = 190, sin IVA (B).
        Assert.Equal(190m, (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("neto").GetDecimal());
    }

    // Hallazgo no bloqueante de la ronda 1: /calculo pide sesión, como el registro.
    [PostgreSqlFact]
    public async Task Fco06_PostCalculoSinToken_401()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, rol: null);

        var respuesta = await cliente.PostAsJsonAsync("/api/facturas-compra/calculo", CuerpoFco06(s, "A", "0001-1"));

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    // HU-FCO-05 (029) · interpretación del PDF, con un PDF sintético de datos inventados.

    [PostgreSqlFact]
    public async Task PostPdf_FacturaDeUnLayoutConocido_200ConLaPropuesta_YNoEscribeNada()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        await using (var c = fixture.CrearContexto())
        {
            var proveedor = await c.Proveedor.FindAsync(s.ProveedorId);
            proveedor!.Cuit = FacturasCompra.PdfSintetico.CuitProveedor;
            c.ArticuloCodigoAlternativo.Add(new ArticuloCodigoAlternativo { ArticuloId = s.ArticuloId, ProveedorId = s.ProveedorId, Codigo = "AB-100" });
            await c.SaveChangesAsync();
        }
        using var cliente = Cliente(fixture, "OPERADOR", s.UsuarioId);
        using var formulario = new MultipartFormDataContent
        {
            { new ByteArrayContent(FacturasCompra.PdfSintetico.FacturaEtman()), "archivo", "factura.pdf" }
        };

        var respuesta = await cliente.PostAsync("/api/facturas-compra/pdf", formulario);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(s.ProveedorId, cuerpo.GetProperty("proveedorId").GetInt32());
        Assert.Equal("0042-00001234", cuerpo.GetProperty("numero").GetString());
        var lineas = cuerpo.GetProperty("lineas");
        Assert.Equal(s.ArticuloId, lineas[0].GetProperty("articuloId").GetInt32());
        Assert.Equal(JsonValueKind.Null, lineas[1].GetProperty("articuloId").ValueKind);
        await using var nuevo = fixture.CrearContexto();
        Assert.Equal(0, await nuevo.FacturaCompra.CountAsync());
        Assert.Equal(1m, await nuevo.Stock.Where(x => x.ArticuloId == s.ArticuloId).Select(x => x.Cantidad).SingleAsync());
        Assert.Equal(1, await nuevo.Articulo.CountAsync());
    }

    [PostgreSqlFact]
    public async Task PostPdf_ConElProveedorElegido_ResuelveSusCodigos_YElNumeroSaleDelNombreDelArchivo()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        await using (var c = fixture.CrearContexto())
        {
            c.ArticuloCodigoAlternativo.Add(new ArticuloCodigoAlternativo { ArticuloId = s.ArticuloId, ProveedorId = s.ProveedorId, Codigo = "QQ123" });
            await c.SaveChangesAsync();
        }
        using var cliente = Cliente(fixture, "OPERADOR", s.UsuarioId);
        using var formulario = new MultipartFormDataContent
        {
            { new ByteArrayContent(FacturasCompra.PdfSintetico.PresupuestoFazio()), "archivo", "Presupuesto_12345.pdf" },
            { new StringContent(s.ProveedorId.ToString()), "proveedorId" }
        };

        var respuesta = await cliente.PostAsync("/api/facturas-compra/pdf", formulario);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(s.ProveedorId.ToString(), cuerpo.GetProperty("proveedorId").GetRawText());
        Assert.Equal("99-12345", cuerpo.GetProperty("numero").GetString());
        Assert.Equal(s.ArticuloId, cuerpo.GetProperty("lineas")[0].GetProperty("articuloId").GetInt32());
    }

    [PostgreSqlFact]
    public async Task PostPdf_UnArchivoQueNoEsPdf_400ConElPedidoDeCargaManual()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, "OPERADOR", s.UsuarioId);
        using var formulario = new MultipartFormDataContent
        {
            { new ByteArrayContent("no soy un PDF"u8.ToArray()), "archivo", "factura.pdf" }
        };

        var respuesta = await cliente.PostAsync("/api/facturas-compra/pdf", formulario);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Contains("vía manual", await respuesta.Content.ReadAsStringAsync());
    }

    [PostgreSqlFact]
    public async Task PostPdf_SinArchivo_400ConElPedidoDeCargaManual()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, "OPERADOR", s.UsuarioId);
        using var formulario = new MultipartFormDataContent { { new StringContent("x"), "otro" } };

        var respuesta = await cliente.PostAsync("/api/facturas-compra/pdf", formulario);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Contains("vía manual", await respuesta.Content.ReadAsStringAsync());
    }

    [PostgreSqlFact]
    public async Task Fco05_PostDesdePdf_201_YLaFilaQuedaConOrigenPdf_LaManualConOrigenManual()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, "OPERADOR", s.UsuarioId);
        var manual = CuerpoFco06(s, "A", "0001-00000001");
        var json = JsonSerializer.SerializeToNode(CuerpoFco06(s, "A", "0001-00000002"))!.AsObject();
        json["desdePdf"] = true;

        var respuestaManual = await cliente.PostAsJsonAsync("/api/facturas-compra", manual);
        var respuestaPdf = await cliente.PostAsJsonAsync("/api/facturas-compra", json);

        Assert.Equal((HttpStatusCode.Created, HttpStatusCode.Created), (respuestaManual.StatusCode, respuestaPdf.StatusCode));
        await using var relectura = fixture.CrearContexto();
        var origenes = await relectura.FacturaCompra.AsNoTracking().OrderBy(f => f.Numero).Select(f => f.Origen).ToListAsync();
        Assert.Equal(["MANUAL", "PDF"], origenes);
    }
}
