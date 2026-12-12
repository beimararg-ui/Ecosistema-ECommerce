using Ecosistema_ECommerce.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Ecosistema_ECommerce.Controllers.Api;

[ApiController]
[Route("api/reportes")]
public class ReportesApiController : ControllerBase
{
    private readonly IPedidoRepository _repo;

    public ReportesApiController(IPedidoRepository repo) => _repo = repo;

    // SERVICIO 3: GET /api/reportes/resumen-ecommerce
    [HttpGet("resumen-ecommerce")]
    public async Task<IActionResult> ObtenerResumenEcommerce()
    {
        var resumen = await _repo.ObtenerResumenAnaliticoAsync();
        return Ok(resumen);
    }
}
