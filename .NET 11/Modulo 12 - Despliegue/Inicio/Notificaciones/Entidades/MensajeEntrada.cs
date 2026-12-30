using System;
using System.Collections.Generic;
using System.Text;

namespace Notificaciones.Entidades
{
    internal class MensajeEntrada
    {
        public Guid EventoId { get; set; }
        public DateTime FechaProcesamiento { get; set; } = DateTime.UtcNow;
    }
}
