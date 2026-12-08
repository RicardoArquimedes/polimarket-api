namespace PoliMarket.Components.Patrones;

// Figura 10. Observer: aviso de cambios de inventario en Bodega. Bodega es también
// el Receiver de los comandos del patrón Command (Figura 13).

/// <summary>Observer: contrato de todo interesado en los cambios de inventario.</summary>
public interface IObservadorInventario
{
    void actualizar(EventoInventario e);
}

/// <summary>
/// Subject. Bodega guarda las existencias y la lista de suscriptores, y publica un evento
/// tras cada cambio sin conocer el tipo concreto de quien lo recibe. También es el Receiver
/// de los comandos del patrón Command.
/// </summary>
public class Bodega
{
    private readonly List<IObservadorInventario> observadores = new();
    private readonly Dictionary<Producto, int> existencias = new();
    private readonly List<OrdenReposicion> ordenesPendientes = new();

    public void suscribir(IObservadorInventario o) => observadores.Add(o);
    public void cancelar(IObservadorInventario o) => observadores.Remove(o);

    public void notificar(EventoInventario e)
    {
        foreach (var o in observadores.ToList())
        {
            o.actualizar(e);
        }
    }

    public bool hayDisponible(Producto p, int cantidad) =>
        existencias.GetValueOrDefault(p, 0) >= cantidad;

    // Operaciones que cambian el estado; cada una dispara la notificación.
    public void registrarEntrada(Producto p, int cantidad)
    {
        existencias[p] = existencias.GetValueOrDefault(p) + cantidad;
        notificar(new EventoInventario(p, existencias[p]));
    }

    public void registrarSalida(Producto p, int cantidad)
    {
        if (!hayDisponible(p, cantidad))
        {
            throw new InvalidOperationException("Stock insuficiente de " + p.nombre);
        }
        existencias[p] = existencias.GetValueOrDefault(p) - cantidad;
        notificar(new EventoInventario(p, existencias[p]));
    }

    public void registrarOrdenPendiente(OrdenReposicion o) => ordenesPendientes.Add(o);
    public void retirarOrdenPendiente(OrdenReposicion o) => ordenesPendientes.Remove(o);
}
