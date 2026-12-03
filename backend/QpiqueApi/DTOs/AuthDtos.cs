using System.ComponentModel.DataAnnotations;

namespace QpiqueApi.DTOs;

/// <summary>Credenciales para iniciar sesión.</summary>
public class LoginDto
{
    [Required, EmailAddress]
    public string Email { get; set; } = null!;

    [Required]
    public string Password { get; set; } = null!;
}

/// <summary>Datos para registrar un usuario (siempre se crea con el rol Empleado).</summary>
public class RegisterDto
{
    [Required]
    public string Nombre { get; set; } = null!;

    [Required]
    public string Apellido { get; set; } = null!;

    [Required, EmailAddress]
    public string Email { get; set; } = null!;

    [Required, MinLength(6)]
    public string Password { get; set; } = null!;
}

/// <summary>Cambio de contraseña del usuario autenticado.</summary>
public class ChangePasswordDto
{
    [Required]
    public string CurrentPassword { get; set; } = null!;

    [Required, MinLength(6)]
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
    [Required]
    public string RefreshToken { get; set; } = null!;
}

/// <summary>Solicitud para revocar un refresh token (logout).</summary>
public class RevokeTokenRequestDto
{
    [Required]
    public string RefreshToken { get; set; } = null!;
}
