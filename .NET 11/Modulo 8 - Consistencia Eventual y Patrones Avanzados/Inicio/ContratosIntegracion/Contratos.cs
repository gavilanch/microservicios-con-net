namespace ContratosIntegracion;

public record PedidoCreado(Guid EventoId, int PedidoId, string ClienteId, DateTime FechaCreacion);