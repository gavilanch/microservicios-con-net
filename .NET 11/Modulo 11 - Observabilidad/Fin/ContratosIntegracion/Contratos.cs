namespace ContratosIntegracion;

public record PedidoCreado(Guid EventoId, int PedidoId, string ClienteId, DateTime FechaCreacion);

public record ResultadoSaga(bool Aprobado, string Mensaje);

public record IniciarSagaPedido(Guid EventoId, int PedidoId);
public record PedidoCreadoRespuesta(int Id, string Instancia);
public record EstatusSagaDto(string Instancia, string Estatus, bool? Aprobado, string? Mensaje);

public record ReservarInventario(string InstanciaId, int PedidoId);
public record LiberarInventario(string InstanciaId, int PedidoId);
public record ResultadoReservaInventario(string InstanciaId, int PedidoId, bool Reservado);

public record ProcesarPago(string InstanciaId, int PedidoId);
public record ResultadoProcesarPago(string InstanciaId, int PedidoId, bool PagoExitoso);

public record CambiarEstatusPedido(string InstanciaId, int PedidoId, bool aprobado, string mensaje);