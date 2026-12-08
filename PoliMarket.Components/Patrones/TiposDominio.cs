namespace PoliMarket.Components.Patrones;

// Figura 7. Tipos de dominio compartidos por los componentes de los patrones GoF.

/// <summary>Vendedor de PoliMarket; su antigüedad determina el tipo de autorización.</summary>
public record Vendedor(string codigoVendedor, string nombre, DateOnly fechaVinculacion)
{
    public long mesesDeAntiguedad()
    {
        var hoy = DateOnly.FromDateTime(DateTime.Today);
        return (hoy.Year - fechaVinculacion.Year) * 12 + (hoy.Month - fechaVinculacion.Month);
    }
}

/// <summary>Cliente al que se le registra el pedido y se le entrega.</summary>
public record Cliente(string documento, string nombre, string direccion);

/// <summary>Producto con su umbral de reorden (existencias mínimas antes de reponer).</summary>
public record Producto(string codigo, string nombre, int umbralReorden);

/// <summary>Línea de un pedido: producto y cantidad solicitada.</summary>
public record ItemPedido(Producto producto, int cantidad);

/// <summary>Oferta de un proveedor para un producto.</summary>
public record Proveedor(string nit, string razonSocial, double costoUnitario, int diasEntrega);

/// <summary>Orden que Proveedores emite para reponer un producto.</summary>
public record OrdenReposicion(Producto producto, Proveedor proveedor, int cantidad);

/// <summary>Entrega que el área de Entregas debe completar.</summary>
public record Entrega(string idPedido, Cliente cliente, List<ItemPedido> items);

/// <summary>Evento que Bodega publica cada vez que cambian las existencias de un producto.</summary>
public record EventoInventario(Producto producto, int existencias)
{
    public bool bajoUmbral() => existencias <= producto.umbralReorden;
}

/// <summary>Respuesta uniforme de las operaciones de negocio.</summary>
public record Resultado(bool exitoso, string mensaje)
{
    public static Resultado ok(string mensaje) => new(true, mensaje);
    public static Resultado rechazado(string motivo) => new(false, motivo);
}
