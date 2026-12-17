using System.Diagnostics.Metrics;

namespace TiendaMVC.Metricas;

public static class MetricasTienda
{
    private static readonly Meter Meter = new("TiendaMVC");
    public static readonly Counter<long> ProductosAgregadosAlCarrito = Meter.CreateCounter<long>("carrito.agregados");
}
