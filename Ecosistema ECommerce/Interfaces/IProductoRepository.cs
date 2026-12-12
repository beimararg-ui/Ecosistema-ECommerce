using Ecosistema_ECommerce.DTOs;

namespace Ecosistema_ECommerce.Interfaces;

/// <summary>
/// Contrato de acceso a datos para consultas del catálogo de productos.
/// </summary>
public interface IProductoRepository
{
    Task<IEnumerable<ProductoCatalogoDto>> BuscarCatalogoAsync(
        int? categoriaId,
        decimal? precioMax,
        bool? soloDisponibles,
        string? termino);
}
