using Ecosistema_ECommerce.DTOs;
using Ecosistema_ECommerce.Interfaces;
using Microsoft.AspNetCore.Http;

namespace Ecosistema_ECommerce.Services;

/// <summary>
/// Capa de lógica de negocio que normaliza y valida reglas del pedido antes de persistir.
/// </summary>
public class PedidoService : IPedidoService
{
    private readonly IPedidoRepository _pedidoRepository;

    public PedidoService(IPedidoRepository pedidoRepository)
    {
        _pedidoRepository = pedidoRepository;
    }

    public async Task<(bool Exito, string Error, int CodigoHttp, PedidoConfirmadoDto? Resultado)> ProcesarPedidoAsync(
        CrearPedidoDto dto)
    {
        if (dto.Items is null || dto.Items.Count == 0)
        {
            return (
                false,
                "El pedido debe incluir al menos un artículo.",
                StatusCodes.Status400BadRequest,
                null);
        }

        // Agrupa ítems repetidos del mismo producto para evitar evadir la validación de stock.
        var itemsConsolidados = dto.Items
            .GroupBy(i => i.ProductoId)
            .Select(g => new ItemPedidoRequestDto(g.Key, g.Sum(x => x.Cantidad)))
            .ToList();

        if (itemsConsolidados.Any(i => i.ProductoId <= 0 || i.Cantidad < 1 || i.Cantidad > 1000))
        {
            return (
                false,
                "Cada ítem debe tener un ProductoId válido y una cantidad total entre 1 y 1000.",
                StatusCodes.Status400BadRequest,
                null);
        }

        var dtoNormalizado = new CrearPedidoDto(
            dto.ClienteNombre.Trim(),
            dto.ClienteEmail.Trim(),
            itemsConsolidados);

        return await _pedidoRepository.ProcesarPedidoAsync(dtoNormalizado);
    }
}
