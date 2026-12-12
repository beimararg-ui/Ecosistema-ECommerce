using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace Ecosistema_ECommerce.Models;

/// <summary>
/// Categoría de productos dentro de la tienda de electrónica.
/// </summary>
public class Categoria
{
    public int Id { get; set; }

    [Required, StringLength(60)]
    public string Nombre { get; set; } = string.Empty;

    public virtual ICollection<Producto> Productos { get; set; } = new HashSet<Producto>();
}

/// <summary>
/// Producto disponible en el catálogo de electrónica.
/// </summary>
public class Producto
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Nombre { get; set; } = string.Empty;

    [Precision(18, 2)]
    public decimal Precio { get; set; }

    public int Stock { get; set; }

    public int CategoriaId { get; set; }

    public virtual Categoria Categoria { get; set; } = null!;
}

/// <summary>
/// Cabecera de un pedido registrado mediante el proceso de checkout.
/// </summary>
public class Pedido
{
    public int Id { get; set; }

    public DateTime Fecha { get; set; } = DateTime.UtcNow;

    [Required, StringLength(100)]
    public string ClienteNombre { get; set; } = string.Empty;

    [Required, EmailAddress]
    public string ClienteEmail { get; set; } = string.Empty;

    [Precision(18, 2)]
    public decimal Total { get; set; }

    public virtual ICollection<DetallePedido> Detalles { get; set; } = new HashSet<DetallePedido>();
}

/// <summary>
/// Línea de detalle asociada a un pedido y a un producto específico.
/// </summary>
public class DetallePedido
{
    public int Id { get; set; }

    public int PedidoId { get; set; }

    public virtual Pedido Pedido { get; set; } = null!;

    public int ProductoId { get; set; }

    public virtual Producto Producto { get; set; } = null!;

    public int Cantidad { get; set; }

    [Precision(18, 2)]
    public decimal PrecioUnitario { get; set; }

    [Precision(18, 2)]
    public decimal Subtotal { get; set; }
}
