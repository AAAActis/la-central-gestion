using LaCentral.Data.Models;
using LaCentral.Data.Repositorios;
using LaCentral.Tests.Infraestructura;
using Xunit.Abstractions;

namespace LaCentral.Tests.Data;

/// <summary>
/// Javi, 14/12: el cliente se busca también por código, como el proveedor (HU-FCO-06). «1» encuentra
/// 00001 primero; después los códigos que empiezan con lo escrito y después las razones sociales.
/// Un código con letras no se normaliza: vale tal cual, sin distinguir mayúsculas.
/// </summary>
[Trait("Base", "PostgreSQL")]
public class BusquedaClientePorCodigoPostgreSqlTests
{
    private readonly ITestOutputHelper _salida;
    public BusquedaClientePorCodigoPostgreSqlTests(ITestOutputHelper salida) => _salida = salida;

    // Los Ids siguen este orden: la exacta va última a propósito, el desempate por Id no la puede subir.
    private static readonly (string Codigo, string RazonSocial, bool Activo)[] Clientes =
    {
        ("X9", "Transportes Ruta 1 SRL", true),
        ("21", "Alfa Wqyz", true),
        ("11", "Beta Wqyz", true),
        ("111", "Gama Wqyz", true),
        ("00012", "Delta Wqyz", true),
        ("0A1", "Zeta Wqyz", true),
        ("A1", "Eta Wqyz", true),
        ("001", "Theta Wqyz de baja", false),
        ("00001", "Consumidor Final", true),
        ("A15", "Iota Wqyz", true),
    };

    [PostgreSqlFact]
    public async Task ElCodigoExactoVaPrimero_LuegoLosQueEmpiezanIgual_YDespuesLaRazonSocial()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        await using (var setup = fixture.CrearContexto())
        {
            // De a uno: así los Ids quedan en el orden de la lista.
            foreach (var (codigo, razonSocial, activo) in Clientes)
            {
                setup.Cliente.Add(new Cliente
                {
                    Codigo = codigo, RazonSocial = razonSocial, Activo = activo,
                    MotivoBaja = activo ? null : "prueba", FechaBaja = activo ? null : DateTime.UtcNow,
                });
                await setup.SaveChangesAsync();
            }
        }

        async Task<string[]> Buscar(string texto, bool incluirInactivos = false, int tamano = 20)
        {
            await using var contexto = fixture.CrearContexto();
            var (items, _) = await new ClienteRepositorio(contexto).BuscarAsync(texto, incluirInactivos, 1, tamano);
            return items.Select(c => c.Codigo).ToArray();
        }

        var uno = await Buscar("1");
        Assert.Equal("00001", uno[0]);
        Assert.Equal(new[] { "00012", "11", "111" }, uno.Skip(1).Take(3).Order().ToArray());
        Assert.Equal("X9", Assert.Single(uno.Skip(4)));
        Assert.Equal(new[] { "00001" }, await Buscar("1", tamano: 1));

        Assert.Equal("00001", (await Buscar("00001"))[0]);
        Assert.Equal("00001", (await Buscar("0001"))[0]);
        Assert.Equal("00012", (await Buscar("12"))[0]);

        // Con letras también hay parciales: el exacto primero.
        Assert.Equal(new[] { "A1", "A15" }, await Buscar("a1"));
        Assert.Equal(new[] { "0A1" }, await Buscar("0a1"));

        // Solo ceros: no coincide con todo el padrón.
        Assert.Equal(new[] { "00012", "00001" }, await Buscar("000"));
        Assert.Empty(await Buscar("zzzz"));

        var conBajas = await Buscar("1", incluirInactivos: true);
        Assert.Equal(new[] { "001", "00001" }, conBajas.Take(2).ToArray());
    }
}
