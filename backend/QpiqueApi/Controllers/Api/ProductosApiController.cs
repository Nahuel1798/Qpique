using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QpiqueApi.Data;
using QpiqueApi.DTOs;
using QpiqueApi.Models;

namespace QpiqueApi.Controllers.Api;

/// <summary>Catálogo de productos y categorías.</summary>
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
[Route("api/[controller]")]
[ApiController]
[Produces("application/json")]
public class ProductosApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public ProductosApiController(ApplicationDbContext context)
    {
        _context = context;
    }

    /// <summary>Lista productos activos con filtros y paginado. Endpoint público.</summary>
    /// <param name="categoriaId">Filtra por categoría.</param>
    /// <param name="nombre">Búsqueda parcial por nombre.</param>
    /// <param name="page">Página (empieza en 1).</param>
    /// <param name="pageSize">Cantidad de elementos por página.</param>
    /// <response code="200">Objeto con <c>total</c> y <c>productos</c>.</response>
    [AllowAnonymous]
    [HttpGet("Filtrados")]
    [ProducesResponseType(typeof(ProductoPaginadoDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetFiltrados(
        [FromQuery] int? categoriaId,
        [FromQuery] string? nombre,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 6)
    {
        var query = _context.Productos
            .Include(p => p.Categoria)
            .Where(p => !p.Estado) // Filtro borrado lógico
            .AsQueryable();

        if (categoriaId.HasValue)
            query = query.Where(p => p.CategoriaId == categoriaId.Value);

        if (!string.IsNullOrWhiteSpace(nombre))
            query = query.Where(p => EF.Functions.Like(p.Nombre.ToLower(), $"%{nombre.ToLower()}%"));

        var total = await query.CountAsync();

        var productos = await query
            .OrderBy(p => p.Nombre)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new ProductoDto
            {
                Id = p.Id,
                Nombre = p.Nombre,
                Descripcion = p.Descripcion,
                ImagenUrl = string.IsNullOrEmpty(p.ImagenUrl) ? "/img/sinimagen.jpg" : p.ImagenUrl,
                Precio = p.Precio,
                Stock = p.Stock,
                CategoriaNombre = p.Categoria != null ? p.Categoria.Nombre : "",
                CategoriaId = p.CategoriaId
            })
            .ToListAsync();

        return Ok(new ProductoPaginadoDto { Total = total, Productos = productos });
    }

    /// <summary>Devuelve todas las categorías. Endpoint público.</summary>
    [AllowAnonymous]
    [HttpGet("Categorias")]
    [ProducesResponseType(typeof(List<CategoriaDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCategorias()
    {
        var categorias = await _context.Categorias
            .Select(c => new CategoriaDto
            {
                Id = c.Id,
                Nombre = c.Nombre,
                ImagenUrl = c.ImagenUrl,
                Estado = c.Estado
            })
            .ToListAsync();

        return Ok(categorias);
    }

    /// <summary>Devuelve los productos correspondientes a una lista de ids separados por coma.</summary>
    /// <param name="ids">Ejemplo: <c>1,2,3</c>.</param>
    /// <response code="200">Lista de productos activos.</response>
    /// <response code="400">La lista de ids está vacía o contiene valores no numéricos.</response>
    [HttpGet("Ids")]
    [ProducesResponseType(typeof(List<ProductoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorDto), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetProductosPorIds([FromQuery] string ids)
    {
        if (string.IsNullOrWhiteSpace(ids))
            return BadRequest(new ErrorDto { Message = "Debe enviar al menos un id." });

        var idList = new List<int>();
        foreach (var valor in ids.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!int.TryParse(valor, out var id))
                return BadRequest(new ErrorDto { Message = $"El id '{valor}' no es válido." });
            idList.Add(id);
        }

        var productos = await _context.Productos
            .Where(p => idList.Contains(p.Id) && !p.Estado) // Filtro borrado lógico
            .Select(p => new ProductoDto
            {
                Id = p.Id,
                Nombre = p.Nombre,
                Descripcion = p.Descripcion,
                ImagenUrl = string.IsNullOrEmpty(p.ImagenUrl) ? "/img/sinimagen.jpg" : p.ImagenUrl,
                Precio = p.Precio,
                Stock = p.Stock,
                CategoriaId = p.CategoriaId,
                CategoriaNombre = p.Categoria != null ? p.Categoria.Nombre : ""
            })
            .ToListAsync();

        return Ok(productos);
    }

    /// <summary>Devuelve un producto activo por su id.</summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ProductoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetProductoPorId(int id)
    {
        var producto = await _context.Productos
            .Where(p => p.Id == id && !p.Estado)
            .Select(p => new ProductoDto
            {
                Id = p.Id,
                Nombre = p.Nombre,
                Descripcion = p.Descripcion,
                ImagenUrl = string.IsNullOrEmpty(p.ImagenUrl) ? "/img/sinimagen.jpg" : p.ImagenUrl,
                Precio = p.Precio,
                Stock = p.Stock,
                CategoriaId = p.CategoriaId,
                CategoriaNombre = p.Categoria != null ? p.Categoria.Nombre : ""
            })
            .FirstOrDefaultAsync();

        if (producto == null)
            return NotFound(new ErrorDto { Message = "Producto no encontrado." });

        return Ok(producto);
    }

    /// <summary>Modifica un producto. Los campos viajan como multipart/form-data.</summary>
    /// <remarks>Partes: <c>Id</c>, <c>Nombre</c>, <c>Descripcion</c>, <c>Precio</c>, <c>Stock</c>, <c>CategoriaId</c> y opcionalmente <c>nuevaImagen</c>.</remarks>
    [HttpPut("{id}")]
    [Authorize(Roles = "Administrador, Empleado")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> PutProducto(int id, [FromForm] ProductoDto productoDto, IFormFile? nuevaImagen)
    {
        if (id != productoDto.Id)
            return BadRequest(new ErrorDto { Message = "El ID del producto no coincide con el de la URL." });

        var productoExistente = await _context.Productos.FirstOrDefaultAsync(p => p.Id == id && !p.Estado);
        if (productoExistente == null)
            return NotFound(new ErrorDto { Message = "Producto no encontrado." });

        // Si hay una nueva imagen, borrar la anterior y guardar la nueva
        if (nuevaImagen != null && nuevaImagen.Length > 0)
        {
            if (!nuevaImagen.ContentType.StartsWith("image/"))
                return BadRequest(new ErrorDto { Message = "El archivo debe ser una imagen válida." });

            if (!string.IsNullOrEmpty(productoExistente.ImagenUrl) && productoExistente.ImagenUrl != "/img/sinimagen.jpg")
            {
                var rutaFisica = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", productoExistente.ImagenUrl.TrimStart('/'));
                if (System.IO.File.Exists(rutaFisica))
                    System.IO.File.Delete(rutaFisica);
            }

            var extension = Path.GetExtension(nuevaImagen.FileName);
            var nombreArchivo = $"{Guid.NewGuid()}{extension}";
            var rutaCarpeta = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/img/productos");

            Directory.CreateDirectory(rutaCarpeta);

            var rutaCompleta = Path.Combine(rutaCarpeta, nombreArchivo);
            using (var stream = new FileStream(rutaCompleta, FileMode.Create))
            {
                await nuevaImagen.CopyToAsync(stream);
            }

            productoExistente.ImagenUrl = $"/img/productos/{nombreArchivo}";
        }

        productoExistente.Nombre = productoDto.Nombre;
        productoExistente.Descripcion = productoDto.Descripcion ?? "";
        productoExistente.Precio = productoDto.Precio;
        productoExistente.Stock = productoDto.Stock;
        productoExistente.CategoriaId = productoDto.CategoriaId;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!ProductoExiste(id))
                return NotFound(new ErrorDto { Message = "Producto no encontrado." });
            throw;
        }

        return NoContent();
    }

    /// <summary>Crea un producto. Los campos viajan como multipart/form-data.</summary>
    /// <remarks>Partes: <c>Nombre</c>, <c>Descripcion</c>, <c>Precio</c>, <c>Stock</c>, <c>CategoriaId</c> y opcionalmente <c>imagen</c>.</remarks>
    /// <response code="201">Producto creado.</response>
    /// <response code="400">Nombre vacío o archivo que no es una imagen.</response>
    [HttpPost]
    [Authorize(Roles = "Administrador")]
    [ProducesResponseType(typeof(ProductoCreadoDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorDto), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> PostProducto([FromForm] ProductoDto productoDto, IFormFile? imagen)
    {
        if (string.IsNullOrWhiteSpace(productoDto.Nombre))
            return BadRequest(new ErrorDto { Message = "El nombre del producto es obligatorio." });

        if (imagen != null && imagen.Length > 0)
        {
            if (!imagen.ContentType.StartsWith("image/"))
                return BadRequest(new ErrorDto { Message = "El archivo debe ser una imagen válida." });

            var rutaCarpeta = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "img", "productos");
            Directory.CreateDirectory(rutaCarpeta);

            var nombreArchivo = $"{Guid.NewGuid()}{Path.GetExtension(imagen.FileName)}";
            using var stream = new FileStream(Path.Combine(rutaCarpeta, nombreArchivo), FileMode.Create);
            await imagen.CopyToAsync(stream);

            productoDto.ImagenUrl = $"/img/productos/{nombreArchivo}";
        }

        var producto = new Producto
        {
            Nombre = productoDto.Nombre,
            Descripcion = productoDto.Descripcion ?? "",
            ImagenUrl = string.IsNullOrEmpty(productoDto.ImagenUrl) ? "/img/sinimagen.jpg" : productoDto.ImagenUrl,
            Precio = productoDto.Precio,
            Stock = productoDto.Stock,
            CategoriaId = productoDto.CategoriaId,
            Estado = false
        };

        _context.Productos.Add(producto);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetProductoPorId), new { id = producto.Id },
            new ProductoCreadoDto { Id = producto.Id, Nombre = producto.Nombre });
    }

    /// <summary>Elimina un producto (borrado lógico).</summary>
    [HttpDelete("{id}")]
    [Authorize(Roles = "Administrador")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> BorrarProducto(int id)
    {
        var producto = await _context.Productos.FindAsync(id);
        if (producto == null || producto.Estado)
            return NotFound(new ErrorDto { Message = "Producto no encontrado." });

        producto.Estado = true;
        await _context.SaveChangesAsync();

        return NoContent();
    }

    private bool ProductoExiste(int id)
    {
        return _context.Productos.Any(e => e.Id == id && !e.Estado);
    }
}
