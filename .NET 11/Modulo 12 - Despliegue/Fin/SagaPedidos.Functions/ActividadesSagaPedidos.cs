using ContratosIntegracion;
using Mensajeria.Saga;
using Microsoft.Azure.Functions.Worker;
using RabbitMQ.Client;
using System;
using System.Collections.Generic;
using System.Text;

namespace SagaPedidos.Functions;

public class ActividadesSagaPedidos(IConnection conexion)
{
    [Function(nameof(ReservarInventario))]
    public async Task ReservarInventario([ActivityTrigger] ReservarInventario reservarInventario, 
                        CancellationToken cancellationToken)
    {
        await ColasSaga.PublicaMensaje(conexion, ColasSaga.Reservar, 
                    reservarInventario, reservarInventario.InstanciaId, cancellationToken);
    }

    [Function(nameof(LiberarInventario))]
    public async Task LiberarInventario([ActivityTrigger] LiberarInventario liberarInventario, CancellationToken cancellationToken)
    {
        await ColasSaga.PublicaMensaje(conexion, ColasSaga.Liberar, liberarInventario, 
                    liberarInventario.InstanciaId, cancellationToken);
    }

    [Function(nameof(ProcesarPago))]
    public async Task ProcesarPago([ActivityTrigger] ProcesarPago procesarPago, CancellationToken cancellationToken)
    {
        await ColasSaga.PublicaMensaje(conexion, ColasSaga.Cobrar, procesarPago, procesarPago.InstanciaId, cancellationToken);
    }

    [Function(nameof(CambiarEstatusPedido))]
    public async Task CambiarEstatusPedido([ActivityTrigger] CambiarEstatusPedido cambiarEstatusPedido, CancellationToken cancellationToken)
    {
        await ColasSaga.PublicaMensaje(conexion, ColasSaga.CambiarEstatus, cambiarEstatusPedido, 
                        cambiarEstatusPedido.InstanciaId, cancellationToken);
    }


}
