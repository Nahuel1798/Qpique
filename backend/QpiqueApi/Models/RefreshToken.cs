using System.ComponentModel.DataAnnotations;

namespace QpiqueApi.Models;

public class RefreshToken
{
    public int Id { get; set; }

    [Required]
    public string UsuarioId { get; set; } = null!;

    public Usuario Usuario { get; set; } = null!;

    [Required]
    public string TokenHash { get; set; } = null!;

    public DateTime ExpiresAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? RevokedAt { get; set; }

    public string? ReplacedByTokenHash { get; set; }

    public bool IsActive => RevokedAt == null && DateTime.UtcNow < ExpiresAt;
}
