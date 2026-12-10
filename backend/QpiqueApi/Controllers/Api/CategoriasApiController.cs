using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QpiqueApi.Data;
using QpiqueApi.DTOs;
using QpiqueApi.Models;
using QpiqueApi.Services;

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
            var upload = await ImageStorage.SaveAsync(_env, form.Imagen, "categorias");
            if (!upload.Success)
                return BadRequest(new ErrorDto { Message = upload.Error! });

            categoria.ImagenUrl = upload.RelativeUrl!;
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
            var upload = await ImageStorage.SaveAsync(_env, form.Imagen, "categorias");
            if (!upload.Success)
                return BadRequest(new ErrorDto { Message = upload.Error! });

            ImageStorage.Delete(_env, categoria.ImagenUrl);
            categoria.ImagenUrl = upload.RelativeUrl!;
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

        ImageStorage.Delete(_env, categoria.ImagenUrl);

        categoria.Estado = true;
        _context.Categorias.Update(categoria);
        await _context.SaveChangesAsync();

        return NoContent();
    }

}
