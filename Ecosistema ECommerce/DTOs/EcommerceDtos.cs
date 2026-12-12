using System.ComponentModel.DataAnnotations;

namespace Ecosistema_ECommerce.DTOs;

// Salida Servicio 1
public record ProductoCatalogoDto(int Id, string Nombre, decimal Precio, int Stock, string Categoria);

// Entrada y Salida Servicio 2
public record ItemPedidoRequestDto(
    [Required] int ProductoId,
    [Range(1, 1000)] int Cantidad);

public record CrearPedidoDto(
    [Required, StringLength(100)] string ClienteNombre,
    [Required, EmailAddress] string ClienteEmail,
    [Required, MinLength(1)] List<ItemPedidoRequestDto> Items);

public record PedidoConfirmadoDto(
    int PedidoId,
    DateTime Fecha,
    string Cliente,
    decimal Total,
    int TotalArticulos);

// Salida Servicio 3
public record TopProductoDto(
    int ProductoId,
    string Nombre,
    int CantidadVendida,
    decimal IngresoGenerado);

public record StockCriticoDto(
    int ProductoId,
    string Nombre,
    int StockActual);

public record ResumenEcommerceDto(
    decimal IngresosTotales,
    int TotalPedidos,
    List<TopProductoDto> TopProductos,
    List<StockCriticoDto> AlertasStock);
