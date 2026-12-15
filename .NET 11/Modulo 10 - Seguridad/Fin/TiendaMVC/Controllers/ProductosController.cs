using Microsoft.AspNetCore.Mvc;
using TiendaMVC.Servicios;

namespace TiendaMVC.Controllers
{
    public class ProductosController(ClienteCatalogo clienteCatalogo) : Controller
    {
        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            var productos = await clienteCatalogo.ObtenerProductos(cancellationToken);
            return View(productos);
        }
    }
}
