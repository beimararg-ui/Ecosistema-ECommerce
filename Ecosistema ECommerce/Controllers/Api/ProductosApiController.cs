using Ecosistema_ECommerce.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Ecosistema_ECommerce.Controllers.Api;

[ApiController]
[Route("api/productos")]
public class ProductosApiController : ControllerBase
{
    private readonly IProductoRepository _repo;

    public ProductosApiController(IProductoRepository repo) => _repo = repo;

    // SERVICIO 1: GET /api/productos/buscar?categoriaId=1&precioMax=100&soloDisponibles=true&termino=mouse
    [HttpGet("buscar")]
    public async Task<IActionResult> Buscar(
        [FromQuery] int? categoriaId,
        [FromQuery] decimal? precioMax,
        [FromQuery] bool? soloDisponibles,
        [FromQuery] string? termino)
    {
        if (precioMax is < 0)
            return BadRequest(new { mensaje = "El precio máximo no puede ser negativo." });

        var resultado = await _repo.BuscarCatalogoAsync(categoriaId, precioMax, soloDisponibles, termino);
        return Ok(resultado);
    }
}
