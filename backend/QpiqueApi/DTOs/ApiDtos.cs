using System.ComponentModel.DataAnnotations;

namespace QpiqueApi.DTOs;

/// <summary>Respuesta de error uniforme para errores controlados de la API.</summary>
public class ErrorDto
{
    /// <summary>Mensaje legible para el usuario.</summary>
    public string Message { get; set; } = "";
}

/// <summary>Respuesta del endpoint de salud.</summary>
public class HealthDto
{
    public string Status { get; set; } = "ok";
}

/// <summary>Mensaje de confirmación devuelto por operaciones sin cuerpo de respuesta.</summary>
public class MensajeDto
{
    public string Message { get; set; } = "";
}

/// <summary>Producto devuelto por la API (nunca expone las navegaciones de EF).</summary>
public class ProductoDto
{
    public int Id { get; set; }

    [Required, StringLength(20)]
    public string Nombre { get; set; } = "";

    [StringLength(500)]
    public string? Descripcion { get; set; }

    /// <summary>Ruta relativa a la imagen (prefijarla con la URL base de la API).</summary>
    [StringLength(300)]
    public string ImagenUrl { get; set; } = "/img/sinimagen.jpg";

    [Range(0.01, 99_999_999.99)]
    public decimal Precio { get; set; }

    [Range(0, 1_000_000)]
    public int Stock { get; set; }

    public bool Estado { get; set; }
    public string CategoriaNombre { get; set; } = "";

    [Range(1, int.MaxValue)]
    public int CategoriaId { get; set; }
}

/// <summary>Lista paginada de productos.</summary>
public class ProductoPaginadoDto
{
    public int Total { get; set; }
    public List<ProductoDto> Productos { get; set; } = new();
}

/// <summary>Categoría devuelta por la API.</summary>
public class CategoriaDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string? ImagenUrl { get; set; }
    public bool Estado { get; set; }
}

/// <summary>Datos de una categoría enviados como multipart/form-data.</summary>
public class CategoriaFormDto
{
    public int Id { get; set; }

    [Required, StringLength(30)]
    public string Nombre { get; set; } = "";

    /// <summary>Archivo de imagen (parte "imagen" en POST, "Imagen" en PUT).</summary>
    public IFormFile? Imagen { get; set; }
}

/// <summary>Producto creado correctamente.</summary>
public class ProductoCreadoDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
}

/// <summary>Cliente devuelto por la API.</summary>
public class ClienteDto
{
    public int Id { get; set; }

    [Required, StringLength(30)]
    public string Nombre { get; set; } = "";

    [Required, StringLength(30)]
    public string Apellido { get; set; } = "";

    [StringLength(15)]
    public string? Telefono { get; set; }

    [StringLength(30)]
    public string? Email { get; set; }
}

/// <summary>Lista paginada de clientes.</summary>
public class ClientePaginadoDto
{
    public int Total { get; set; }
    public List<ClienteDto> Clientes { get; set; } = new();
}

/// <summary>Cliente creado correctamente.</summary>
public class ClienteCreadoDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Apellido { get; set; } = "";
    public string? Email { get; set; }
}

/// <summary>Detalle de una venta en las respuestas de consulta.</summary>
public class DetalleVentaDto
{
    public int ProductoId { get; set; }
    public string ProductoNombre { get; set; } = "";
    public int Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
    public string? ImagenUrl { get; set; }
}

/// <summary>Venta resumida con sus detalles (no incluye navegaciones de EF).</summary>
public class VentaResumenDto
{
    public int Id { get; set; }
    public DateTime Fecha { get; set; }
    public string ClienteNombre { get; set; } = "";
    public decimal Total { get; set; }
    public string MetodoPago { get; set; } = "";
    public List<DetalleVentaDto> Detalles { get; set; } = new();
}

/// <summary>Lista paginada de ventas.</summary>
public class VentaPaginadaDto
{
    public int Total { get; set; }
    public List<VentaResumenDto> Ventas { get; set; } = new();
}

/// <summary>Totales de ganancias del día, la semana y el mes en curso.</summary>
public class ResumenGananciasDto
{
    public decimal TotalHoy { get; set; }
    public decimal TotalSemana { get; set; }
    public decimal TotalMes { get; set; }
}

