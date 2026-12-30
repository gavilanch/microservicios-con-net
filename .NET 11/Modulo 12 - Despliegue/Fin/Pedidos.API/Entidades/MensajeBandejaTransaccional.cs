namespace Pedidos.API.Entidades
{
    public class MensajeBandejaTransaccional
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public required string Tipo { get; set; }
        public required string Contenido { get; set; }
        public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
        public DateTime? FechaPublicacion { get; set; }
        public int Intentos { get; set; }
        public string? UltimoError { get; set; }
    }
}
