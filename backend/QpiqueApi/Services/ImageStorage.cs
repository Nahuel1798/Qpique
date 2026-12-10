namespace QpiqueApi.Services;

/// <summary>
/// Guarda imágenes subidas por los usuarios de forma segura.
/// Valida tamaño, extensión, tipo MIME y firma binaria (magic bytes) antes de
/// escribir en disco, y genera siempre un nombre aleatorio con extensión permitida.
/// </summary>
public static class ImageStorage
{
    public const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB

    private static readonly HashSet<string> AllowedExtensions =
        new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".gif", ".webp" };

    private static readonly HashSet<string> AllowedContentTypes =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "image/jpeg",
            "image/png",
            "image/gif",
            "image/webp"
        };

    public static async Task<(bool Success, string? Error, string? RelativeUrl)> SaveAsync(
        IWebHostEnvironment env,
        IFormFile? file,
        string folder)
    {
        if (file == null || file.Length == 0)
            return (false, "Debe seleccionar un archivo válido.", null);

        if (file.Length > MaxFileSizeBytes)
            return (false, "La imagen no puede superar los 5 MB.", null);

        var extension = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(extension) || !AllowedExtensions.Contains(extension))
            return (false, "Formato de imagen no permitido. Usá JPG, PNG, GIF o WEBP.", null);

        // El Content-Type lo envía el cliente y puede ser falso: solo lo usamos
        // como primera barrera. La validación real es la firma del archivo.
        if (!string.IsNullOrWhiteSpace(file.ContentType) &&
            !AllowedContentTypes.Contains(file.ContentType))
            return (false, "El archivo debe ser una imagen válida.", null);

        var header = new byte[12];
        await using (var input = file.OpenReadStream())
        {
            var read = await input.ReadAsync(header.AsMemory(0, header.Length));
            if (!SignatureMatches(header.AsSpan(0, read), extension))
                return (false, "El contenido del archivo no corresponde a una imagen válida.", null);
        }

        var root = GetWebRoot(env);
        var destination = Path.Combine(root, "img", folder);
        Directory.CreateDirectory(destination);

        var fileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var fullPath = Path.Combine(destination, fileName);

        await using var output = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await file.CopyToAsync(output);

        return (true, null, $"/img/{folder}/{fileName}");
    }

    /// <summary>Elimina una imagen solo si la ruta resuelta queda dentro de wwwroot.</summary>
    public static void Delete(IWebHostEnvironment env, string? relativeUrl)
    {
        if (string.IsNullOrWhiteSpace(relativeUrl))
            return;

        var root = Path.GetFullPath(GetWebRoot(env));
        var relative = relativeUrl.TrimStart('/', '\\').Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.GetFullPath(Path.Combine(root, relative));

        if (!fullPath.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            return;

        if (File.Exists(fullPath))
            File.Delete(fullPath);
    }

    private static string GetWebRoot(IWebHostEnvironment env)
        => env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot");

    private static bool SignatureMatches(ReadOnlySpan<byte> header, string extension)
    {
        var ext = extension.ToLowerInvariant();

        return ext switch
        {
            ".jpg" or ".jpeg" => header.Length >= 3 &&
                                 header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => header.Length >= 8 &&
                      header[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
            ".gif" => header.Length >= 6 &&
                      (header[..6].SequenceEqual("GIF87a"u8) ||
                       header[..6].SequenceEqual("GIF89a"u8)),
            ".webp" => header.Length >= 12 &&
                       header[..4].SequenceEqual("RIFF"u8) &&
                       header[8..12].SequenceEqual("WEBP"u8),
            _ => false
        };
    }
}
