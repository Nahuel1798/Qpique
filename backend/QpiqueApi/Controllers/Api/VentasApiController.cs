using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QpiqueApi.Data;
using QpiqueApi.DTOs;
using QpiqueApi.Models;
using System.Security.Claims;

namespace QpiqueApi.Controllers.Api
{
    /// <summary>Registro, consulta y mantención de ventas.</summary>
    // Controla que se use JWT en vez de Cookies
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Administrador, Empleado")]
    [Produces("application/json")]
    public class VentasApiController : ControllerBase
    {
        private readonly ApplicationDbContext _context; //Usa Entity para conectarse a la base de datos

        // La columna Fecha es timestamptz: Npgsql solo acepta DateTime con Kind=Utc.
        // Las fechas que vienen del frontend son días calendario de Argentina.
        private static readonly TimeZoneInfo ZonaLocal =
            TimeZoneInfo.FindSystemTimeZoneById("America/Argentina/Buenos_Aires");

        private static DateTime InicioDiaUtc(DateTime fecha)
            => TimeZoneInfo.ConvertTimeToUtc(
                DateTime.SpecifyKind(fecha.Date, DateTimeKind.Unspecified), ZonaLocal);

        private static readonly string[] MetodosPagoValidos = { "Efectivo", "MercadoPago", "Tarjeta" };

        private static string? NormalizarMetodoPago(string? metodo)
            => MetodosPagoValidos.FirstOrDefault(m =>
                string.Equals(m, metodo?.Trim(), StringComparison.OrdinalIgnoreCase));

        public VentasApiController(ApplicationDbContext context)
        {
            _context = context;
        }

