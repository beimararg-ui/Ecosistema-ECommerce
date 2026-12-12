using Ecosistema_ECommerce.DTOs;

namespace Ecosistema_ECommerce.Interfaces;

/// <summary>
/// Contrato de lógica de negocio para la coordinación y validación de pedidos.
/// </summary>
public interface IPedidoService
{
    Task<(bool Exito, string Error, int CodigoHttp, PedidoConfirmadoDto? Resultado)> ProcesarPedidoAsync(
        CrearPedidoDto dto);
}
