namespace PoliMarket.Components.Patrones;

/// <summary>Resultado del recorrido completo de un pedido a través de los seis patrones.</summary>
public record DemoPatronesResultado(List<string> log, string mensajePedido, string mensajeDespacho);

/// <summary>
/// Ensamblaje: conecta los componentes por sus interfaces y recorre el flujo completo de
/// un pedido, en el que colaboran los seis patrones GoF aplicados a PoliMarket (Figura 15).
/// </summary>
public static class PoliMarketPatronesDemo
{
    public static DemoPatronesResultado EjecutarFlujoDePedido()
    {
        var log = new List<string>();
        var salida = new StringWriter();
        var consolaOriginal = Console.Out;
        Console.SetOut(salida);

        string mensajePedido;
        try
        {
            var arroz = new Producto("P-01", "Arroz 500 g", 5);
            var ofertas = new Dictionary<Producto, List<Proveedor>>
            {
                [arroz] = new List<Proveedor>
                {
                    new Proveedor("900-1", "Granos del Valle", 2_100, 5),
                    new Proveedor("900-2", "Distribuidora Andina", 2_400, 1)
                }
            };

            // Bodega: Subject (Observer) y Receiver (Command)
            var bodega = new Bodega();
            var invocador = new InvocadorBodega();

            // Entregas y Proveedores con sus estrategias (Strategy)
            var entregas = new Entregas();
            entregas.usarProceso(new ProcesoDespacho(new EntregaDomicilio(), invocador, bodega));

            var proveedores = new Proveedores(
                new GestorReposicion(new ReposicionPorMenorCosto(), ofertas),
                invocador, bodega);

            // Recursos Humanos (Factory Method) y Ventas (Facade)
            var rrhh = new RecursosHumanos();
            var ventas = new Ventas(rrhh, bodega, entregas);

            // Suscripción de los observadores
            bodega.suscribir(ventas);
            bodega.suscribir(entregas);
            bodega.suscribir(proveedores);

            bodega.registrarEntrada(arroz, 12);

            // El cliente solo conoce IServicioVentas; recibe el proxy, no Ventas.
            IServicioVentas servicio = new ProxyAutorizacionVendedor(ventas, rrhh);

            var vendedor = new Vendedor("V-07", "Laura Gómez",
                DateOnly.FromDateTime(DateTime.Today).AddYears(-2));
            var cliente = new Cliente("1020", "Tienda La 45", "Cra. 45 # 12-30");

            var resultadoPedido = servicio.registrarPedido(vendedor, cliente,
                new List<ItemPedido> { new ItemPedido(arroz, 8) });
            Console.WriteLine(resultadoPedido.mensaje);
            mensajePedido = resultadoPedido.mensaje;

            // Despacho: salida de stock (Command), aviso (Observer) y reposición (Strategy)
            entregas.despacharPendientes();
        }
        finally
        {
            Console.SetOut(consolaOriginal);
        }

        log.AddRange(salida.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
        var mensajeDespacho = log.FirstOrDefault(l => l.StartsWith("[Entregas]")) ?? string.Empty;

        return new DemoPatronesResultado(log, mensajePedido, mensajeDespacho);
    }
}
