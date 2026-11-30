using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QpiqueApi.Data;
using QpiqueApi.DTOs;
using QpiqueApi.Models;

namespace QpiqueApi.Controllers.Api;

/// <summary>ABM de categorías (solo administradores).</summary>
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
[Route("api/[controller]")]
[ApiController]
[Authorize(Roles = "Administrador")]
[Produces("application/json")]
public class CategoriasApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IWebHostEnvironment _env;

    public CategoriasApiController(ApplicationDbContext context, IWebHostEnvironment env)
    {
        _context = context;
        _env = env;
    }

    /// <summary>Devuelve todas las categorías.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<CategoriaDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<CategoriaDto>>> GetCategorias()
    {
        return await _context.Categorias
            .Select(c => new CategoriaDto
            {
                Id = c.Id,
                Nombre = c.Nombre,
                ImagenUrl = c.ImagenUrl,
                Estado = c.Estado
            })
            .ToListAsync();
    }

    /// <summary>Devuelve una categoría por su id.</summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(CategoriaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCategoria(int id)
    {
        var categoria = await _context.Categorias
            .Where(c => c.Id == id)
            .Select(c => new CategoriaDto
            {
                Id = c.Id,
                Nombre = c.Nombre,
                ImagenUrl = c.ImagenUrl,
                Estado = c.Estado
            })
            .FirstOrDefaultAsync();

        if (categoria == null)
            return NotFound(new ErrorDto { Message = "Categoría no encontrada." });

        return Ok(categoria);
    }

    /// <summary>Crea una categoría enviando los datos como multipart/form-data.</summary>
    /// <remarks>Partes: <c>Nombre</c> y opcionalmente <c>Imagen</c>.</remarks>
    /// <response code="201">Categoría creada.</response>
    /// <response code="400">Datos inválidos o archivo que no es una imagen.</response>
    [HttpPost]
    [ProducesResponseType(typeof(CategoriaDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorDto), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> PostCategoria([FromForm] CategoriaFormDto form)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var categoria = new Categoria { Nombre = form.Nombre, Estado = false };

        if (form.Imagen != null && form.Imagen.Length > 0)
        {
            if (!form.Imagen.ContentType.StartsWith("image/"))
                return BadRequest(new ErrorDto { Message = "El archivo debe ser una imagen válida." });

            categoria.ImagenUrl = await GuardarImagen(form.Imagen);
        }

        _context.Categorias.Add(categoria);
        await _context.SaveChangesAsync();

        var dto = new CategoriaDto
        {
            Id = categoria.Id,
            Nombre = categoria.Nombre,
            ImagenUrl = categoria.ImagenUrl,
            Estado = categoria.Estado
        };

        return CreatedAtAction(nameof(GetCategoria), new { id = categoria.Id }, dto);
    }

    /// <summary>Modifica una categoría. El archivo de imagen es opcional.</summary>
    /// <remarks>Partes: <c>Id</c>, <c>Nombre</c> y opcionalmente <c>Imagen</c>.</remarks>
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(CategoriaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> PutCategoria(int id, [FromForm] CategoriaFormDto form)
    {
        if (id != form.Id)
            return BadRequest(new ErrorDto { Message = "El ID no coincide." });

        var categoria = await _context.Categorias.FindAsync(id);
        if (categoria == null)
            return NotFound(new ErrorDto { Message = "Categoría no encontrada." });

        categoria.Nombre = form.Nombre;

        if (form.Imagen != null && form.Imagen.Length > 0)
        {
            if (!form.Imagen.ContentType.StartsWith("image/"))
                return BadRequest(new ErrorDto { Message = "El archivo debe ser una imagen válida." });

            BorrarImagen(categoria.ImagenUrl);
            categoria.ImagenUrl = await GuardarImagen(form.Imagen);
        }

        await _context.SaveChangesAsync();

        return Ok(new CategoriaDto
        {
            Id = categoria.Id,
            Nombre = categoria.Nombre,
            ImagenUrl = categoria.ImagenUrl,
            Estado = categoria.Estado
        });
    }

    /// <summary>Elimina una categoría (borrado lógico).</summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteCategoria(int id)
    {
        var categoria = await _context.Categorias.FindAsync(id);
        if (categoria == null)
            return NotFound(new ErrorDto { Message = "Categoría no encontrada." });

        BorrarImagen(categoria.ImagenUrl);

        categoria.Estado = true;
        _context.Categorias.Update(categoria);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    private async Task<string> GuardarImagen(IFormFile imagen)
    {
        var fileName = $"{Guid.NewGuid()}{Path.GetExtension(imagen.FileName)}";
        var folderPath = Path.Combine(_env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot"),
            "img", "categorias");
        Directory.CreateDirectory(folderPath);

        using var stream = new FileStream(Path.Combine(folderPath, fileName), FileMode.Create);
        await imagen.CopyToAsync(stream);

        return $"/img/categorias/{fileName}";
    }

    private void BorrarImagen(string? imagenUrl)
    {
        if (string.IsNullOrEmpty(imagenUrl))
            return;

        var rutaImagen = Path.Combine(
            _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot"),
            imagenUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));

        if (System.IO.File.Exists(rutaImagen))
            System.IO.File.Delete(rutaImagen);
    }
}