/// <summary>Resultado de crear una venta.</summary>
public class VentaCreadaDto
{
    public int Id { get; set; }
    public decimal Total { get; set; }
}

/// <summary>Resultado de modificar una venta.</summary>
public class VentaActualizadaDto
{
    public decimal Total { get; set; }
}

/// <summary>Producto y cantidad solicitados al crear una venta.</summary>
public class DetalleCrearDto
{
    [Range(1, int.MaxValue)]
    public int ProductoId { get; set; }

    [Range(1, int.MaxValue)]
    public int Cantidad { get; set; }
}

/// <summary>Cuerpo para crear una venta. El precio se toma del catálogo, no del cliente.</summary>
public class VentaCrearDto
{
    /// <summary>Cliente de la venta. Obligatorio para Admin/Empleado; los clientes compran para sí mismos.</summary>
    public int? ClienteId { get; set; }

    /// <summary>Método de pago: Efectivo, MercadoPago o Tarjeta.</summary>
    [Required, StringLength(30)]
    public string MetodoPago { get; set; } = "Efectivo";

    [Required]
    [MinLength(1)]
    public List<DetalleCrearDto> Detalles { get; set; } = new();
}

/// <summary>Detalle enviado al modificar una venta.</summary>
public class DetalleActualizarDto
{
    [Range(1, int.MaxValue)]
    public int ProductoId { get; set; }

    [Range(1, int.MaxValue)]
    public int Cantidad { get; set; }

    [Range(0.01, double.MaxValue)]
    public decimal PrecioUnitario { get; set; }
}

/// <summary>Cuerpo para modificar una venta.</summary>
public class VentaActualizarDto
{
    /// <summary>Método de pago: Efectivo, MercadoPago o Tarjeta.</summary>
    [Required, StringLength(30)]
    public string MetodoPago { get; set; } = "Efectivo";

    [Required]
    [MinLength(1)]
    public List<DetalleActualizarDto> Detalles { get; set; } = new();
}

/// <summary>Perfil del usuario autenticado.</summary>
public class UsuarioDto
{
    public string Id { get; set; } = "";
    public string? Nombre { get; set; }
    public string? Apellido { get; set; }
    public string Email { get; set; } = "";
    public string UserName { get; set; } = "";
    public string? PhoneNumber { get; set; }
    public string? Avatar { get; set; }
    public List<string> Roles { get; set; } = new();
}

/// <summary>Lista paginada de usuarios.</summary>
public class UsuarioPaginadoDto
{
    public int Total { get; set; }
    public List<UsuarioDto> Usuarios { get; set; } = new();
}

/// <summary>Cuerpo para actualizar un usuario y su rol.</summary>
public class UsuarioUpdateDto
{
    public string Id { get; set; } = "";

    [StringLength(20)]
    public string? Nombre { get; set; }

    [StringLength(20)]
    public string? Apellido { get; set; }

    [Required, EmailAddress, StringLength(254)]
    public string Email { get; set; } = "";

    [Required, StringLength(30)]
    public string NuevoRol { get; set; } = "";
}

/// <summary>Cuerpo para que un administrador cree un usuario con un rol.</summary>
public class UsuarioCrearDto
{
    [Required]
    public string Nombre { get; set; } = "";

    [Required]
    public string Apellido { get; set; } = "";

    [Required, EmailAddress]
    public string Email { get; set; } = "";

    [Required, MinLength(6)]
    public string Password { get; set; } = "";

    [Required]
    public string Rol { get; set; } = "Empleado";
}

/// <summary>Cuerpo para que un administrador cree un usuario con un rol.</summary>
public class UsuarioCrearDto
{
    [Required]
    public string Nombre { get; set; } = "";

    [Required]
    public string Apellido { get; set; } = "";

    public string? PhoneNumber { get; set; }

    public IFormFile? Avatar { get; set; }
}

/// <summary>Resultado de cambiar el avatar de un usuario.</summary>
public class AvatarDto
{
    public string Message { get; set; } = "";
    public string? AvatarUrl { get; set; }
}
