using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using QpiqueApi.Data;
using QpiqueApi.DTOs;
using QpiqueApi.Models;
using QpiqueApi.Services;

namespace QpiqueApi.Controllers;

/// <summary>Registro, inicio de sesión y perfil del usuario.</summary>
[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public class AuthController : ControllerBase
{
    private readonly UserManager<Usuario> _userManager;
    private readonly SignInManager<Usuario> _signInManager;
    private readonly JwtTokenService _jwtTokenService;
    private readonly ApplicationDbContext _db;
    private readonly IWebHostEnvironment _env;

    public AuthController(
        UserManager<Usuario> userManager,
        SignInManager<Usuario> signInManager,
        JwtTokenService jwtTokenService,
        ApplicationDbContext db,
        IWebHostEnvironment env)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _jwtTokenService = jwtTokenService;
        _db = db;
        _env = env;
    }

    /// <summary>Inicia sesión y devuelve un token JWT válido por 24 horas.</summary>
    /// <remarks>Guarde <c>token</c> y envíelo en las demás peticiones como <c>Authorization: Bearer {token}</c>.</remarks>
    /// <response code="200">Token y datos del usuario.</response>
    /// <response code="400">Datos de entrada inválidos.</response>
    /// <response code="401">Correo o contraseña incorrectos.</response>
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorDto), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        var email = dto.Email.Trim();
        var user = await _userManager.FindByEmailAsync(email);

        // Mensaje único para no revelar si el correo existe o no.
        if (user == null)
            return Unauthorized(new ErrorDto { Message = "Correo o contraseña incorrectos." });

        var result = await _signInManager.CheckPasswordSignInAsync(user, dto.Password, lockoutOnFailure: true);

        if (result.IsLockedOut)
        {
            // No distinguimos entre cuenta inexistente y cuenta bloqueada.
            return Unauthorized(new ErrorDto
            {
                Message = "Correo o contraseña incorrectos, o la cuenta está bloqueada temporalmente."
            });
        }

        if (!result.Succeeded)
            return Unauthorized(new ErrorDto { Message = "Correo o contraseña incorrectos." });

        return Ok(await BuildResponseAsync(user));
    }

    /// <summary>Registra un usuario nuevo con el rol <c>Cliente</c> para comprar en la tienda online.</summary>
    /// <response code="200">Token y datos del usuario creado.</response>
    /// <response code="400">El correo ya existe o los datos no son válidos.</response>
    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Register([FromBody] RegisterDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();

        if (await _userManager.FindByEmailAsync(email) != null)
            return BadRequest(new ErrorDto { Message = "Ya existe un usuario con ese correo electrónico." });

        var user = new Usuario
        {
            Nombre = dto.Nombre.Trim(),
            Apellido = dto.Apellido.Trim(),
            UserName = email,
            Email = email,
            Avatar = "/img/avatar.png"
        };

        var result = await _userManager.CreateAsync(user, dto.Password);
        if (!result.Succeeded)
            return BadRequest(new ErrorDto { Message = string.Join(". ", result.Errors.Select(e => e.Description)) });

        // Todo usuario nuevo entra como Cliente; un administrador puede asignarle otro rol.
        await _userManager.AddToRoleAsync(user, "Cliente");

        return Ok(await BuildResponseAsync(user));
    }

    /// <summary>Devuelve el usuario autenticado (a partir del token JWT).</summary>
    /// <response code="200">Datos del usuario.</response>
    /// <response code="401">Token ausente, inválido o vencido.</response>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(UsuarioDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Me()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return Unauthorized(new ErrorDto { Message = "No autorizado." });

        return Ok(await ToDtoAsync(user));
    }

    /// <summary>Actualiza nombre, apellido, teléfono y/o avatar del usuario autenticado.</summary>
    /// <remarks>Enviar como <c>multipart/form-data</c> con las partes <c>nombre</c>, <c>apellido</c>, <c>phoneNumber</c> y, opcionalmente, <c>avatar</c>.</remarks>
    /// <response code="200">Usuario actualizado.</response>
    /// <response code="400">Archivo que no es una imagen o datos inválidos.</response>
    /// <response code="401">Token ausente, inválido o vencido.</response>
    [HttpPut("profile")]
    [Authorize]
    [ProducesResponseType(typeof(UsuarioDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> UpdateProfile([FromForm] PerfilActualizarDto dto)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return Unauthorized(new ErrorDto { Message = "No autorizado." });

        user.Nombre = dto.Nombre.Trim();
        user.Apellido = dto.Apellido.Trim();

        if (dto.PhoneNumber != null && dto.PhoneNumber != await _userManager.GetPhoneNumberAsync(user))
            await _userManager.SetPhoneNumberAsync(user, dto.PhoneNumber);

        if (dto.Avatar != null && dto.Avatar.Length > 0)
        {
            var upload = await ImageStorage.SaveAsync(_env, dto.Avatar, "avatars");
            if (!upload.Success)
                return BadRequest(new ErrorDto { Message = upload.Error! });

            ImageStorage.Delete(_env, user.Avatar);
            user.Avatar = upload.RelativeUrl!;
        }

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
            return BadRequest(new ErrorDto { Message = string.Join(". ", result.Errors.Select(e => e.Description)) });

        return Ok(await ToDtoAsync(user));
    }

    /// <summary>Renueva el access token usando un refresh token válido.</summary>
    /// <response code="200">Nuevo token y refresh token rotado.</response>
    /// <response code="400">Solicitud inválida.</response>
    /// <response code="401">Refresh token inválido, vencido o revocado.</response>
    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorDto), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequestDto dto)
    {
        var hash = JwtTokenService.HashToken(dto.RefreshToken);
        var stored = await _db.RefreshTokens
            .Include(r => r.Usuario)
            .FirstOrDefaultAsync(r => r.TokenHash == hash);

        if (stored == null)
            return Unauthorized(new ErrorDto { Message = "Sesión inválida o vencida. Iniciá sesión nuevamente." });

        if (!stored.IsActive)
        {
            // Si se reutiliza un token ya rotado/revocado, asumimos que pudo ser
            // robado y cerramos todas las sesiones activas de ese usuario.
            if (stored.ReplacedByTokenHash != null)
            {
                var activos = await _db.RefreshTokens
                    .Where(r => r.UsuarioId == stored.UsuarioId && r.RevokedAt == null)
                    .ToListAsync();

                foreach (var token in activos)
                    token.RevokedAt = DateTime.UtcNow;

                if (activos.Count > 0)
                    await _db.SaveChangesAsync();
            }

            return Unauthorized(new ErrorDto { Message = "Sesión inválida o vencida. Iniciá sesión nuevamente." });
        }

        return Ok(await BuildResponseAsync(stored.Usuario, stored.TokenHash));
    }

    /// <summary>Revoca un refresh token (logout).</summary>
    /// <response code="200">Sesión cerrada.</response>
    [HttpPost("logout")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(MensajeDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Logout([FromBody] RevokeTokenRequestDto dto)
    {
        var hash = JwtTokenService.HashToken(dto.RefreshToken);
        var stored = await _db.RefreshTokens.FirstOrDefaultAsync(r => r.TokenHash == hash);
        if (stored != null && stored.RevokedAt == null)
        {
            stored.RevokedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }

        return Ok(new MensajeDto { Message = "Sesión cerrada correctamente." });
    }

    /// <summary>Cambia la contraseña del usuario autenticado.</summary>
    /// <response code="200">Contraseña actualizada.</response>
    /// <response code="400">Contraseña actual incorrecta o nueva contraseña inválida.</response>
    /// <response code="401">Token ausente, inválido o vencido.</response>
    [HttpPost("change-password")]
    [Authorize]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(MensajeDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto dto)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return Unauthorized(new ErrorDto { Message = "No autorizado." });

        var result = await _userManager.ChangePasswordAsync(user, dto.CurrentPassword, dto.NewPassword);
        if (!result.Succeeded)
            return BadRequest(new ErrorDto { Message = string.Join(". ", result.Errors.Select(e => e.Description)) });

        var tokens = await _db.RefreshTokens
            .Where(r => r.UsuarioId == user.Id && r.RevokedAt == null)
            .ToListAsync();
        foreach (var t in tokens) t.RevokedAt = DateTime.UtcNow;
        if (tokens.Count > 0) await _db.SaveChangesAsync();

        return Ok(new MensajeDto { Message = "Contraseña actualizada correctamente." });
    }

    private async Task<AuthResponse> BuildResponseAsync(Usuario user, string? replaceTokenHash = null)
    {
        var (token, expiration) = await _jwtTokenService.GenerateAccessTokenAsync(user);
        var (refreshToken, refreshHash, refreshExpiration) = _jwtTokenService.GenerateRefreshToken();

        if (!string.IsNullOrEmpty(replaceTokenHash))
        {
            var oldToken = await _db.RefreshTokens.FirstOrDefaultAsync(r => r.TokenHash == replaceTokenHash && r.UsuarioId == user.Id);
            if (oldToken != null)
            {
                oldToken.RevokedAt = DateTime.UtcNow;
                oldToken.ReplacedByTokenHash = refreshHash;
            }
        }

        _db.RefreshTokens.Add(new RefreshToken
        {
            UsuarioId = user.Id,
            TokenHash = refreshHash,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = refreshExpiration
        });

        await _db.SaveChangesAsync();

        return new AuthResponse
        {
            Token = token,
            Expiration = expiration,
            RefreshToken = refreshToken,
            RefreshTokenExpiration = refreshExpiration,
            User = await ToDtoAsync(user)
        };
    }

    private async Task<UsuarioDto> ToDtoAsync(Usuario user)
    {
        var roles = await _userManager.GetRolesAsync(user);
        return new UsuarioDto
        {
            Id = user.Id,
            Nombre = user.Nombre,
            Apellido = user.Apellido,
            Email = user.Email ?? "",
            UserName = user.UserName ?? "",
            PhoneNumber = user.PhoneNumber,
            Avatar = string.IsNullOrEmpty(user.Avatar) ? "/img/avatar.png" : user.Avatar,
            Roles = roles.ToList()
        };
    }

}
