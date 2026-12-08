namespace PoliMarket.Components.Patrones;

// Figura 8. Proxy de protección: control de acceso del vendedor.

/// <summary>Subject: contrato común que comparten el proxy y el objeto real (Ventas).</summary>
public interface IServicioVentas
{
    Resultado registrarPedido(Vendedor vend, Cliente cli, List<ItemPedido> prods);
}

/// <summary>
/// Proxy de protección. Publica la misma interfaz que Ventas y, antes de delegar, verifica
/// con Recursos Humanos que la autorización del vendedor esté vigente. Si no lo está, la
/// solicitud no llega a la lógica de negocio.
/// </summary>
public class ProxyAutorizacionVendedor : IServicioVentas
{
    private readonly Ventas real;
    private readonly RecursosHumanos rrhh;

    public ProxyAutorizacionVendedor(Ventas real, RecursosHumanos rrhh)
    {
        this.real = real;
        this.rrhh = rrhh;
    }

    public Resultado registrarPedido(Vendedor vend, Cliente cli, List<ItemPedido> prods)
    {
        IAutorizacion autorizacion = rrhh.autorizar(vend);
        if (autorizacion == null || !autorizacion.esVigente())
        {
            return Resultado.rechazado("Vendedor " + vend.codigoVendedor
                + " sin autorización vigente de Recursos Humanos");
        }
        return real.registrarPedido(vend, cli, prods); // delega en el objeto real
    }
}

// Figura 9. Facade del flujo de venta en el componente Ventas.

/// <summary>
/// Facade del flujo de venta. Expone una sola operación de alto nivel y orquesta
/// internamente a Recursos Humanos, Bodega y Entregas. Además es observador del
/// inventario (véase el patrón Observer).
/// </summary>
public class Ventas : IServicioVentas, IObservadorInventario
{
    private readonly RecursosHumanos rrhh;
    private readonly Bodega bodega;
    private readonly Entregas entregas;

    public Ventas(RecursosHumanos rrhh, Bodega bodega, Entregas entregas)
    {
        this.rrhh = rrhh;
        this.bodega = bodega;
        this.entregas = entregas;
    }

    public Resultado registrarPedido(Vendedor vend, Cliente cli, List<ItemPedido> prods)
    {
        // 1. Recursos Humanos: el alcance de la autorización debe permitir vender.
        if (rrhh.autorizar(vend).alcance() != "VENTA")
        {
            return Resultado.rechazado("La autorización solo permite consultar");
        }

        // 2. Bodega: cada producto debe tener existencias suficientes.
        foreach (var item in prods)
        {
            if (!bodega.hayDisponible(item.producto, item.cantidad))
            {
                return Resultado.rechazado("Sin stock de " + item.producto.nombre);
            }
        }

        // 3. Entregas: se programa el despacho al cliente.
        var entrega = new Entrega(Guid.NewGuid().ToString(), cli, prods);
        entregas.programar(entrega);
        return Resultado.ok("Pedido " + entrega.idPedido + " registrado");
    }

    /// <summary>Reacción como observador: el catálogo de venta refleja el nuevo stock.</summary>
    public void actualizar(EventoInventario e)
    {
        Console.WriteLine($"[Ventas] {e.producto.nombre} ahora tiene {e.existencias} unidades");
    }
}
