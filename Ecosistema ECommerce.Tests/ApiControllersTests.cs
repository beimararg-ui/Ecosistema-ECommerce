using Ecosistema_ECommerce.Controllers.Api;
using Ecosistema_ECommerce.DTOs;
using Ecosistema_ECommerce.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Ecosistema_ECommerce.Tests;

public class ApiControllersTests
{
    private sealed class StubProductoRepository(IEnumerable<ProductoCatalogoDto> items) : IProductoRepository
    {
        public int CallCount { get; private set; }

        public Task<IEnumerable<ProductoCatalogoDto>> BuscarCatalogoAsync(
            int? categoriaId, decimal? precioMax, bool? soloDisponibles, string? termino)
        {
            CallCount++;
            return Task.FromResult(items);
        }
    }

    private sealed class StubPedidoService(
        (bool Exito, string Error, int CodigoHttp, PedidoConfirmadoDto? Resultado) response) : IPedidoService
    {
        public Task<(bool Exito, string Error, int CodigoHttp, PedidoConfirmadoDto? Resultado)> ProcesarPedidoAsync(
            CrearPedidoDto dto) => Task.FromResult(response);
    }

    private sealed class StubPedidoRepository(ResumenEcommerceDto resumen) : IPedidoRepository
    {
        public Task<(bool Exito, string Error, int CodigoHttp, PedidoConfirmadoDto? Resultado)> ProcesarPedidoAsync(
            CrearPedidoDto dto) => throw new NotImplementedException();

        public Task<ResumenEcommerceDto> ObtenerResumenAnaliticoAsync() => Task.FromResult(resumen);
    }

    [Fact]
    public async Task ProductosBuscar_PrecioNegativo_Retorna400BadRequest()
    {
        var repo = new StubProductoRepository([]);
        var controller = new ProductosApiController(repo);

        var result = await controller.Buscar(null, -1m, null, null);

        Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal(0, repo.CallCount);
    }

    [Fact]
    public async Task ProductosBuscar_FiltrosValidos_Retorna200OkConLista()
    {
        var esperado = new List<ProductoCatalogoDto>
        {
            new(4, "Mouse Pro", 45.50m, 10, "Periféricos")
        };
        var repo = new StubProductoRepository(esperado);
        var controller = new ProductosApiController(repo);

        var result = await controller.Buscar(2, 100m, true, "mouse");

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(esperado, ok.Value);
        Assert.Equal(1, repo.CallCount);
    }

    [Fact]
    public async Task PedidosCrear_ModelStateInvalido_Retorna400BadRequest()
    {
        var service = new StubPedidoService((true, string.Empty, 201, null));
        var controller = new PedidosApiController(service);
        controller.ModelState.AddModelError("ClienteEmail", "Email inválido");
        var dto = new CrearPedidoDto("Ana", "invalido", [new ItemPedidoRequestDto(1, 1)]);

        var result = await controller.CrearPedido(dto);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Theory]
    [InlineData(StatusCodes.Status404NotFound, typeof(NotFoundObjectResult))]
    [InlineData(StatusCodes.Status409Conflict, typeof(ConflictObjectResult))]
    [InlineData(StatusCodes.Status400BadRequest, typeof(BadRequestObjectResult))]
    public async Task PedidosCrear_ErrorDeNegocio_RetornaCodigoHttpEsperado(int codigoHttp, Type expectedActionResult)
    {
        var service = new StubPedidoService((false, "Error de prueba", codigoHttp, null));
        var controller = new PedidosApiController(service);
        var dto = new CrearPedidoDto("Ana", "ana@correo.com", [new ItemPedidoRequestDto(1, 1)]);

        var result = await controller.CrearPedido(dto);

        Assert.IsType(expectedActionResult, result);
    }

    [Fact]
    public async Task PedidosCrear_Exito_Retorna201Created()
    {
        var confirmado = new PedidoConfirmadoDto(10, DateTime.UtcNow, "Ana", 91.00m, 2);
        var service = new StubPedidoService((true, string.Empty, StatusCodes.Status201Created, confirmado));
        var controller = new PedidosApiController(service);
        var dto = new CrearPedidoDto("Ana", "ana@correo.com", [new ItemPedidoRequestDto(4, 2)]);

        var result = await controller.CrearPedido(dto);

        var created = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status201Created, created.StatusCode);
        Assert.Equal(confirmado, created.Value);
    }

    [Fact]
    public async Task ReportesResumen_Retorna200OkConResumen()
    {
        var resumenEsperado = new ResumenEcommerceDto(
            500m,
            2,
            [new TopProductoDto(4, "Mouse Pro", 5, 227.50m)],
            [new StockCriticoDto(11, "Monitor Portátil", 2)]);
        var controller = new ReportesApiController(new StubPedidoRepository(resumenEsperado));

        var result = await controller.ObtenerResumenEcommerce();

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(resumenEsperado, ok.Value);
    }
}
