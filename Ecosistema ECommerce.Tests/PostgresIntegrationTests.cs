using Ecosistema_ECommerce.Data;
using Ecosistema_ECommerce.DTOs;
using Ecosistema_ECommerce.Repositories;
using Ecosistema_ECommerce.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Ecosistema_ECommerce.Tests;

/// <summary>
/// Pruebas de integración contra una base PostgreSQL aislada (ecommerce_tech_test_db).
/// </summary>
public class PostgresIntegrationTests : IAsyncLifetime
{
    private const string TestConnectionString =
        "Host=localhost;Port=5432;Database=ecommerce_tech_test_db;Username=postgres;Password=8446";

    private DbContextOptions<ApplicationDbContext> _options = null!;

    public async Task InitializeAsync()
    {
        _options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(TestConnectionString)
            .Options;

        await using var context = new ApplicationDbContext(_options);
        await context.Database.EnsureDeletedAsync();
        await DbSeeder.SeedAsync(context);
    }

    public async Task DisposeAsync()
    {
        await using var context = new ApplicationDbContext(_options);
        await context.Database.EnsureDeletedAsync();
    }

    [Fact]
    public async Task Servicio1_BuscarCatalogo_FiltrosCombinadosYOrdenAlfabetico()
    {
        await using var context = new ApplicationDbContext(_options);
        var perifericosId = await context.Categorias
            .Where(c => c.Nombre == "Periféricos")
            .Select(c => c.Id)
            .SingleAsync();

        var repo = new ProductoRepository(context);
        var resultado = (await repo.BuscarCatalogoAsync(
            categoriaId: perifericosId,
            precioMax: 100m,
            soloDisponibles: true,
            termino: null)).ToList();

        Assert.Equal(3, resultado.Count);
        Assert.All(resultado, p =>
        {
            Assert.Equal("Periféricos", p.Categoria);
            Assert.True(p.Precio <= 100m);
            Assert.True(p.Stock > 0);
        });
        Assert.Equal(
            resultado.Select(p => p.Nombre).OrderBy(n => n).ToList(),
            resultado.Select(p => p.Nombre).ToList());
    }

