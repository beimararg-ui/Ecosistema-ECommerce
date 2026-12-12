using Ecosistema_ECommerce.Data;
using Ecosistema_ECommerce.DTOs;
using Ecosistema_ECommerce.Interfaces;
using Ecosistema_ECommerce.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Ecosistema_ECommerce.Repositories;

/// <summary>
/// Repositorio EF Core para el procesamiento transaccional de pedidos y reportes BI.
/// </summary>
public class PedidoRepository : IPedidoRepository
{
    private const int UmbralStockCritico = 5;
    private readonly ApplicationDbContext _context;

    public PedidoRepository(ApplicationDbContext context) => _context = context;

    public async Task<(bool Exito, string Error, int CodigoHttp, PedidoConfirmadoDto? Resultado)> ProcesarPedidoAsync(
        CrearPedidoDto dto)
    {
        await using var tx = await _context.Database.BeginTransactionAsync();

        try
        {
            var productoIds = dto.Items.Select(i => i.ProductoId).Distinct().ToList();

            var productosPorId = await _context.Productos
                .Where(p => productoIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id);

            var pedido = new Pedido
            {
                Fecha = DateTime.UtcNow,
                ClienteNombre = dto.ClienteNombre,
                ClienteEmail = dto.ClienteEmail
            };

            decimal total = 0m;
            int totalArticulos = 0;

            foreach (var item in dto.Items)
            {
                if (!productosPorId.TryGetValue(item.ProductoId, out var producto))
                {
                    await tx.RollbackAsync();
                    return (
                        false,
                        $"El producto con Id {item.ProductoId} no existe en el catálogo.",
                        StatusCodes.Status404NotFound,
                        null);
                }

                if (producto.Stock < item.Cantidad)
                {
                    await tx.RollbackAsync();
                    return (
                        false,
                        $"Stock insuficiente para '{producto.Nombre}'. Stock disponible: {producto.Stock}, cantidad solicitada: {item.Cantidad}.",
                        StatusCodes.Status409Conflict,
                        null);
                }

                // Regla Cero Confianza: precio unitario y subtotal calculados exclusivamente en servidor.
                decimal precioUnitario = producto.Precio;
                decimal subtotal = precioUnitario * item.Cantidad;

                producto.Stock -= item.Cantidad;
                total += subtotal;
                totalArticulos += item.Cantidad;

                pedido.Detalles.Add(new DetallePedido
                {
                    ProductoId = producto.Id,
                    Cantidad = item.Cantidad,
                    PrecioUnitario = precioUnitario,
                    Subtotal = subtotal
                });
            }

            pedido.Total = total;

            _context.Pedidos.Add(pedido);
            await _context.SaveChangesAsync();
            await tx.CommitAsync();

            var confirmado = new PedidoConfirmadoDto(
                pedido.Id,
                pedido.Fecha,
                pedido.ClienteNombre,
                pedido.Total,
                totalArticulos);

            return (true, string.Empty, StatusCodes.Status201Created, confirmado);
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task<ResumenEcommerceDto> ObtenerResumenAnaliticoAsync()
    {
        var totalPedidos = await _context.Pedidos
            .AsNoTracking()
            .CountAsync();

        var ingresosTotales = await _context.Pedidos
            .AsNoTracking()
            .SumAsync(p => (decimal?)p.Total) ?? 0m;

        var topProductos = await _context.DetallesPedido
            .AsNoTracking()
            .GroupBy(d => new { d.ProductoId, d.Producto.Nombre })
            .OrderByDescending(g => g.Sum(x => x.Cantidad))
            .ThenByDescending(g => g.Sum(x => x.Subtotal))
            .Take(3)
            .Select(g => new TopProductoDto(
                g.Key.ProductoId,
                g.Key.Nombre,
                g.Sum(x => x.Cantidad),
                g.Sum(x => x.Subtotal)))
            .ToListAsync();

        var alertasStock = await _context.Productos
            .AsNoTracking()
            .Where(p => p.Stock <= UmbralStockCritico)
            .OrderBy(p => p.Stock)
            .ThenBy(p => p.Nombre)
            .Select(p => new StockCriticoDto(
                p.Id,
                p.Nombre,
                p.Stock))
            .ToListAsync();

        return new ResumenEcommerceDto(
            ingresosTotales,
            totalPedidos,
            topProductos,
            alertasStock);
    }
}
