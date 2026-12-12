using Ecosistema_ECommerce.Models;
using Microsoft.EntityFrameworkCore;

namespace Ecosistema_ECommerce.Data;

/// <summary>
/// Inicializador de datos de prueba para el dominio de Electrónica y Tecnología.
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(ApplicationDbContext context)
    {
        await context.Database.EnsureCreatedAsync();

        if (await context.Categorias.AnyAsync())
        {
            return;
        }

        var laptops = new Categoria { Nombre = "Laptops y Cómputo" };
        var perifericos = new Categoria { Nombre = "Periféricos" };
        var audio = new Categoria { Nombre = "Audio y Sonido" };
        var monitores = new Categoria { Nombre = "Monitores y Pantallas" };
        var redes = new Categoria { Nombre = "Redes y Almacenamiento" };

        context.Categorias.AddRange(laptops, perifericos, audio, monitores, redes);
        await context.SaveChangesAsync();

        var productos = new List<Producto>
        {
            new() { Nombre = "Laptop Ultrabook Pro 14\" 16GB RAM", Precio = 1150.00m, Stock = 12, CategoriaId = laptops.Id },
            new() { Nombre = "Laptop Gamer Ryzen 7 RTX 4060", Precio = 1499.99m, Stock = 4, CategoriaId = laptops.Id },
            new() { Nombre = "Mini PC Intel Core i5 512GB SSD", Precio = 540.00m, Stock = 8, CategoriaId = laptops.Id },

            new() { Nombre = "Mouse Inalámbrico Ergonómico Pro", Precio = 45.50m, Stock = 30, CategoriaId = perifericos.Id },
            new() { Nombre = "Teclado Mecánico RGB Switch Red", Precio = 89.90m, Stock = 18, CategoriaId = perifericos.Id },
            new() { Nombre = "Webcam Full HD 1080p con Micrófono", Precio = 59.00m, Stock = 3, CategoriaId = perifericos.Id },

            new() { Nombre = "Audífonos Bluetooth Cancelación de Ruido", Precio = 179.00m, Stock = 15, CategoriaId = audio.Id },
            new() { Nombre = "Micrófono Condensador USB Studio", Precio = 95.00m, Stock = 5, CategoriaId = audio.Id },
            new() { Nombre = "Barra de Sonido Compacta 2.1", Precio = 129.00m, Stock = 0, CategoriaId = audio.Id },

            new() { Nombre = "Monitor IPS 27\" QHD 165Hz", Precio = 319.99m, Stock = 10, CategoriaId = monitores.Id },
            new() { Nombre = "Monitor Portátil USB-C 15.6\" FHD", Precio = 189.50m, Stock = 2, CategoriaId = monitores.Id },

            new() { Nombre = "SSD NVMe M.2 1TB Gen4", Precio = 78.00m, Stock = 25, CategoriaId = redes.Id },
            new() { Nombre = "Router Wi-Fi 6 Dual Band AX3000", Precio = 99.00m, Stock = 14, CategoriaId = redes.Id }
        };

        context.Productos.AddRange(productos);
        await context.SaveChangesAsync();
    }
}
