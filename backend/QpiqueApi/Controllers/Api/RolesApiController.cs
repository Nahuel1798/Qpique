using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QpiqueApi.DTOs;
using QpiqueApi.Models;

namespace QpiqueApi.Controllers.Api;

/// <summary>Administración de usuarios y roles (solo administradores, con JWT).</summary>
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
[Route("api/[controller]")]
[ApiController]
[Authorize(Roles = "Administrador")]
[Produces("application/json")]
public class RolesApiController : ControllerBase
{
    private readonly UserManager<Usuario> _userManager;

    public RolesApiController(UserManager<Usuario> userManager)
    {
        _userManager = userManager;
    }

    /// <summary>Roles disponibles para los formularios.</summary>
    [HttpGet("roles", Name = "GetRolesDisponibles")]
    [ProducesResponseType(typeof(List<string>), StatusCodes.Status200OK)]
    public IActionResult GetRoles() => Ok(new[] { "Administrador", "Empleado" });

    /// <summary>Devuelve todos los usuarios, con búsqueda opcional por nombre o apellido.</summary>
    [HttpGet(Name = "GetUsuarios")]
    [ProducesResponseType(typeof(List<UsuarioDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<UsuarioDto>>> GetUsers([FromQuery] string? searchString = null)
    {
        var query = _userManager.Users.AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchString))
        {
            var lowerSearch = searchString.ToLower();
            query = query.Where(u =>
                (!string.IsNullOrEmpty(u.Nombre) && u.Nombre.ToLower().Contains(lowerSearch)) ||
                (!string.IsNullOrEmpty(u.Apellido) && u.Apellido.ToLower().Contains(lowerSearch))
            );
        }

        var usuarios = await query.ToListAsync();
        var resultado = new List<UsuarioDto>();

        foreach (var usuario in usuarios)
            resultado.Add(await ToDtoAsync(usuario));

        return Ok(resultado);
    }

    /// <summary>Devuelve un usuario por su id.</summary>
    [HttpGet("{id}", Name = "GetUsuarioPorId")]
    [ProducesResponseType(typeof(UsuarioDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetUser(string id)
    {
        if (string.IsNullOrEmpty(id))
            return BadRequest(new ErrorDto { Message = "Id requerido." });

        var usuario = await _userManager.FindByIdAsync(id);
        if (usuario == null)
            return NotFound(new ErrorDto { Message = "Usuario no encontrado." });

        return Ok(await ToDtoAsync(usuario));
    }

    /// <summary>Devuelve usuarios con paginado y búsqueda.</summary>
    /// <response code="200">Objeto con <c>total</c> y <c>usuarios</c>.</response>
    [HttpGet("Usuarios", Name = "GetUsuariosPaginados")]
    [ProducesResponseType(typeof(UsuarioPaginadoDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUsuariosPaginados(
        [FromQuery] string? searchString = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        var query = _userManager.Users.AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchString))
        {
            var lowerSearch = searchString.ToLower();
            query = query.Where(u =>
                (!string.IsNullOrEmpty(u.Nombre) && u.Nombre.ToLower().Contains(lowerSearch)) ||
                (!string.IsNullOrEmpty(u.Apellido) && u.Apellido.ToLower().Contains(lowerSearch))
            );
        }

        var total = await query.CountAsync();

        var usuarios = await query
            .OrderBy(u => u.Nombre)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var resultado = new List<UsuarioDto>();
        foreach (var usuario in usuarios)
            resultado.Add(await ToDtoAsync(usuario));

        return Ok(new UsuarioPaginadoDto { Total = total, Usuarios = resultado });
    }

    /// <summary>Modifica los datos y el rol de un usuario.</summary>
    [HttpPut("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateUser(string id, [FromBody] UsuarioUpdateDto dto)
    {
        if (id != dto.Id)
            return BadRequest(new ErrorDto { Message = "El id no coincide." });

        var usuario = await _userManager.FindByIdAsync(id);
        if (usuario == null)
            return NotFound(new ErrorDto { Message = "Usuario no encontrado." });

        usuario.Nombre = dto.Nombre ?? usuario.Nombre;
        usuario.Apellido = dto.Apellido ?? usuario.Apellido;
        usuario.Email = dto.Email;
        usuario.UserName = dto.Email;

        var resultUpdate = await _userManager.UpdateAsync(usuario);
        if (!resultUpdate.Succeeded)
            return BadRequest(new ErrorDto { Message = string.Join(". ", resultUpdate.Errors.Select(e => e.Description)) });

        var rolActual = (await _userManager.GetRolesAsync(usuario)).FirstOrDefault();

        if (rolActual != dto.NuevoRol)
        {
            if (!string.IsNullOrEmpty(rolActual))
            {
                var removeResult = await _userManager.RemoveFromRoleAsync(usuario, rolActual);
                if (!removeResult.Succeeded)
                    return BadRequest(new ErrorDto { Message = "Error removiendo rol anterior." });
            }

            var addResult = await _userManager.AddToRoleAsync(usuario, dto.NuevoRol);
            if (!addResult.Succeeded)
                return BadRequest(new ErrorDto { Message = "Error agregando nuevo rol." });
        }

        return NoContent();
    }

    /// <summary>Elimina un usuario. No permite borrarse a sí mismo ni al último administrador.</summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteUser(string id)
    {
        if (string.IsNullOrEmpty(id))
            return BadRequest(new ErrorDto { Message = "Id requerido." });

        var usuario = await _userManager.FindByIdAsync(id);
        if (usuario == null)
            return NotFound(new ErrorDto { Message = "Usuario no encontrado." });

        if (usuario.Id == _userManager.GetUserId(User))
            return BadRequest(new ErrorDto { Message = "No podés eliminar tu propio usuario." });

        var administradores = await _userManager.GetUsersInRoleAsync("Administrador");
        if (administradores.Count == 1 && administradores[0].Id == usuario.Id)
            return BadRequest(new ErrorDto { Message = "No podés eliminar al último administrador." });

        var result = await _userManager.DeleteAsync(usuario);
        if (!result.Succeeded)
            return BadRequest(new ErrorDto { Message = string.Join(". ", result.Errors.Select(e => e.Description)) });

        return NoContent();
    }

    /// <summary>Cambia el avatar de un usuario. Enviar el archivo como multipart/form-data en la parte <c>file</c>.</summary>
    [HttpPost("{id}/avatar")]
    [ProducesResponseType(typeof(AvatarDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChangeAvatar(string id, IFormFile? file)
    {
        var usuario = await _userManager.FindByIdAsync(id);
        if (usuario == null)
            return NotFound(new ErrorDto { Message = "Usuario no encontrado." });

        if (file == null || file.Length == 0)
            return BadRequest(new ErrorDto { Message = "Debe seleccionar un archivo válido." });

        if (!file.ContentType.StartsWith("image/"))
            return BadRequest(new ErrorDto { Message = "El archivo debe ser una imagen válida." });

        var carpeta = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "img", "avatars");
        Directory.CreateDirectory(carpeta);

        var nombreArchivo = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
        using var stream = new FileStream(Path.Combine(carpeta, nombreArchivo), FileMode.Create);
        await file.CopyToAsync(stream);

        usuario.Avatar = "/img/avatars/" + nombreArchivo;
        await _userManager.UpdateAsync(usuario);

        return Ok(new AvatarDto
        {
            Message = "Avatar actualizado correctamente.",
            AvatarUrl = usuario.Avatar
        });
    }

    private async Task<UsuarioDto> ToDtoAsync(Usuario usuario)
    {
        var roles = await _userManager.GetRolesAsync(usuario);
        return new UsuarioDto
        {
            Id = usuario.Id,
            Nombre = usuario.Nombre,
            Apellido = usuario.Apellido,
            Email = usuario.Email ?? "",
            UserName = usuario.UserName ?? "",
            PhoneNumber = usuario.PhoneNumber,
            Avatar = usuario.Avatar,
            Roles = roles.ToList()
        };
    }
}
