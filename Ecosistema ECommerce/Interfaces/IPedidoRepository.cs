using Ecosistema_ECommerce.DTOs;

namespace Ecosistema_ECommerce.Interfaces;

/// <summary>
/// Contrato de acceso a datos para checkout transaccional y analítica de ventas.
/// </summary>
public interface IPedidoRepository
{
    Task<(bool Exito, string Error, int CodigoHttp, PedidoConfirmadoDto? Resultado)> ProcesarPedidoAsync(
        CrearPedidoDto dto);

    Task<ResumenEcommerceDto> ObtenerResumenAnaliticoAsync();
}
