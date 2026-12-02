using System.Text.Json;
using TiendaMVC.DTOs;

namespace TiendaMVC.Servicios
{
    public static class CarritoSession
    {
        private const string Clave = "Carrito";

        public static List<ItemCarrito> Obtener(ISession session)
        {
            var json = session.GetString(Clave);

            if (string.IsNullOrEmpty(json))
                return [];

            return JsonSerializer.Deserialize<List<ItemCarrito>>(json) ?? [];
        }

        public static void Guardar(ISession session, List<ItemCarrito> carrito)
        {
            var json = JsonSerializer.Serialize(carrito);
            session.SetString(Clave, json);
        }
    }

}
