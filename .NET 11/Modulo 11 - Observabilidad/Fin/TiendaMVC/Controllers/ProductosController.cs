using Microsoft.AspNetCore.Mvc;
using TiendaMVC.Servicios;

namespace TiendaMVC.Controllers
{
    public class ProductosController(ClienteCatalogo clienteCatalogo, ILogger<ProductosController> logger) : Controller
    {
        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            logger.LogInformation("MVC - Preparando la petición al Gateway para obtener los productos");
            var productos = await clienteCatalogo.ObtenerProductos(cancellationToken);
            return View(productos);
        }
    }
}
