using Moq;
using Xunit;
using LaCentral.UseCases.Clientes;
using LaCentral.UseCases.Clientes.Dtos;
using LaCentral.UseCases.Puertos;
using LaCentral.UseCases.Comun;
using LaCentral.UseCases.Entidades;

namespace LaCentral.Tests.Clientes;

public class CrearClienteUseCaseTests
{
    private readonly Mock<IClienteRepositorio> _repoMock = new();
    private readonly Mock<IContextoUsuario> _contextoMock = new();

    private CrearClienteUseCase CrearCasoDeUso()
    {
        // Simulamos un operador válido para la trazabilidad
        _contextoMock.Setup(c => c.UsuarioId).Returns(1); 
        return new CrearClienteUseCase(_repoMock.Object, _contextoMock.Object);
    }

    // Método auxiliar para no repetir la creación de un DTO válido en cada test
    private CrearClienteRequest CrearRequestValido() => new CrearClienteRequest(
        "CLI-001", 
        "La Central S.A.", 
        "30-11111111-8", 
        "RESPONSABLE_INSCRIPTO", 
        "Contado",
        new List<string> { "3511234567" }, 
        new List<string> { "Av. Colón 123" }
    );

    // 045 · la condición fiscal vacía es válida (decisión de Santi, 05/11/2026); se guarda vacía.
    [Fact]
    public async Task Ejecutar_CondicionFiscalVacia_DaDeAltaSinCondicion()
    {
        var caso = CrearCasoDeUso();
        var request = CrearRequestValido() with { CondicionFiscal = "" };

        var resultado = await caso.EjecutarAsync(request);

        Assert.True(resultado.IsSuccess, resultado.Error);
        _repoMock.Verify(r => r.AgregarAsync(It.Is<Cliente>(c => c.CondicionFiscal == ""), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Ejecutar_CamposObligatoriosVacios_DevuelveFalloInvalido()
    {
        // Arrange
        var caso = CrearCasoDeUso();
        // Pasamos vacío el código y la razón social
        var requestInvalido = new CrearClienteRequest("", "", null, "Resp. Inscripto", "Contado", new List<string>(), new List<string>());

        // Act
        var resultado = await caso.EjecutarAsync(requestInvalido);

        // Assert
        Assert.False(resultado.IsSuccess);
        Assert.Equal(TipoError.Invalido, resultado.Tipo);
    }

    [Fact]
    public async Task Ejecutar_CodigoDuplicado_DevuelveConflicto()
    {
        // Arrange
        _repoMock.Setup(r => r.ObtenerPorCodigoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Cliente { Id = 9, Codigo = "CLI-001", RazonSocial = "Existente" });
            
        var caso = CrearCasoDeUso();

        // Act
        var resultado = await caso.EjecutarAsync(CrearRequestValido());

        // Assert
        Assert.False(resultado.IsSuccess);
        Assert.Equal(TipoError.Conflicto, resultado.Tipo);
        Assert.Contains("código", resultado.Error);
    }

// Igual que proveedor (1.3): el conflicto informa CUÁL cliente ya tiene el código.
    [Fact]
    public async Task Ejecutar_CodigoDuplicado_InformaElClienteEnConflicto()
    {
        var request = CrearRequestValido();
        _repoMock.Setup(r => r.ObtenerPorCodigoAsync(request.Codigo, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Cliente { Id = 5, Codigo = request.Codigo, RazonSocial = "Repuestos Pérez" });

        var resultado = await CrearCasoDeUso().EjecutarAsync(request);

        Assert.Equal(TipoError.Conflicto, resultado.Tipo);
        Assert.Contains("Repuestos Pérez", resultado.Error);
        Assert.Contains(request.Codigo, resultado.Error);
        _repoMock.Verify(r => r.AgregarAsync(It.IsAny<Cliente>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Ejecutar_RazonSocialRepetida_DevuelveExitoConAdvertencia()
    {
        // Arrange
            
        // Simulamos que la razón social ya está registrada
        _repoMock.Setup(r => r.ExisteRazonSocialAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
            
        var caso = CrearCasoDeUso();

        // Act
        var resultado = await caso.EjecutarAsync(CrearRequestValido());

        // Assert
        Assert.True(resultado.IsSuccess);
        // Este es el test picante que valida que se guarde igual, pero tire la advertencia
        Assert.NotNull(resultado.Value?.Advertencia);
        Assert.Contains("Advertencia", resultado.Value.Advertencia);
    }

    [Fact]
    public async Task Ejecutar_DatosValidos_DevuelveExitoSinAdvertencia()
    {
        // Arrange
        _repoMock.Setup(r => r.ExisteRazonSocialAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
            
        var caso = CrearCasoDeUso();

        // Act
        var resultado = await caso.EjecutarAsync(CrearRequestValido());

        // Assert
        Assert.True(resultado.IsSuccess);
        Assert.Null(resultado.Value?.Advertencia);
        Assert.Equal("CLI-001", resultado.Value?.Codigo);
    }
    // =========================================================
    // HALLAZGO 3: VALIDACIÓN DE LÍMITES (5 TESTS INDIVIDUALES)
    // =========================================================

    [Fact]
    public async Task Ejecutar_CodigoExcedeMaximo_DevuelveFalloInvalido()
    {
        // Arrange
        var caso = CrearCasoDeUso();
        var requestMalo = CrearRequestValido() with { Codigo = new string('A', 21) }; // Límite 20

        // Act
        var resultado = await caso.EjecutarAsync(requestMalo);

        // Assert
        Assert.False(resultado.IsSuccess);
        Assert.Equal(TipoError.Invalido, resultado.Tipo);
    }

    [Fact]
    public async Task Ejecutar_RazonSocialExcedeMaximo_DevuelveFalloInvalido()
    {
        // Arrange
        var caso = CrearCasoDeUso();
        var requestMalo = CrearRequestValido() with { RazonSocial = new string('A', 121) }; // Límite 120

        // Act
        var resultado = await caso.EjecutarAsync(requestMalo);

        // Assert
        Assert.False(resultado.IsSuccess);
        Assert.Equal(TipoError.Invalido, resultado.Tipo);
    }

    [Fact]
    public async Task Ejecutar_CuitExcedeMaximo_DevuelveFalloInvalido()
    {
        // Arrange
        var caso = CrearCasoDeUso();
        var requestMalo = CrearRequestValido() with { Cuit = new string('1', 14) }; // Límite 13

        // Act
        var resultado = await caso.EjecutarAsync(requestMalo);

        // Assert
        Assert.False(resultado.IsSuccess);
        Assert.Equal(TipoError.Invalido, resultado.Tipo);
    }

    [Fact]
    public async Task Ejecutar_CondicionFiscalExcedeMaximo_DevuelveFalloInvalido()
    {
        // Arrange
        var caso = CrearCasoDeUso();
        var requestMalo = CrearRequestValido() with { CondicionFiscal = new string('A', 31) }; // Límite 30

        // Act
        var resultado = await caso.EjecutarAsync(requestMalo);

        // Assert
        Assert.False(resultado.IsSuccess);
        Assert.Equal(TipoError.Invalido, resultado.Tipo);
    }

    [Fact]
    public async Task Ejecutar_CondicionPagoExcedeMaximo_DevuelveFalloInvalido()
    {
        // Arrange
        var caso = CrearCasoDeUso();
        var requestMalo = CrearRequestValido() with { CondicionPago = new string('A', 61) }; // Límite 60

        // Act
        var resultado = await caso.EjecutarAsync(requestMalo);

        // Assert
        Assert.False(resultado.IsSuccess);
        Assert.Equal(TipoError.Invalido, resultado.Tipo);
    }

    // =========================================================
    // HALLAZGO 4: COLECCIONES NULAS
    // =========================================================

    [Fact]
    public async Task Ejecutar_ColeccionesNulas_DevuelveExitoSinExcepcion()
    {
        // Arrange
        _repoMock.Setup(r => r.ExisteRazonSocialAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        var caso = CrearCasoDeUso();
        
        // Simulamos que el frontend mandó null en vez de []
        var requestNulo = CrearRequestValido() with { Telefonos = null, Direcciones = null };

        // Act
        var resultado = await caso.EjecutarAsync(requestNulo);

        // Assert
        Assert.True(resultado.IsSuccess, "El caso de uso debería instanciar listas vacías y no tirar NullReferenceException.");
    }
}