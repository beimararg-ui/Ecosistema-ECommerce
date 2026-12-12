using Ecosistema_ECommerce.DTOs;
using Ecosistema_ECommerce.Interfaces;
using Ecosistema_ECommerce.Services;
using Microsoft.AspNetCore.Http;

namespace Ecosistema_ECommerce.Tests;

public class PedidoServiceTests
{
    private sealed class FakePedidoRepository : IPedidoRepository
    {
        public CrearPedidoDto? LastReceivedDto { get; private set; }
        public int CallCount { get; private set; }

        public Task<(bool Exito, string Error, int CodigoHttp, PedidoConfirmadoDto? Resultado)> ProcesarPedidoAsync(
            CrearPedidoDto dto)
        {
            CallCount++;
            LastReceivedDto = dto;

            var confirmado = new PedidoConfirmadoDto(
                1,
                DateTime.UtcNow,
                dto.ClienteNombre,
                150.00m,
                dto.Items.Sum(i => i.Cantidad));

            return Task.FromResult<(bool, string, int, PedidoConfirmadoDto?)>(
                (true, string.Empty, StatusCodes.Status201Created, confirmado));
        }

        public Task<ResumenEcommerceDto> ObtenerResumenAnaliticoAsync()
            => Task.FromResult(new ResumenEcommerceDto(0m, 0, [], []));
    }

    [Fact]
    public async Task ProcesarPedidoAsync_ListaItemsVacia_Retorna400SinLlamarRepositorio()
    {
        var repo = new FakePedidoRepository();
        var service = new PedidoService(repo);
        var dto = new CrearPedidoDto("Ana López", "ana@correo.com", []);

        var (exito, error, codigoHttp, resultado) = await service.ProcesarPedidoAsync(dto);

        Assert.False(exito);
        Assert.Equal(StatusCodes.Status400BadRequest, codigoHttp);
        Assert.Null(resultado);
        Assert.NotEmpty(error);
        Assert.Equal(0, repo.CallCount);
    }

    [Fact]
    public async Task ProcesarPedidoAsync_ItemsRepetidosYEspacios_ConsolidaCantidadesYNormalizaDatos()
    {
        var repo = new FakePedidoRepository();
        var service = new PedidoService(repo);
        var dto = new CrearPedidoDto(
            "  Carlos Mendoza  ",
            "  carlos@correo.com ",
            [
                new ItemPedidoRequestDto(4, 2),
                new ItemPedidoRequestDto(4, 3),
                new ItemPedidoRequestDto(5, 1)
            ]);

        var (exito, _, codigoHttp, resultado) = await service.ProcesarPedidoAsync(dto);

        Assert.True(exito);
        Assert.Equal(StatusCodes.Status201Created, codigoHttp);
        Assert.NotNull(resultado);
        Assert.Equal(1, repo.CallCount);
        Assert.NotNull(repo.LastReceivedDto);
        Assert.Equal("Carlos Mendoza", repo.LastReceivedDto!.ClienteNombre);
        Assert.Equal("carlos@correo.com", repo.LastReceivedDto.ClienteEmail);
        Assert.Equal(2, repo.LastReceivedDto.Items.Count);
        Assert.Equal(5, repo.LastReceivedDto.Items.Single(i => i.ProductoId == 4).Cantidad);
        Assert.Equal(1, repo.LastReceivedDto.Items.Single(i => i.ProductoId == 5).Cantidad);
    }

    [Theory]
    [InlineData(0, 2)]
    [InlineData(-1, 2)]
    [InlineData(4, 0)]
    [InlineData(4, 1001)]
    public async Task ProcesarPedidoAsync_ProductoIdOCantidadFueraDeRango_Retorna400(int productoId, int cantidad)
    {
        var repo = new FakePedidoRepository();
        var service = new PedidoService(repo);
        var dto = new CrearPedidoDto(
            "Lucía",
            "lucia@correo.com",
            [new ItemPedidoRequestDto(productoId, cantidad)]);

        var (exito, _, codigoHttp, _) = await service.ProcesarPedidoAsync(dto);

        Assert.False(exito);
        Assert.Equal(StatusCodes.Status400BadRequest, codigoHttp);
        Assert.Equal(0, repo.CallCount);
    }

    [Fact]
    public async Task ProcesarPedidoAsync_ItemsRepetidosSuperanMaximo1000_Retorna400()
    {
        var repo = new FakePedidoRepository();
        var service = new PedidoService(repo);
        var dto = new CrearPedidoDto(
            "Lucía",
            "lucia@correo.com",
            [
                new ItemPedidoRequestDto(4, 600),
                new ItemPedidoRequestDto(4, 500)
            ]);

        var (exito, _, codigoHttp, _) = await service.ProcesarPedidoAsync(dto);

        Assert.False(exito);
        Assert.Equal(StatusCodes.Status400BadRequest, codigoHttp);
        Assert.Equal(0, repo.CallCount);
    }
}
