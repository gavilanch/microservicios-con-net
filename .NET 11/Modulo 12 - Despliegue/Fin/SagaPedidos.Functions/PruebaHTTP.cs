using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using System;
using System.Collections.Generic;
using System.Text;

namespace SagaPedidos.Functions;

public class PruebaHTTP
{
    [Function(nameof(PruebaHTTP))]
    public IActionResult Run([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "saga/prueba")] HttpRequest request)
    {
        return new OkObjectResult(new { servicio = "saga-pedidos", estado = "activo" });
    }
}
