using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using QpiqueApi.DTOs;
using QpiqueApi.Models;

namespace QpiqueApi.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly UserManager<Usuario> _userManager;
    private readonly SignInManager<Usuario> _signInManager;
    private readonly JwtTokenService _jwtTokenService;
    private readonly IWebHostEnvironment _env;

    public AuthController(
        UserManager<Usuario> userManager,
        SignInManager<Usuario> signInManager,
        JwtTokenService jwtTokenService,
        IWebHostEnvironment env)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _jwtTokenService = jwtTokenService;
        _env = env;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        var user = await _userManager.FindByEmailAsync(dto.Email);
        if (user == null)
            return Unauthorized(new { message = "Correo o contraseña incorrectos." });

        var result = await _signInManager.CheckPasswordSignInAsync(user, dto.Password, lockoutOnFailure: false);
        if (!result.Succeeded)
            return Unauthorized(new { message = "Correo o contraseña incorrectos." });

        return Ok(await BuildResponseAsync(user));
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] RegisterDto dto)
    {
        if (await _userManager.FindByEmailAsync(dto.Email) != null)
            return BadRequest(new { message = "Ya existe un usuario con ese correo electrónico." });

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
            return BadRequest(new { message = string.Join(". ", result.Errors.Select(e => e.Description)) });

        // Todo usuario nuevo entra como Empleado; un administrador puede cambiar el rol.
        await _userManager.AddToRoleAsync(user, "Empleado");

        return Ok(await BuildResponseAsync(user));
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return Unauthorized();

        return Ok(await ToDtoAsync(user));
    }

    [HttpPut("profile")]
    [Authorize]
    public async Task<IActionResult> UpdateProfile([FromForm] string nombre, [FromForm] string apellido,
        [FromForm] string? phoneNumber, IFormFile? avatar)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return Unauthorized();

        user.Nombre = nombre;
        user.Apellido = apellido;

        if (phoneNumber != null && phoneNumber != await _userManager.GetPhoneNumberAsync(user))
            await _userManager.SetPhoneNumberAsync(user, phoneNumber);

        if (avatar != null && avatar.Length > 0)
        {
            if (!avatar.ContentType.StartsWith("image/"))
                return BadRequest(new { message = "El archivo debe ser una imagen válida." });

            user.Avatar = await GuardarImagenAsync(avatar, "avatars");
        }

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
            return BadRequest(new { message = string.Join(". ", result.Errors.Select(e => e.Description)) });

        return Ok(await ToDtoAsync(user));
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto dto)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return Unauthorized();

        var result = await _userManager.ChangePasswordAsync(user, dto.CurrentPassword, dto.NewPassword);
        if (!result.Succeeded)
            return BadRequest(new { message = string.Join(". ", result.Errors.Select(e => e.Description)) });

        return Ok(new { message = "Contraseña actualizada correctamente." });
    }

    private async Task<AuthResponse> BuildResponseAsync(Usuario user)
    {
        var expiration = DateTime.UtcNow.AddDays(1);
        return new AuthResponse
        {
            Token = await _jwtTokenService.GenerateTokenAsync(user),
            Expiration = expiration,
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

    private async Task<string> GuardarImagenAsync(IFormFile imagen, string carpeta)
    {
        var rutaCarpeta = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
        var destino = Path.Combine(rutaCarpeta, "img", carpeta);
        Directory.CreateDirectory(destino);

        var nombreArchivo = $"{Guid.NewGuid()}{Path.GetExtension(imagen.FileName)}";
        using var stream = new FileStream(Path.Combine(destino, nombreArchivo), FileMode.Create);
        await imagen.CopyToAsync(stream);

        return $"/img/{carpeta}/{nombreArchivo}";
    }
}