        /// <summary>Lista ventas con filtros y paginado.</summary>
        /// <remarks>Las fechas se interpretan como días calendario de Argentina (America/Argentina/Buenos_Aires). Enviarlas en formato ISO 8601, por ejemplo <c>2026-11-28</c>.</remarks>
        /// <response code="200">Objeto con <c>total</c> y <c>ventas</c>.</response>
        [HttpGet("Filtradas", Name = "GetVentasFiltradas")]
        [ProducesResponseType(typeof(VentaPaginadaDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetVentasFiltradas(
            [FromQuery] string? cliente,
            [FromQuery] string? producto,
            [FromQuery] DateTime? dia,
            [FromQuery] DateTime? fechaDesde,
            [FromQuery] DateTime? fechaHasta,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 6)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 100);

            cliente = cliente?.Trim();
            if (cliente?.Length > 100) cliente = cliente[..100];
            producto = producto?.Trim();
            if (producto?.Length > 100) producto = producto[..100];

            var query = _context.Ventas
                .Include(v => v.Cliente)
                .Include(v => v.Detalles).ThenInclude(d => d.Producto)
                .AsQueryable();

            if (!string.IsNullOrEmpty(cliente))
                query = query.Where(v => v.Cliente != null && v.Cliente.Nombre.Contains(cliente));

            if (!string.IsNullOrEmpty(producto))
                query = query.Where(v => v.Detalles.Any(d => d.Producto != null && d.Producto.Nombre.Contains(producto)));

            if (dia.HasValue)
            {
                var inicioDia = InicioDiaUtc(dia.Value);
                var finDia = InicioDiaUtc(dia.Value.AddDays(1));
                query = query.Where(v => v.Fecha >= inicioDia && v.Fecha < finDia);
            }
            else
            {
                if (fechaDesde.HasValue)
                {
                    var desde = InicioDiaUtc(fechaDesde.Value);
                    query = query.Where(v => v.Fecha >= desde);
                }
                if (fechaHasta.HasValue)
                {
                    var hasta = InicioDiaUtc(fechaHasta.Value.AddDays(1)); // para incluir todo el día final
                    query = query.Where(v => v.Fecha < hasta);
                }
            }

            var total = await query.CountAsync();

            var ventas = await query
                .OrderByDescending(v => v.Fecha)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(v => new VentaResumenDto
                {
                    Id = v.Id,
                    Fecha = v.Fecha,
                    ClienteNombre = v.Cliente != null ? v.Cliente.Nombre : "",
                    Total = v.Total,
                    MetodoPago = v.MetodoPago,
                    Detalles = v.Detalles.Select(d => new DetalleVentaDto
                    {
                        ProductoId = d.ProductoId,
                        ProductoNombre = d.Producto != null ? d.Producto.Nombre : "",
                        Cantidad = d.Cantidad,
                        PrecioUnitario = d.PrecioUnitario,
                        ImagenUrl = d.Producto.ImagenUrl
                    }).ToList()
                })
                .ToListAsync();

            return Ok(new VentaPaginadaDto { Total = total, Ventas = ventas });
        }

        /// <summary>Devuelve las ganancias de hoy, de la semana y del mes en curso.</summary>
        /// <response code="200">Totales calculados en la zona horaria de Argentina.</response>
        [HttpGet("Resumen", Name = "GetResumenGanancias")]
        [Authorize(Roles = "Administrador")]
        [ProducesResponseType(typeof(ResumenGananciasDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> GetResumenGanancias()
        {
            var hoy = TimeZoneInfo.ConvertTime(DateTime.UtcNow, ZonaLocal).Date;
            var diaSemana = (int)hoy.DayOfWeek;
            var inicioSemanaLocal = hoy.AddDays(diaSemana == 0 ? -6 : 1 - diaSemana); // lunes
            var inicioMesLocal = new DateTime(hoy.Year, hoy.Month, 1);

            var inicioHoy = InicioDiaUtc(hoy);
            var finHoy = InicioDiaUtc(hoy.AddDays(1));
            var inicioSemana = InicioDiaUtc(inicioSemanaLocal);
            var finSemana = InicioDiaUtc(inicioSemanaLocal.AddDays(7));
            var inicioMes = InicioDiaUtc(inicioMesLocal);
            var finMes = InicioDiaUtc(inicioMesLocal.AddMonths(1));

            decimal totalHoy = await _context.Ventas.Where(v => v.Fecha >= inicioHoy && v.Fecha < finHoy).SumAsync(v => v.Total);
            decimal totalSemana = await _context.Ventas.Where(v => v.Fecha >= inicioSemana && v.Fecha < finSemana).SumAsync(v => v.Total);
            decimal totalMes = await _context.Ventas.Where(v => v.Fecha >= inicioMes && v.Fecha < finMes).SumAsync(v => v.Total);

            return Ok(new ResumenGananciasDto
            {
                TotalHoy = totalHoy,
                TotalSemana = totalSemana,
                TotalMes = totalMes
            });
        }

        /// <summary>Crea una venta, descuenta el stock y calcula el total desde el catálogo.</summary>
        /// <remarks>El precio unitario NO se recibe del cliente: se toma de <c>Producto.Precio</c>.</remarks>
        /// <response code="200">Venta creada con su total.</response>
        /// <response code="400">Sin productos, productos inexistentes o stock insuficiente.</response>
        [HttpPost(Name = "PostVenta")]
        [ProducesResponseType(typeof(VentaCreadaDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorDto), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> PostVenta([FromBody] VentaCrearDto dto)
        {
            if (dto.Detalles == null || !dto.Detalles.Any())
                return BadRequest(new ErrorDto { Message = "Debe enviar al menos un producto." });

            var metodoPago = NormalizarMetodoPago(dto.MetodoPago);
            if (metodoPago == null)
                return BadRequest(new ErrorDto { Message = "El método de pago debe ser Efectivo, MercadoPago o Tarjeta." });

            if (!await _context.Clientes.AnyAsync(c => c.Id == dto.ClienteId))
                return BadRequest(new ErrorDto { Message = "El cliente indicado no existe." });

            var productoIds = dto.Detalles.Select(d => d.ProductoId).Distinct().ToList();
            var productos = await _context.Productos
                .Where(p => productoIds.Contains(p.Id))
                .ToListAsync();

            if (productos.Count != productoIds.Count)
                return BadRequest(new ErrorDto { Message = "Uno o más productos no existen." });

            // Validar stock sumando cantidades repetidas del mismo producto.
            foreach (var item in dto.Detalles.GroupBy(d => d.ProductoId)
                         .Select(g => new { ProductoId = g.Key, Cantidad = g.Sum(d => d.Cantidad) }))
            {
                var producto = productos.First(p => p.Id == item.ProductoId);
                if (item.Cantidad < 1)
                    return BadRequest(new ErrorDto { Message = "La cantidad debe ser mayor a cero." });
                if (item.Cantidad > producto.Stock)
                    return BadRequest(new ErrorDto { Message = $"Stock insuficiente para el producto {producto.Nombre}." });
            }

            // Crear venta
            var venta = new Venta
            {
                ClienteId = dto.ClienteId,
                Fecha = DateTime.UtcNow,
                Total = 0,
                MetodoPago = metodoPago,
                UsuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier),
                Detalles = new List<DetalleVenta>()
            };

            foreach (var det in dto.Detalles)
            {
                var producto = productos.First(p => p.Id == det.ProductoId);

                var detalle = new DetalleVenta
                {
                    ProductoId = det.ProductoId,
                    Cantidad = det.Cantidad,
                    PrecioUnitario = producto.Precio
                };

                venta.Detalles.Add(detalle);
                venta.Total += producto.Precio * det.Cantidad;

                producto.Stock -= det.Cantidad;
            }

            _context.Ventas.Add(venta);
            await _context.SaveChangesAsync();

            return Ok(new VentaCreadaDto { Id = venta.Id, Total = venta.Total });
        }

        /// <summary>Modifica los productos de una venta, recalculando el total y ajustando el stock.</summary>
        /// <remarks>El precio unitario de cada detalle sí se recibe del cliente en este endpoint.</remarks>
        [HttpPut("{id}", Name = "PutVenta")]
        [ProducesResponseType(typeof(VentaActualizadaDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorDto), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> PutVenta(int id, [FromBody] VentaActualizarDto dto)
        {
            var venta = await _context.Ventas
                .Include(v => v.Detalles)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (venta == null)
                return NotFound(new ErrorDto { Message = "Venta no encontrada." });

            if (dto.Detalles == null || !dto.Detalles.Any())
                return BadRequest(new ErrorDto { Message = "Debe proporcionar detalles de venta." });

            var metodoPago = NormalizarMetodoPago(dto.MetodoPago);
            if (metodoPago == null)
                return BadRequest(new ErrorDto { Message = "El método de pago debe ser Efectivo, MercadoPago o Tarjeta." });

            // IDs de productos involucrados (viejos y nuevos)
            var productoIds = dto.Detalles.Select(d => d.ProductoId)
                .Union(venta.Detalles.Select(vd => vd.ProductoId))
                .Distinct()
                .ToList();

            var productos = await _context.Productos
                .Where(p => productoIds.Contains(p.Id))
                .ToListAsync();

            if (productos.Count != productoIds.Count)
                return BadRequest(new ErrorDto { Message = "Uno o más productos no existen." });

            // Revertir stock de la venta original (devolver stock viejo)
            foreach (var detViejo in venta.Detalles)
            {
                var producto = productos.FirstOrDefault(p => p.Id == detViejo.ProductoId);
                if (producto != null)
                {
                    producto.Stock += detViejo.Cantidad;
                }
            }

            // Validar stock con los nuevos valores (sumando productos repetidos).
            foreach (var item in dto.Detalles.GroupBy(d => d.ProductoId)
                         .Select(g => new { ProductoId = g.Key, Cantidad = g.Sum(d => d.Cantidad) }))
            {
                if (item.Cantidad < 1)
                    return BadRequest(new ErrorDto { Message = "La cantidad debe ser mayor a cero." });

                var producto = productos.First(p => p.Id == item.ProductoId);
                if (item.Cantidad > producto.Stock)
                    return BadRequest(new ErrorDto
                    {
                        Message = $"Stock insuficiente para el producto {producto.Nombre}. Disponible: {producto.Stock}"
                    });
            }

            // Limpiar detalles anteriores
            venta.Detalles.Clear();
            venta.Total = 0;
            venta.MetodoPago = metodoPago;

            // Agregar nuevos detalles y descontar stock
            foreach (var detNuevo in dto.Detalles)
            {
                var producto = productos.First(p => p.Id == detNuevo.ProductoId);
                producto.Stock -= detNuevo.Cantidad;

                // El precio se toma del catálogo: nunca se confía en el que envía el cliente.
                venta.Detalles.Add(new DetalleVenta
                {
                    ProductoId = detNuevo.ProductoId,
                    Cantidad = detNuevo.Cantidad,
                    PrecioUnitario = producto.Precio
                });

                venta.Total += detNuevo.Cantidad * producto.Precio;
            }

            await _context.SaveChangesAsync();

            return Ok(new VentaActualizadaDto { Total = venta.Total });
        }

        /// <summary>Elimina una venta y devuelve el stock de sus productos.</summary>
        [HttpDelete("{id}", Name = "DeleteVenta")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeleteVenta(int id)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();

            var venta = await _context.Ventas
                .Include(v => v.Detalles)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (venta == null) return NotFound(new ErrorDto { Message = "Venta no encontrada." });

            foreach (var detalle in venta.Detalles)
            {
                var producto = await _context.Productos.FindAsync(detalle.ProductoId);
                if (producto != null)
                {
                    producto.Stock += detalle.Cantidad;
                }
            }

            _context.DetallesVenta.RemoveRange(venta.Detalles);
            _context.Ventas.Remove(venta);
            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            return NoContent();
        }
    }
}
