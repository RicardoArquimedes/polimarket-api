namespace PoliMarket.Components.Patrones;

// Figura 13. Command: operaciones sensibles sobre el stock en Bodega.

/// <summary>Command: toda operación sensible sobre el stock se ejecuta y se revierte igual.</summary>
public interface IComando
{
    void ejecutar();
    void deshacer();
}

/// <summary>ConcreteCommand: salida de stock cuando Entregas despacha un pedido.</summary>
public class RegistrarSalidaStockCommand : IComando
{
    private readonly Bodega receptor;
    private readonly Producto producto;
    private readonly int cantidad;

    public RegistrarSalidaStockCommand(Bodega receptor, Producto producto, int cantidad)
    {
        this.receptor = receptor;
        this.producto = producto;
        this.cantidad = cantidad;
    }

    public void ejecutar() => receptor.registrarSalida(producto, cantidad);

    /// <summary>Compensación: devuelve al stock lo que había salido.</summary>
    public void deshacer() => receptor.registrarEntrada(producto, cantidad);
}

/// <summary>ConcreteCommand: solicitud de reposición a Proveedores.</summary>
public class SolicitarReposicionCommand : IComando
{
    private readonly Bodega receptor;
    private readonly Proveedores proveedor;
    private readonly Producto producto;
    private readonly int cantidad;
    private OrdenReposicion? orden; // se conserva para poder deshacer

    public SolicitarReposicionCommand(Bodega receptor, Proveedores proveedor, Producto producto, int cantidad)
    {
        this.receptor = receptor;
        this.proveedor = proveedor;
        this.producto = producto;
        this.cantidad = cantidad;
    }

    public void ejecutar()
    {
        orden = proveedor.solicitarReposicion(producto, cantidad);
        receptor.registrarOrdenPendiente(orden);
    }

    public void deshacer()
    {
        if (orden != null)
        {
            proveedor.cancelarOrden(orden);
            receptor.retirarOrdenPendiente(orden);
        }
    }
}

/// <summary>
/// Invoker. Encola los comandos, los ejecuta, los reintenta si fallan y guarda el historial
/// de lo ejecutado para auditoría y reversión.
/// </summary>
public class InvocadorBodega
{
    private const int MAX_INTENTOS = 3;
    private readonly Queue<IComando> cola = new();
    private readonly List<IComando> historial = new();
    private readonly Dictionary<IComando, int> intentos = new();

    public void encolar(IComando c) => cola.Enqueue(c);

    public void procesar()
    {
        while (cola.TryDequeue(out var c))
        {
            try
            {
                c.ejecutar();
                historial.Add(c);
                intentos.Remove(c);
            }
            catch (Exception)
            {
                reintentar(c);
            }
        }
    }

    public void reintentar(IComando c)
    {
        int n = intentos.GetValueOrDefault(c) + 1;
        intentos[c] = n;
        if (n < MAX_INTENTOS)
        {
            cola.Enqueue(c);
        }
        else
        {
            Console.WriteLine("[Bodega] comando descartado tras " + n + " intentos: " + c.GetType().Name);
            intentos.Remove(c);
        }
    }

    /// <summary>Revierte el último comando ejecutado con éxito.</summary>
    public void deshacerUltimo()
    {
        if (historial.Count > 0)
        {
            var ultimo = historial[^1];
            historial.RemoveAt(historial.Count - 1);
            ultimo.deshacer();
        }
    }
}
