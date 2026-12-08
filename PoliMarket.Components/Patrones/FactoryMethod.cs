namespace PoliMarket.Components.Patrones;

// Figura 14. Factory Method: emisión de autorizaciones en Recursos Humanos.

/// <summary>Product: lo único que Recursos Humanos y el proxy conocen de una autorización.</summary>
public interface IAutorizacion
{
    bool esVigente();
    string alcance(); // "VENTA" o "CONSULTA"
}

/// <summary>ConcreteProduct: vendedor con antigüedad; sin vencimiento y alcance de venta.</summary>
public class AutorizacionEstandar : IAutorizacion
{
    public bool esVigente() => true;
    public string alcance() => "VENTA";
}

/// <summary>ConcreteProduct: vendedor nuevo; vence a los 30 días y solo permite consultar.</summary>
public class AutorizacionTemporal : IAutorizacion
{
    private readonly DateOnly vence = DateOnly.FromDateTime(DateTime.Today).AddDays(30);

    public bool esVigente() => DateOnly.FromDateTime(DateTime.Today) <= vence;
    public string alcance() => "CONSULTA";
}

/// <summary>
/// Creator. Declara el método fábrica y define el algoritmo común de autorización;
/// las subclases deciden qué producto concreto se instancia.
/// </summary>
public abstract class FabricaAutorizacion
{
    /// <summary>Método fábrica (Factory Method).</summary>
    protected abstract IAutorizacion crearAutorizacion();

    /// <summary>Operación que usa el producto sin conocer su clase concreta.</summary>
    public IAutorizacion autorizar(Vendedor v)
    {
        var autorizacion = crearAutorizacion();
        Console.WriteLine($"[RRHH] {v.codigoVendedor} autorizado con alcance {autorizacion.alcance()}");
        return autorizacion;
    }
}

/// <summary>ConcreteCreator para vendedores con antigüedad.</summary>
public class FabricaAutorizacionEstandar : FabricaAutorizacion
{
    protected override IAutorizacion crearAutorizacion() => new AutorizacionEstandar();
}

/// <summary>ConcreteCreator para vendedores recién vinculados.</summary>
public class FabricaAutorizacionTemporal : FabricaAutorizacion
{
    protected override IAutorizacion crearAutorizacion() => new AutorizacionTemporal();
}

/// <summary>
/// Componente Recursos Humanos. Es el único lugar que elige la fábrica según el perfil
/// del vendedor; el resto del sistema solo recibe IAutorizacion.
/// </summary>
public class RecursosHumanos
{
    private const int MESES_PARA_ESTANDAR = 6;
    private readonly FabricaAutorizacion estandar = new FabricaAutorizacionEstandar();
    private readonly FabricaAutorizacion temporal = new FabricaAutorizacionTemporal();

    public IAutorizacion autorizar(Vendedor v)
    {
        var fabrica = v.mesesDeAntiguedad() >= MESES_PARA_ESTANDAR ? estandar : temporal;
        return fabrica.autorizar(v);
    }
}
