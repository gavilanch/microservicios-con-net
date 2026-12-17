using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TiendaMVC.DTOs;
using TiendaMVC.Metricas;
using TiendaMVC.Servicios;

namespace TiendaMVC.Controllers
{
    [Authorize]
    public sealed class CarritoController(ClienteCatalogo clienteCatalogo, ClientePedidos clientePedidos) : Controller
    {
        public async Task<IActionResult> Index()
        {
            await HttpContext.Session.LoadAsync();
            var carrito = CarritoSession.Obtener(HttpContext.Session);
            return View(carrito);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Agregar(int productoId, CancellationToken cancellationToken)
        {
            if (productoId <= 0)
                return BadRequest();

            var producto = await clienteCatalogo.ObtenerPorId(productoId, cancellationToken);

            if (producto is null)
                return NotFound();

            await HttpContext.Session.LoadAsync(cancellationToken);

            var carrito = CarritoSession.Obtener(HttpContext.Session);

            var item = carrito.FirstOrDefault(x => x.ProductoId == productoId);

            if (item is null)
            {
                carrito.Add(new ItemCarrito
                {
                    ProductoId = producto.Id,
                    Nombre = producto.Nombre,
                    Precio = producto.Precio,
                    Cantidad = 1
                });
            }
            else
            {
                item.Cantidad++;
            }

            CarritoSession.Guardar(HttpContext.Session, carrito);
            await HttpContext.Session.CommitAsync(cancellationToken);
            MetricasTienda.ProductosAgregadosAlCarrito.Add(1);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Eliminar(int productoId, CancellationToken cancellationToken)
        {
            await HttpContext.Session.LoadAsync(cancellationToken);
            var carrito = CarritoSession.Obtener(HttpContext.Session);
            carrito.RemoveAll(x => x.ProductoId == productoId);
            CarritoSession.Guardar(HttpContext.Session, carrito);
            await HttpContext.Session.CommitAsync(cancellationToken);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Confirmar(CancellationToken cancellationToken)
        {
            await HttpContext.Session.LoadAsync(cancellationToken);

            var carrito = CarritoSession.Obtener(HttpContext.Session);

            if (carrito.Count == 0)
            {
                return RedirectToAction(nameof(Index));
            }

            var solicitud = new CrearPedidoSolicitud(
                carrito.Select(item => new LineaPedidoSolicitud(
                    item.ProductoId,
                    item.Cantidad)).ToList());

            try
            {
                var pedido = await clientePedidos.Crear(solicitud, cancellationToken);

                HttpContext.Session.Remove("Carrito");

                await HttpContext.Session.CommitAsync(cancellationToken);

                return RedirectToAction("Detalle", "Pedidos", new { id = pedido.Id , instancia = pedido.Instancia});
            }
            catch (HttpRequestException)
            {
                TempData["Error"] = "No fue posible confirmar el pedido. Comprueba su estado antes de volver a intentarlo.";
                return RedirectToAction(nameof(Index));
            }
        }

    }
}
