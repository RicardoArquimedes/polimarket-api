# PoliMarket - Backend por Componentes (C# / .NET 8)

Implementación de la capa de dominio, componentes de negocio (patrón Fachada) y API REST para el caso de estudio **PoliMarket**, junto con una segunda capa que aplica seis patrones de diseño GoF (Proxy, Facade, Observer, Strategy, Command y Factory Method) sobre ese mismo caso.

PoliMarket opera con cinco áreas de negocio que mantenían sistemas separados: Recursos Humanos, Ventas, Bodega, Proveedores y Entregas. Los vendedores requieren autorización de Recursos Humanos para operar; Ventas consulta a Bodega la disponibilidad; Bodega se comunica con Proveedores para reponer stock; y Entregas se conecta con Ventas y Bodega para despachar pedidos y registrar la salida de inventario.

## Estructura de la solución

- `PoliMarket.Domain`: entidades y enumeraciones del diagrama de clases UML original (Empleado, Vendedor, Cliente, Producto, Inventario, Bodega, Proveedor, Entrega, etc.).
- `PoliMarket.Components`: contratos (interfaces) y fachadas independientes (`RecursosHumanosFacade`, `VentasFacade`, `BodegaFacade`, `ProveedoresFacade`, `EntregasFacade`), más el módulo `Patrones/` con la implementación de los 6 patrones GoF (ver más abajo).
- `PoliMarket.Api`: exposición HTTP REST (Minimal API + Swagger) para ser consumida por los clientes externos en `PoliMarket-Clientes/` (`cliente-ventas-react`, `cliente-operaciones-python`).

## Ejecución

1. Abrir una terminal en la carpeta raíz del repositorio.
2. Ejecutar:
   ```bash
   dotnet run --project PoliMarket.Api
   ```
3. El servidor queda escuchando en `http://localhost:5000` (Swagger en `/swagger`).

## API REST (fachadas de la unidad 2)

| Área | Endpoints |
|---|---|
| Recursos Humanos | `POST /api/rrhh/autorizar/{idVendedor}`, `GET /api/rrhh/autorizado/{idVendedor}`, `GET /api/rrhh/empleado/{idEmpleado}` |
| Ventas | `GET /api/ventas/clientes`, `POST /api/ventas`, `GET /api/ventas/historial/{idCliente}`, `GET /api/ventas/por-entregar` |
| Bodega | `GET /api/bodega/productos`, `GET /api/bodega/disponibilidad/{idProducto}`, `GET /api/bodega/por-reabastecer`, `POST /api/bodega/reabastecer`, `POST /api/bodega/entrada/{idOrden}` |
| Entregas | `POST /api/entregas/programar`, `POST /api/entregas/registrar/{idEntrega}`, `GET /api/entregas/estado/{idEntrega}` |

## Patrones de diseño GoF aplicados (unidad 4)

El módulo `PoliMarket.Components/Patrones/` reproduce, con las mismas clases e interfaces de los diagramas UML del trabajo de patrones, la variante del sistema en la que cada integración entre áreas queda resuelta mediante un patrón GoF en lugar de una llamada directa entre clases.

| Patrón | Categoría | Dónde se aplica | Propósito |
|---|---|---|---|
| **Proxy** (de protección) | Estructural | `ProxyAutorizacionVendedor` frente a `Ventas` | Verifica con Recursos Humanos que el vendedor esté autorizado antes de delegar en el componente real. |
| **Facade** | Estructural | `Ventas.registrarPedido(...)` | Una sola operación de alto nivel orquesta a Recursos Humanos, Bodega y Entregas. |
| **Observer** | Comportamiento | `Bodega` (Subject) | Notifica automáticamente a Proveedores, Ventas y Entregas cuando cambia el inventario, sin conocer sus tipos concretos. |
| **Strategy** | Comportamiento | `GestorReposicion` (Proveedores) y `ProcesoDespacho` (Entregas) | Encapsula en clases intercambiables la selección del proveedor y la modalidad de despacho. |
| **Command** | Comportamiento | `InvocadorBodega` | Encapsula en objetos las operaciones sensibles sobre el stock, para encolarlas, reintentarlas y auditarlas. |
| **Factory Method** | Creacional | `FabricaAutorizacion` (Recursos Humanos) | Delega en subclases qué tipo de autorización instanciar según la antigüedad del vendedor. |

Archivos: `TiposDominio.cs` (records compartidos), `ProxyYFacade.cs`, `Observer.cs`, `Command.cs`, `Strategy.cs`, `FactoryMethod.cs` y `PoliMarketPatronesDemo.cs` (ensamblaje de todos los componentes).

### Ejemplo del flujo completo de un pedido

`PoliMarketPatronesDemo.EjecutarFlujoDePedido()` ensambla los componentes por sus interfaces y recorre, en un solo caso de prueba, los seis patrones colaborando:

1. El vendedor invoca `registrarPedido` sobre `IServicioVentas`; quien atiende es el **Proxy**, que pide a Recursos Humanos una autorización creada por la **Factory Method** correspondiente.
2. Si la autorización está vigente, el Proxy delega en `Ventas`, la **Facade**, que valida el alcance, consulta disponibilidad en Bodega y programa la entrega.
3. Al despachar, `ProcesoDespacho` aplica la **Strategy** de entrega a domicilio y encola un **Command** de salida de stock en `InvocadorBodega`.
4. Al ejecutarse el comando, Bodega reduce las existencias y publica el evento (**Observer**); Ventas registra el nuevo stock y Proveedores, al detectar que el producto quedó bajo el umbral de reorden, encola un comando de reposición que se resuelve con la **Strategy** de menor costo.

Puede verse en vivo con:

```bash
dotnet run --project PoliMarket.Api
curl http://localhost:5000/api/patrones/demo
```

Salida esperada (el arroz pasa de 12 a 4 unidades tras un pedido de 8; como el umbral es 5, se genera una orden de 10 unidades al proveedor más barato):

```json
{
  "log": [
    "[Ventas] Arroz 500 g ahora tiene 12 unidades",
    "[RRHH] V-07 autorizado con alcance VENTA",
    "[RRHH] V-07 autorizado con alcance VENTA",
    "Pedido <id> registrado",
    "[Ventas] Arroz 500 g ahora tiene 4 unidades",
    "[Proveedores] orden de 10 Arroz 500 g a Granos del Valle",
    "[Entregas] Enviado a Cra. 45 # 12-30"
  ],
  "mensajePedido": "Pedido <id> registrado",
  "mensajeDespacho": "[Entregas] Enviado a Cra. 45 # 12-30"
}
```