    [Fact]
    public async Task Servicio1_BuscarCatalogo_TerminoILikeInsensibleAMayusculas()
    {
        await using var context = new ApplicationDbContext(_options);
        var repo = new ProductoRepository(context);

        var resultado = (await repo.BuscarCatalogoAsync(
            categoriaId: null,
            precioMax: null,
            soloDisponibles: true,
            termino: "lApToP")).ToList();

        Assert.Equal(2, resultado.Count);
        Assert.All(resultado, p => Assert.Contains("Laptop", p.Nombre, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Servicio2_ProcesarPedido_CalculoZeroTrustYDescuentoDeStock()
    {
        await using var context = new ApplicationDbContext(_options);
        var mouse = await context.Productos.SingleAsync(p => p.Nombre.Contains("Mouse"));
        var teclado = await context.Productos.SingleAsync(p => p.Nombre.Contains("Teclado"));
        var stockInicialMouse = mouse.Stock;
        var stockInicialTeclado = teclado.Stock;

        var service = new PedidoService(new PedidoRepository(context));
        var dto = new CrearPedidoDto(
            "Carlos Mendoza",
            "carlos@ejemplo.com",
            [
                new ItemPedidoRequestDto(mouse.Id, 2),
                new ItemPedidoRequestDto(teclado.Id, 1)
            ]);

        var (exito, _, codigoHttp, confirmado) = await service.ProcesarPedidoAsync(dto);

        Assert.True(exito);
        Assert.Equal(StatusCodes.Status201Created, codigoHttp);
        Assert.NotNull(confirmado);
        Assert.Equal((mouse.Precio * 2) + teclado.Precio, confirmado!.Total);
        Assert.Equal(3, confirmado.TotalArticulos);

        await using var verifyContext = new ApplicationDbContext(_options);
        var mouseActualizado = await verifyContext.Productos.FindAsync(mouse.Id);
        var tecladoActualizado = await verifyContext.Productos.FindAsync(teclado.Id);
        Assert.Equal(stockInicialMouse - 2, mouseActualizado!.Stock);
        Assert.Equal(stockInicialTeclado - 1, tecladoActualizado!.Stock);
    }

    [Fact]
    public async Task Servicio2_StockInsuficiente_HaceRollbackYNoAlteraInventario()
    {
        await using var context = new ApplicationDbContext(_options);
        var mouse = await context.Productos.SingleAsync(p => p.Nombre.Contains("Mouse"));
        var monitorPortatil = await context.Productos.SingleAsync(p => p.Nombre.Contains("Monitor Portátil"));
        var stockInicialMouse = mouse.Stock;
        var stockInicialMonitor = monitorPortatil.Stock;

        var service = new PedidoService(new PedidoRepository(context));
        var dto = new CrearPedidoDto(
            "Ana Prueba",
            "ana@ejemplo.com",
            [
                new ItemPedidoRequestDto(mouse.Id, 1),
                new ItemPedidoRequestDto(monitorPortatil.Id, stockInicialMonitor + 5)
            ]);

        var (exito, error, codigoHttp, confirmado) = await service.ProcesarPedidoAsync(dto);

        Assert.False(exito);
        Assert.Equal(StatusCodes.Status409Conflict, codigoHttp);
        Assert.Null(confirmado);
        Assert.Contains("Stock insuficiente", error);

        await using var verifyContext = new ApplicationDbContext(_options);
        Assert.Equal(0, await verifyContext.Pedidos.CountAsync());
        Assert.Equal(stockInicialMouse, (await verifyContext.Productos.FindAsync(mouse.Id))!.Stock);
        Assert.Equal(stockInicialMonitor, (await verifyContext.Productos.FindAsync(monitorPortatil.Id))!.Stock);
    }

    [Fact]
    public async Task Servicio2_ProductoInexistente_Retorna404YRevierteTransaccion()
    {
        await using var context = new ApplicationDbContext(_options);
        var mouse = await context.Productos.SingleAsync(p => p.Nombre.Contains("Mouse"));
        var stockInicialMouse = mouse.Stock;

        var service = new PedidoService(new PedidoRepository(context));
        var dto = new CrearPedidoDto(
            "Ana Prueba",
            "ana@ejemplo.com",
            [
                new ItemPedidoRequestDto(mouse.Id, 2),
                new ItemPedidoRequestDto(99999, 1)
            ]);

        var (exito, _, codigoHttp, _) = await service.ProcesarPedidoAsync(dto);

        Assert.False(exito);
        Assert.Equal(StatusCodes.Status404NotFound, codigoHttp);

        await using var verifyContext = new ApplicationDbContext(_options);
        Assert.Equal(0, await verifyContext.Pedidos.CountAsync());
        Assert.Equal(stockInicialMouse, (await verifyContext.Productos.FindAsync(mouse.Id))!.Stock);
    }

    [Fact]
    public async Task Servicio3_ResumenAnalitico_CalculaIngresosTop3YAlertasStockEnSql()
    {
        await using var context = new ApplicationDbContext(_options);
        var mouse = await context.Productos.SingleAsync(p => p.Nombre.Contains("Mouse"));
        var teclado = await context.Productos.SingleAsync(p => p.Nombre.Contains("Teclado"));
        var ssd = await context.Productos.SingleAsync(p => p.Nombre.Contains("SSD NVMe"));
        var router = await context.Productos.SingleAsync(p => p.Nombre.Contains("Router"));

        var repo = new PedidoRepository(context);
        var service = new PedidoService(repo);

        await service.ProcesarPedidoAsync(new CrearPedidoDto("Cliente 1", "c1@test.com",
            [new ItemPedidoRequestDto(mouse.Id, 4), new ItemPedidoRequestDto(teclado.Id, 1)]));

        await service.ProcesarPedidoAsync(new CrearPedidoDto("Cliente 2", "c2@test.com",
            [new ItemPedidoRequestDto(mouse.Id, 2), new ItemPedidoRequestDto(ssd.Id, 3)]));

        await service.ProcesarPedidoAsync(new CrearPedidoDto("Cliente 3", "c3@test.com",
            [new ItemPedidoRequestDto(router.Id, 2)]));

        var resumen = await repo.ObtenerResumenAnaliticoAsync();

        var ingresosEsperados =
            (mouse.Precio * 6) + teclado.Precio + (ssd.Precio * 3) + (router.Precio * 2);

        Assert.Equal(3, resumen.TotalPedidos);
        Assert.Equal(ingresosEsperados, resumen.IngresosTotales);
        Assert.Equal(3, resumen.TopProductos.Count);
        Assert.Equal(mouse.Id, resumen.TopProductos[0].ProductoId);
        Assert.Equal(6, resumen.TopProductos[0].CantidadVendida);
        Assert.Equal(ssd.Id, resumen.TopProductos[1].ProductoId);
        Assert.Equal(3, resumen.TopProductos[1].CantidadVendida);
        Assert.Equal(router.Id, resumen.TopProductos[2].ProductoId);
        Assert.Equal(2, resumen.TopProductos[2].CantidadVendida);

        Assert.NotEmpty(resumen.AlertasStock);
        Assert.All(resumen.AlertasStock, a => Assert.True(a.StockActual <= 5));
    }
}
