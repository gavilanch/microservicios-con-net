using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TiendaMVC.Servicios;

namespace TiendaMVC.Controllers
{
    [Authorize]
    public class PedidosController(ClientePedidos clientePedidos) : Controller
    {
        public async Task<IActionResult> Detalle(int id, CancellationToken cancellationToken)
        {
            var pedido = await clientePedidos.ObtenerPorId(id, cancellationToken);

            if (pedido is null)
            {
                return NotFound();
            }

            return View(pedido);
        }
    }

}
