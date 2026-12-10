using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QpiqueApi.Data;
using QpiqueApi.DTOs;
using QpiqueApi.Models;

namespace QpiqueApi.Controllers.Api;

/// <summary>ABM de clientes.</summary>
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
[Route("api/[controller]")]
[ApiController]
[Authorize(Roles = "Administrador, Empleado")]
[Produces("application/json")]
public class ClientesApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public ClientesApiController(ApplicationDbContext context)
    {
        _context = context;
    }

    /// <summary>Devuelve todos los clientes ordenados por apellido y nombre.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<ClienteDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetClientes()
    {
        var clientes = await _context.Clientes
            .OrderBy(c => c.Apellido)
            .ThenBy(c => c.Nombre)
            .Select(c => new ClienteDto
            {
                Id = c.Id,
                Nombre = c.Nombre,
                Apellido = c.Apellido,
                Telefono = c.Telefono,
                Email = c.Email
            })
            .ToListAsync();

        return Ok(clientes);
    }

    /// <summary>Devuelve clientes con paginado y búsqueda por nombre o apellido.</summary>
    /// <response code="200">Objeto con <c>total</c> y <c>clientes</c>.</response>
    [HttpGet("Paginado")]
    [ProducesResponseType(typeof(ClientePaginadoDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetClientesPaginado(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string search = "")
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _context.Clientes.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var lowered = search.Trim().ToLowerInvariant();
            if (lowered.Length > 100) lowered = lowered[..100];
            query = query.Where(c =>
                c.Nombre.ToLower().Contains(lowered) ||
                c.Apellido.ToLower().Contains(lowered));
        }

        var total = await query.CountAsync();

        var clientes = await query
            .OrderBy(c => c.Apellido)
            .ThenBy(c => c.Nombre)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new ClienteDto
            {
                Id = c.Id,
                Nombre = c.Nombre,
                Apellido = c.Apellido,
                Telefono = c.Telefono,
                Email = c.Email
            })
            .ToListAsync();

        return Ok(new ClientePaginadoDto { Total = total, Clientes = clientes });
    }

    /// <summary>Busca clientes por nombre o apellido.</summary>
    [HttpGet("Buscar")]
    [ProducesResponseType(typeof(List<ClienteDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> BuscarClientes([FromQuery] string nombre)
    {
        var filtro = nombre?.Trim().ToLowerInvariant() ?? "";
        if (filtro.Length > 100) filtro = filtro[..100];

        var clientes = await _context.Clientes
            .Where(c => c.Nombre.ToLower().Contains(filtro) || c.Apellido.ToLower().Contains(filtro))
            .OrderBy(c => c.Apellido)
            .ThenBy(c => c.Nombre)
            .Select(c => new ClienteDto
            {
                Id = c.Id,
                Nombre = c.Nombre,
                Apellido = c.Apellido,
                Telefono = c.Telefono,
                Email = c.Email
            })
            .ToListAsync();

        return Ok(clientes);
    }

    /// <summary>Devuelve un cliente por su id.</summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ClienteDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCliente(int id)
    {
        var cliente = await _context.Clientes
            .Where(c => c.Id == id)
            .Select(c => new ClienteDto
            {
                Id = c.Id,
                Nombre = c.Nombre,
                Apellido = c.Apellido,
                Telefono = c.Telefono,
                Email = c.Email
            })
            .FirstOrDefaultAsync();

        if (cliente == null)
            return NotFound(new ErrorDto { Message = "Cliente no encontrado." });

        return Ok(cliente);
    }

    /// <summary>Crea un cliente.</summary>
    /// <response code="201">Cliente creado.</response>
    /// <response code="400">Nombre o apellido vacíos.</response>
    [HttpPost]
    [ProducesResponseType(typeof(ClienteCreadoDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorDto), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> PostCliente([FromBody] ClienteDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Nombre) || string.IsNullOrWhiteSpace(dto.Apellido))
            return BadRequest(new ErrorDto { Message = "El nombre y apellido son obligatorios." });

        var cliente = new Cliente
        {
            Nombre = dto.Nombre.Trim(),
            Apellido = dto.Apellido.Trim(),
            Telefono = (dto.Telefono ?? "").Trim(),
            Email = (dto.Email ?? "").Trim()
        };

        _context.Clientes.Add(cliente);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetCliente), new { id = cliente.Id }, new ClienteCreadoDto
        {
            Id = cliente.Id,
            Nombre = cliente.Nombre,
            Apellido = cliente.Apellido,
            Email = cliente.Email
        });
    }

    /// <summary>Modifica un cliente.</summary>
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(MensajeDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> PutCliente(int id, [FromBody] ClienteDto dto)
    {
        if (id != dto.Id)
            return BadRequest(new ErrorDto { Message = "El ID del cliente no coincide." });

        if (string.IsNullOrWhiteSpace(dto.Nombre) || string.IsNullOrWhiteSpace(dto.Apellido))
            return BadRequest(new ErrorDto { Message = "El nombre y apellido son obligatorios." });

        var cliente = await _context.Clientes.FindAsync(id);
        if (cliente == null)
            return NotFound(new ErrorDto { Message = "Cliente no encontrado." });

        cliente.Nombre = dto.Nombre.Trim();
        cliente.Apellido = dto.Apellido.Trim();
        cliente.Telefono = (dto.Telefono ?? "").Trim();
        cliente.Email = (dto.Email ?? "").Trim();

        try
        {
            await _context.SaveChangesAsync();
            return Ok(new MensajeDto { Message = "Cliente actualizado correctamente." });
        }
        catch
        {
            return StatusCode(500, new ErrorDto { Message = "Error al actualizar el cliente." });
        }
    }

    /// <summary>Elimina un cliente.</summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(typeof(MensajeDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteCliente(int id)
    {
        var cliente = await _context.Clientes.FindAsync(id);
        if (cliente == null)
            return NotFound(new ErrorDto { Message = "Cliente no encontrado." });

        _context.Clientes.Remove(cliente);

        try
        {
            await _context.SaveChangesAsync();
            return Ok(new MensajeDto { Message = "Cliente eliminado correctamente." });
        }
        catch
        {
            return StatusCode(500, new ErrorDto { Message = "Error al eliminar el cliente." });
        }
    }
}
