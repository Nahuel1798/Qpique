using System.ComponentModel.DataAnnotations;

namespace QpiqueApi.DTOs;

/// <summary>Credenciales para iniciar sesión.</summary>
public class LoginDto
{
    [Required, EmailAddress, StringLength(254)]
    public string Email { get; set; } = null!;

    [Required, StringLength(128)]
    public string Password { get; set; } = null!;
}

/// <summary>Datos para registrar un usuario (siempre se crea con el rol Empleado).</summary>
public class RegisterDto
{
    [Required, StringLength(20)]
    public string Nombre { get; set; } = null!;

    [Required, StringLength(20)]
    public string Apellido { get; set; } = null!;

    [Required, EmailAddress, StringLength(254)]
    public string Email { get; set; } = null!;

    [Required, MinLength(8), MaxLength(128)]
    public string Password { get; set; } = null!;
}

/// <summary>Cambio de contraseña del usuario autenticado.</summary>
public class ChangePasswordDto
{
    [Required, StringLength(128)]
    public string CurrentPassword { get; set; } = null!;

    [Required, MinLength(8), MaxLength(128)]
    public string NewPassword { get; set; } = null!;
}

/// <summary>Token JWT y datos del usuario. Enviar el token como "Bearer {token}".</summary>
public class AuthResponse
{
    public string Token { get; set; } = null!;
    public DateTime Expiration { get; set; }
    public string RefreshToken { get; set; } = null!;
    public DateTime RefreshTokenExpiration { get; set; }
    public UsuarioDto User { get; set; } = null!;
}

/// <summary>Solicitud para renovar el access token usando un refresh token.</summary>
public class RefreshTokenRequestDto
{
    [Required, StringLength(256)]
    public string RefreshToken { get; set; } = null!;
}

/// <summary>Solicitud para revocar un refresh token (logout).</summary>
public class RevokeTokenRequestDto
{
    [Required, StringLength(256)]
    public string RefreshToken { get; set; } = null!;
}
