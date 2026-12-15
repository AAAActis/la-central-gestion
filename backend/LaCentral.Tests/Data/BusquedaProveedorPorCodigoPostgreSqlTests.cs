using LaCentral.Data.Models;
using LaCentral.Data.Repositorios;
using LaCentral.Tests.Infraestructura;
using Xunit.Abstractions;

namespace LaCentral.Tests.Data;

/// <summary>
/// Javi, 14/12: el proveedor se busca por código también en su pantalla (porCuit=true, el valor por
/// defecto de la API). Mismo criterio que el cliente: el código exacto primero, después los que empiezan
/// con lo escrito y después las razones sociales. Con letras, tal cual, sin distinguir mayúsculas.
/// </summary>
[Trait("Base", "PostgreSQL")]
public class BusquedaProveedorPorCodigoPostgreSqlTests
{
    private readonly ITestOutputHelper _salida;
    public BusquedaProveedorPorCodigoPostgreSqlTests(ITestOutputHelper salida) => _salida = salida;

    // Los Ids siguen este orden: la exacta va última a propósito, el desempate por Id no la puede subir.
    private static readonly (string Codigo, string RazonSocial, bool Activo, string? Cuit)[] Proveedores =
    {
        ("X9", "Transportes Ruta 3 SRL", true, null),
        ("23", "Alfa Wqyz", true, "30-11111111-1"),
        ("35", "Beta Wqyz", true, null),
        ("333", "Gama Wqyz", true, null),
        ("0A1", "Zeta Wqyz", true, null),
        ("A15", "Iota Wqyz", true, null),
        ("A1", "Eta Wqyz", true, null),
        ("003", "Theta Wqyz de baja", false, null),
        ("00003", "Autocor", true, null),
    };

    [PostgreSqlFact]
    public async Task ElCodigoExactoVaPrimero_LuegoLosQueEmpiezanIgual_YDespuesLaRazonSocial()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        await using (var setup = fixture.CrearContexto())
        {
            // De a uno: así los Ids quedan en el orden de la lista.
            foreach (var (codigo, razonSocial, activo, cuit) in Proveedores)
            {
                setup.Proveedor.Add(new Proveedor
                {
                    Codigo = codigo, RazonSocial = razonSocial, Activo = activo, Cuit = cuit,
                    MotivoBaja = activo ? null : "prueba", FechaBaja = activo ? null : DateTime.UtcNow,
                });
                await setup.SaveChangesAsync();
            }
        }

        // true es la pantalla de Proveedores; false, la factura de compra y el selector del artículo.
        foreach (var porCuit in new[] { true, false })
        {
            async Task<string[]> Buscar(string texto, bool incluirInactivos = false, int tamano = 20)
            {
                await using var contexto = fixture.CrearContexto();
                var (items, _) = await new ProveedorRepositorio(contexto).BuscarAsync(texto, incluirInactivos, 1, tamano, porCuit);
                return items.Select(p => p.Codigo).ToArray();
            }

            foreach (var texto in new[] { "3", "03", "00003" })
                Assert.Equal("00003", (await Buscar(texto))[0]);

            var tres = await Buscar("3");
            Assert.Equal(new[] { "333", "35" }, tres.Skip(1).Take(2).Order().ToArray());
            Assert.Equal("X9", Assert.Single(tres.Skip(3)));
            Assert.Equal(new[] { "00003" }, await Buscar("3", tamano: 1));
            Assert.Equal("35", (await Buscar("00035"))[0]);

            Assert.Equal(new[] { "A1", "A15" }, await Buscar("a1"));
            Assert.Equal(new[] { "0A1" }, await Buscar("0a1"));

            // Solo ceros: no coincide con todo el padrón.
            Assert.Equal(new[] { "00003" }, await Buscar("000"));
            Assert.Empty(await Buscar("zzzz"));
            Assert.Equal(new[] { "00003" }, await Buscar("autocor"));

            var conBajas = await Buscar("3", incluirInactivos: true);
            Assert.Equal(new[] { "003", "00003" }, conBajas.Take(2).ToArray());

            // Con porCuit el CUIT sigue siendo exacto; sin él, no se busca por CUIT (HU-FCO-06).
            Assert.Equal(porCuit ? new[] { "23" } : Array.Empty<string>(), await Buscar("30-11111111-1"));
        }
    }
}
