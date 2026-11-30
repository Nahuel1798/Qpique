using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using QpiqueApi.DTOs;
using QpiqueApi.Models;

/// <summary>Datos del usuario autenticado mediante JWT.</summary>
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class UserInfoController : ControllerBase
{
    private readonly UserManager<Usuario> _userManager;

    public UserInfoController(UserManager<Usuario> userManager)
    {
        _userManager = userManager;
    }

    /// <summary>Devuelve los roles del usuario autenticado.</summary>
    /// <response code="200">Lista de roles, por ejemplo <c>["Administrador"]</c>.</response>
    /// <response code="401">Token ausente, inválido o vencido.</response>
    [HttpGet("roles", Name = "GetRolesUsuarioActual")]
    [ProducesResponseType(typeof(List<string>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetRoles()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return Unauthorized(new ErrorDto { Message = "No autorizado." });

        var roles = await _userManager.GetRolesAsync(user);
        return Ok(roles.ToList());
    }
}
