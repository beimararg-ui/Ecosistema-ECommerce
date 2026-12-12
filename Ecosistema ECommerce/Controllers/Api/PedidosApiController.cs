using Ecosistema_ECommerce.DTOs;
using Ecosistema_ECommerce.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Ecosistema_ECommerce.Controllers.Api;

[ApiController]
[Route("api/pedidos")]
public class PedidosApiController : ControllerBase
{
    private readonly IPedidoService _pedidoService;

    public PedidosApiController(IPedidoService pedidoService) => _pedidoService = pedidoService;

    // SERVICIO 2: POST /api/pedidos
    [HttpPost]
    public async Task<IActionResult> CrearPedido([FromBody] CrearPedidoDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var (exito, error, codigoHttp, resultado) = await _pedidoService.ProcesarPedidoAsync(dto);

        if (!exito)
        {
            return codigoHttp switch
            {
                StatusCodes.Status404NotFound => NotFound(new { mensaje = error }),
                StatusCodes.Status409Conflict => Conflict(new { mensaje = error }),
                _ => BadRequest(new { mensaje = error })
            };
        }

        return StatusCode(StatusCodes.Status201Created, resultado);
    }
}
