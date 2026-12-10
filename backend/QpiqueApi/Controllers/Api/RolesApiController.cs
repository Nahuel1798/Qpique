using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QpiqueApi.DTOs;
using QpiqueApi.Models;
using QpiqueApi.Services;

namespace QpiqueApi.Controllers.Api;

/// <summary>Administración de usuarios y roles (solo administradores, con JWT).</summary>
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
[Route("api/[controller]")]
[ApiController]
[Authorize(Roles = "Administrador")]
[Produces("application/json")]
public class RolesApiController : ControllerBase
{
    private static readonly string[] RolesPermitidos = { "Administrador", "Empleado" };

    private readonly UserManager<Usuario> _userManager;
    private readonly IWebHostEnvironment _env;

    public RolesApiController(UserManager<Usuario> userManager, IWebHostEnvironment env)
    {
        _userManager = userManager;
        _env = env;
    }

    /// <summary>Roles disponibles para los formularios.</summary>
    [HttpGet("roles", Name = "GetRolesDisponibles")]
    [ProducesResponseType(typeof(List<string>), StatusCodes.Status200OK)]
    public IActionResult GetRoles() => Ok(new[] { "Administrador", "Empleado", "Cliente" });

    /// <summary>Crea un usuario con el rol indicado (solo Administrador).</summary>
    [HttpPost]
    [ProducesResponseType(typeof(UsuarioDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorDto), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateUser([FromBody] UsuarioCrearDto dto)
    {
        var rolesPermitidos = new[] { "Administrador", "Empleado", "Cliente" };
        if (!rolesPermitidos.Contains(dto.Rol))
            return BadRequest(new ErrorDto { Message = "El rol seleccionado no es válido." });

        if (await _userManager.FindByEmailAsync(dto.Email) != null)
            return BadRequest(new ErrorDto { Message = "Ya existe un usuario con ese correo electrónico." });

        var user = new Usuario
        {
            Nombre = dto.Nombre.Trim(),
            Apellido = dto.Apellido.Trim(),
            UserName = dto.Email.Trim(),
            Email = dto.Email.Trim(),
            Avatar = "/img/avatar.png"
        };

        var result = await _userManager.CreateAsync(user, dto.Password);
        if (!result.Succeeded)
            return BadRequest(new ErrorDto { Message = string.Join(". ", result.Errors.Select(e => e.Description)) });

        var roleResult = await _userManager.AddToRoleAsync(user, dto.Rol);
        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            return BadRequest(new ErrorDto { Message = string.Join(". ", roleResult.Errors.Select(e => e.Description)) });
        }

        var creado = await ToDtoAsync(user);
        return CreatedAtAction(nameof(GetUser), new { id = user.Id }, creado);
    }

    /// <summary>Devuelve todos los usuarios, con búsqueda opcional por nombre o apellido.</summary>
    [HttpGet(Name = "GetUsuarios")]
    [ProducesResponseType(typeof(List<UsuarioDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<UsuarioDto>>> GetUsers([FromQuery] string? searchString = null)
    {
        var query = _userManager.Users.AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchString))
        {
            var lowerSearch = searchString.Trim().ToLowerInvariant();
            if (lowerSearch.Length > 100) lowerSearch = lowerSearch[..100];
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
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _userManager.Users.AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchString))
        {
            var lowerSearch = searchString.Trim().ToLowerInvariant();
            if (lowerSearch.Length > 100) lowerSearch = lowerSearch[..100];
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

        if (!RolesPermitidos.Contains(dto.NuevoRol))
            return BadRequest(new ErrorDto { Message = "El rol indicado no es válido." });

        var rolActual = (await _userManager.GetRolesAsync(usuario)).FirstOrDefault();

        // No permitir quedarse sin administradores.
        if (rolActual == "Administrador" && dto.NuevoRol != "Administrador")
        {
            var administradores = await _userManager.GetUsersInRoleAsync("Administrador");
            if (administradores.Count <= 1)
                return BadRequest(new ErrorDto { Message = "No podés quitarle el rol al último administrador." });
        }

        usuario.Nombre = string.IsNullOrWhiteSpace(dto.Nombre) ? usuario.Nombre : dto.Nombre.Trim();
        usuario.Apellido = string.IsNullOrWhiteSpace(dto.Apellido) ? usuario.Apellido : dto.Apellido.Trim();
        usuario.Email = dto.Email.Trim().ToLowerInvariant();
        usuario.UserName = usuario.Email;

        var resultUpdate = await _userManager.UpdateAsync(usuario);
        if (!resultUpdate.Succeeded)
            return BadRequest(new ErrorDto { Message = string.Join(". ", resultUpdate.Errors.Select(e => e.Description)) });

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

        var upload = await ImageStorage.SaveAsync(_env, file, "avatars");
        if (!upload.Success)
            return BadRequest(new ErrorDto { Message = upload.Error! });

        ImageStorage.Delete(_env, usuario.Avatar);
        usuario.Avatar = upload.RelativeUrl!;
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
