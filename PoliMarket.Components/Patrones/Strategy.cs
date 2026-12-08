namespace PoliMarket.Components.Patrones;

// Figura 11. Strategy en la selección del proveedor (reposición).

/// <summary>Strategy: regla para escoger a qué proveedor pedir un producto.</summary>
public interface IEstrategiaReposicion
{
    Proveedor seleccionarProveedor(Producto p, List<Proveedor> ofertas);
}

/// <summary>ConcreteStrategy: el proveedor con menor costo unitario.</summary>
public class ReposicionPorMenorCosto : IEstrategiaReposicion
{
    public Proveedor seleccionarProveedor(Producto p, List<Proveedor> ofertas) =>
        ofertas.MinBy(o => o.costoUnitario) ?? throw new InvalidOperationException();
}

/// <summary>ConcreteStrategy: el proveedor que entrega en menos días.</summary>
public class ReposicionPorTiempoDeEntrega : IEstrategiaReposicion
{
    public Proveedor seleccionarProveedor(Producto p, List<Proveedor> ofertas) =>
        ofertas.MinBy(o => o.diasEntrega) ?? throw new InvalidOperationException();
}

/// <summary>Context: delega en la estrategia vigente la elección del proveedor.</summary>
public class GestorReposicion
{
    private IEstrategiaReposicion estrategia;
    private readonly Dictionary<Producto, List<Proveedor>> ofertas;

    public GestorReposicion(IEstrategiaReposicion estrategia, Dictionary<Producto, List<Proveedor>> ofertas)
    {
        this.estrategia = estrategia;
        this.ofertas = ofertas;
    }

    public OrdenReposicion reponer(Producto p, int cantidad)
    {
        var elegido = estrategia.seleccionarProveedor(p, ofertas[p]);
        return new OrdenReposicion(p, elegido, cantidad);
    }

    public void cambiarEstrategia(IEstrategiaReposicion s) => estrategia = s;
}

/// <summary>
/// Componente Proveedores. Como observador de Bodega detecta el stock bajo y encola la
/// solicitud de reposición (Command); al ejecutarse, el comando le pide la orden, y
/// Proveedores la resuelve con el GestorReposicion (Strategy).
/// </summary>
public class Proveedores : IObservadorInventario
{
    private readonly GestorReposicion gestor;
    private readonly InvocadorBodega invocador;
    private readonly Bodega bodega;

    public Proveedores(GestorReposicion gestor, InvocadorBodega invocador, Bodega bodega)
    {
        this.gestor = gestor;
        this.invocador = invocador;
        this.bodega = bodega;
    }

    public void actualizar(EventoInventario e)
    {
        if (e.bajoUmbral())
        {
            int cantidad = e.producto.umbralReorden * 2; // regla de reorden
            invocador.encolar(new SolicitarReposicionCommand(bodega, this, e.producto, cantidad));
        }
    }

    public OrdenReposicion solicitarReposicion(Producto p, int cantidad)
    {
        var orden = gestor.reponer(p, cantidad);
        Console.WriteLine($"[Proveedores] orden de {cantidad} {p.nombre} a {orden.proveedor.razonSocial}");
        return orden;
    }

    public void cancelarOrden(OrdenReposicion orden)
    {
        Console.WriteLine("[Proveedores] orden cancelada: " + orden);
    }
}

// Figura 12. Strategy en la modalidad de despacho (entregas).

/// <summary>Strategy: forma de completar una entrega y su costo.</summary>
public interface IEstrategiaEntrega
{
    Resultado ejecutarEntrega(Entrega e);
    double calcularCosto(Entrega e);
}

/// <summary>ConcreteStrategy: envío a la dirección del cliente.</summary>
public class EntregaDomicilio : IEstrategiaEntrega
{
    public Resultado ejecutarEntrega(Entrega e) => Resultado.ok("Enviado a " + e.cliente.direccion);
    public double calcularCosto(Entrega e) => 8_000 + 1_500 * e.items.Count;
}

/// <summary>ConcreteStrategy: el cliente recoge en un punto de PoliMarket.</summary>
public class EntregaEnPunto : IEstrategiaEntrega
{
    public Resultado ejecutarEntrega(Entrega e) => Resultado.ok("Disponible para recoger en punto PoliMarket");
    public double calcularCosto(Entrega e) => 0;
}

/// <summary>ConcreteStrategy: despacho el mismo día con recargo.</summary>
public class EntregaPrioritaria : IEstrategiaEntrega
{
    public Resultado ejecutarEntrega(Entrega e) => Resultado.ok("Despacho prioritario hoy a " + e.cliente.direccion);
    public double calcularCosto(Entrega e) => 2 * (8_000 + 1_500 * e.items.Count); // recargo del 100 %
}

/// <summary>
/// Context. Delega la modalidad en la estrategia vigente y, si la entrega se completa,
/// encola en Bodega el comando que registra la salida del stock.
/// </summary>
public class ProcesoDespacho
{
    private IEstrategiaEntrega estrategia;
    private readonly InvocadorBodega invocador;
    private readonly Bodega bodega;

    public ProcesoDespacho(IEstrategiaEntrega estrategia, InvocadorBodega invocador, Bodega bodega)
    {
        this.estrategia = estrategia;
        this.invocador = invocador;
        this.bodega = bodega;
    }

    public Resultado despachar(Entrega e)
    {
        var r = estrategia.ejecutarEntrega(e);
        if (r.exitoso)
        {
            foreach (var item in e.items)
            {
                invocador.encolar(new RegistrarSalidaStockCommand(bodega, item.producto, item.cantidad));
            }
            invocador.procesar();
        }
        return r;
    }

    public void cambiarEstrategia(IEstrategiaEntrega s) => estrategia = s;
}

/// <summary>Componente Entregas: recibe pedidos de Ventas y observa el inventario.</summary>
public class Entregas : IObservadorInventario
{
    private readonly List<Entrega> pendientes = new();
    private ProcesoDespacho? proceso;

    public void usarProceso(ProcesoDespacho proceso) => this.proceso = proceso;
    public void programar(Entrega e) => pendientes.Add(e);

    public void despacharPendientes()
    {
        foreach (var e in pendientes.ToList())
        {
            Console.WriteLine("[Entregas] " + proceso!.despachar(e).mensaje);
            pendientes.Remove(e);
        }
    }

    public void actualizar(EventoInventario e)
    {
        if (e.existencias == 0)
        {
            Console.WriteLine("[Entregas] " + e.producto.nombre + " agotado");
        }
    }
}
