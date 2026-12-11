using LaCentral.Data.Models;
using LaCentral.Data.Repositorios;
using LaCentral.Tests.Infraestructura;
using Xunit.Abstractions;

namespace LaCentral.Tests.Data;

/// <summary>
/// Auditoría 04/12 F3 · 002 CA-002: buscar por CUIT encuentra exactamente uno, con guiones, sin guiones o
/// con espacios. La base guarda NN-NNNNNNNN-N (CHECK *_cuit_formato); la búsqueda no puede comparar contra lo tipeado.
/// </summary>
[Trait("Base", "PostgreSQL")]
public class BusquedaPorCuitPostgreSqlTests
{
    private readonly ITestOutputHelper _salida;
    public BusquedaPorCuitPostgreSqlTests(ITestOutputHelper salida) => _salida = salida;

    private const string Cuit = "27-31415926-5";
    private const string Otro = "27-31415927-5";
    // Difiere solo en el dígito verificador: la base no lo valida (base_completa.sql documenta 19 de origen con el
    // verificador mal), así que una comparación que lo ignore traería a los dos.
    private const string MismoSalvoVerificador = "27-31415926-3";
    private static readonly string[] Tipeados = [Cuit, "27314159265", " 27 31415926 5 "];

    [PostgreSqlFact]
    public async Task Clientes_PorCuitConOSinGuiones_DevuelvenExactamenteUno()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        await using (var setup = fixture.CrearContexto())
        {
            setup.Cliente.AddRange(
                new Cliente { Codigo = "CUIT-1", RazonSocial = "Cliente buscado", CuitCuil = Cuit, Activo = true },
                new Cliente { Codigo = "CUIT-2", RazonSocial = "Cliente vecino", CuitCuil = Otro, Activo = true },
                new Cliente { Codigo = "CUIT-3", RazonSocial = "Cliente otro verificador", CuitCuil = MismoSalvoVerificador, Activo = true });
            await setup.SaveChangesAsync();
        }

        foreach (var texto in Tipeados)
        {
            await using var contexto = fixture.CrearContexto();
            var (items, total) = await new ClienteRepositorio(contexto).BuscarAsync(texto, false, 1, 20);
            Assert.True(items.Count == 1 && items[0].Codigo == "CUIT-1" && total == 1,
                $"«{texto}»: {total} resultado(s) ({string.Join(", ", items.Select(i => i.Codigo))}).");
        }
    }

    [PostgreSqlFact]
    public async Task Proveedores_PorCuitConOSinGuiones_DevuelvenExactamenteUno()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        await using (var setup = fixture.CrearContexto())
        {
            setup.Proveedor.AddRange(
                new Proveedor { Codigo = "CUIT-1", RazonSocial = "Proveedor buscado", Cuit = Cuit, Activo = true },
                new Proveedor { Codigo = "CUIT-2", RazonSocial = "Proveedor vecino", Cuit = Otro, Activo = true },
                new Proveedor { Codigo = "CUIT-3", RazonSocial = "Proveedor otro verificador", Cuit = MismoSalvoVerificador, Activo = true });
            await setup.SaveChangesAsync();
        }

        foreach (var texto in Tipeados)
        {
            await using var contexto = fixture.CrearContexto();
            var (items, total) = await new ProveedorRepositorio(contexto).BuscarAsync(texto, false, 1, 20, porCuit: true);
            Assert.True(items.Count == 1 && items[0].Codigo == "CUIT-1" && total == 1,
                $"«{texto}»: {total} resultado(s) ({string.Join(", ", items.Select(i => i.Codigo))}).");
        }
    }
}
