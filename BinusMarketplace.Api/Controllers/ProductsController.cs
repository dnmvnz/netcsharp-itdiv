using BinusMarketplace.Api.Data;
using BinusMarketplace.Api.Models;
using BinusMarketplace.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BinusMarketplace.Api.Controllers;

[Route("api/v1/products")]
public class ProductsController : ApiControllerBase
{
    private const int MaxPageSize = 30;

    private readonly AppDbContext _db;
    private readonly ImageStorageService _images;

    public ProductsController(AppDbContext db, ImageStorageService images)
    {
        _db = db;
        _images = images;
    }

    // GET /api/v1/products?search=&page=  (marketplace: excludes sold, excludes caller's own if authenticated)
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<ProductListResponse>> List([FromQuery] string? search, [FromQuery] int page = 1)
    {
        if (page < 1) page = 1;

        var q = _db.Products
            .Include(p => p.Seller)
            .Include(p => p.Images)
            .Where(p => p.Status == ProductStatus.Active);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            q = q.Where(p => p.Name.Contains(s) || (p.Description != null && p.Description.Contains(s)));
        }

        var me = CurrentUserId;
        if (me is { } uid)
            q = q.Where(p => p.SellerId != uid);

        var total = await q.CountAsync();
        var items = await q
            .OrderByDescending(p => p.CreatedAt)
            .Skip((page - 1) * MaxPageSize)
            .Take(MaxPageSize)
            .ToListAsync();

        return Ok(new ProductListResponse
        {
            Items = items.Select(p => p.ToDto(HttpContext)).ToList(),
            Page = page,
            PageSize = MaxPageSize,
            TotalCount = total,
            TotalPages = (int)Math.Ceiling(total / (double)MaxPageSize),
        });
    }

    // GET /api/v1/products/mine  (seller's own, includes sold)
    [HttpGet("mine")]
    [Authorize]
    public async Task<ActionResult<List<ProductDto>>> Mine()
    {
        var uid = CurrentUserId!.Value;
        var items = await _db.Products
            .Include(p => p.Seller)
            .Include(p => p.Images)
            .Where(p => p.SellerId == uid)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();

        return Ok(items.Select(p => p.ToDto(HttpContext)).ToList());
    }

    // GET /api/v1/products/{id}
    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<ProductDto>> Get(int id)
    {
        var product = await _db.Products
            .Include(p => p.Seller)
            .Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (product is null)
            return NotFound(new ErrorResponse("Produk tidak ditemukan."));

        return Ok(product.ToDto(HttpContext));
    }

    // POST /api/v1/products  (multipart: Name, Price, Description, Images[])
    [HttpPost]
    [Authorize]
    [RequestSizeLimit(60 * 1024 * 1024)]
    public async Task<ActionResult<ProductDto>> Create(
        [FromForm] string name,
        [FromForm] decimal price,
        [FromForm] string? description,
        [FromForm] List<IFormFile> images)
    {
        var uid = CurrentUserId!.Value;

        if (string.IsNullOrWhiteSpace(name))
            return BadRequest(new ErrorResponse("Nama produk wajib diisi."));
        if (price <= 0)
            return BadRequest(new ErrorResponse("Harga harus lebih besar dari 0."));
        if (description is { Length: > 2000 })
            return BadRequest(new ErrorResponse("Deskripsi maksimal 2000 karakter."));

        images ??= new List<IFormFile>();
        if (images.Count < 1 || images.Count > 10)
            return BadRequest(new ErrorResponse("Unggah minimal 1 dan maksimal 10 gambar."));

        foreach (var file in images)
        {
            if (!_images.IsAllowed(file, out var err))
                return BadRequest(new ErrorResponse(err));
            if (!_images.IsWithinSize(file, 5 * 1024 * 1024, out var sizeErr))
                return BadRequest(new ErrorResponse(sizeErr));
        }

        var product = new Product
        {
            SellerId = uid,
            Name = name.Trim(),
            Price = price,
            Description = description?.Trim(),
            Status = ProductStatus.Active,
            CreatedAt = DateTime.UtcNow,
        };

        var order = 0;
        foreach (var file in images)
        {
            var path = await _images.SaveAsync(file);
            product.Images.Add(new ProductImage { ImagePath = path, SortOrder = order++ });
        }

        _db.Products.Add(product);
        await _db.SaveChangesAsync();

        await _db.Entry(product).Reference(p => p.Seller).LoadAsync();
        return CreatedAtAction(nameof(Get), new { id = product.Id }, product.ToDto(HttpContext));
    }

    // PUT /api/v1/products/{id}  (owner only; text fields)
    [HttpPut("{id:int}")]
    [Authorize]
    public async Task<ActionResult<ProductDto>> Update(int id, [FromBody] UpdateProductRequest req)
    {
        var uid = CurrentUserId!.Value;
        var product = await _db.Products
            .Include(p => p.Seller)
            .Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (product is null)
            return NotFound(new ErrorResponse("Produk tidak ditemukan."));
        if (product.SellerId != uid)
            return StatusCode(StatusCodes.Status403Forbidden, new ErrorResponse("Anda bukan pemilik produk ini."));

        if (string.IsNullOrWhiteSpace(req.Name))
            return BadRequest(new ErrorResponse("Nama produk wajib diisi."));
        if (req.Price <= 0)
            return BadRequest(new ErrorResponse("Harga harus lebih besar dari 0."));
        if (req.Description is { Length: > 2000 })
            return BadRequest(new ErrorResponse("Deskripsi maksimal 2000 karakter."));

        product.Name = req.Name.Trim();
        product.Price = req.Price;
        product.Description = req.Description?.Trim();
        await _db.SaveChangesAsync();

        return Ok(product.ToDto(HttpContext));
    }

    // DELETE /api/v1/products/{id}  (owner only)
    [HttpDelete("{id:int}")]
    [Authorize]
    public async Task<IActionResult> Delete(int id)
    {
        var uid = CurrentUserId!.Value;
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id);

        if (product is null)
            return NotFound(new ErrorResponse("Produk tidak ditemukan."));
        if (product.SellerId != uid)
            return StatusCode(StatusCodes.Status403Forbidden, new ErrorResponse("Anda bukan pemilik produk ini."));

        _db.Products.Remove(product);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // POST /api/v1/products/{id}/images  (owner only; add ONE image -> matches "+ Add Photo")
    [HttpPost("{id:int}/images")]
    [Authorize]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<ActionResult<ProductDto>> AddImage(int id, IFormFile image)
    {
        var uid = CurrentUserId!.Value;
        var product = await _db.Products
            .Include(p => p.Seller)
            .Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (product is null)
            return NotFound(new ErrorResponse("Produk tidak ditemukan."));
        if (product.SellerId != uid)
            return StatusCode(StatusCodes.Status403Forbidden, new ErrorResponse("Anda bukan pemilik produk ini."));

        if (image is null)
            return BadRequest(new ErrorResponse("File gambar wajib diunggah."));
        if (product.Images.Count >= 10)
            return BadRequest(new ErrorResponse("Maksimal 10 gambar per produk."));
        if (!_images.IsAllowed(image, out var err))
            return BadRequest(new ErrorResponse(err));
        if (!_images.IsWithinSize(image, 5 * 1024 * 1024, out var sizeErr))
            return BadRequest(new ErrorResponse(sizeErr));

        var nextOrder = product.Images.Count == 0 ? 0 : product.Images.Max(i => i.SortOrder) + 1;
        var path = await _images.SaveAsync(image);
        product.Images.Add(new ProductImage { ImagePath = path, SortOrder = nextOrder });
        await _db.SaveChangesAsync();

        return Ok(product.ToDto(HttpContext));
    }

    // DELETE /api/v1/products/{id}/images/{imageId}  (owner only; delete ONE image -> red X per thumbnail)
    [HttpDelete("{id:int}/images/{imageId:int}")]
    [Authorize]
    public async Task<ActionResult<ProductDto>> DeleteImage(int id, int imageId)
    {
        var uid = CurrentUserId!.Value;
        var product = await _db.Products
            .Include(p => p.Seller)
            .Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (product is null)
            return NotFound(new ErrorResponse("Produk tidak ditemukan."));
        if (product.SellerId != uid)
            return StatusCode(StatusCodes.Status403Forbidden, new ErrorResponse("Anda bukan pemilik produk ini."));

        var image = product.Images.FirstOrDefault(i => i.Id == imageId);
        if (image is null)
            return NotFound(new ErrorResponse("Gambar tidak ditemukan."));
        if (product.Images.Count <= 1)
            return BadRequest(new ErrorResponse("Produk harus memiliki minimal 1 gambar."));

        product.Images.Remove(image);
        _db.ProductImages.Remove(image);
        await _db.SaveChangesAsync();

        return Ok(product.ToDto(HttpContext));
    }

    // POST /api/v1/products/{id}/mark-sold  (owner only)
    [HttpPost("{id:int}/mark-sold")]
    [Authorize]
    public async Task<ActionResult<ProductDto>> MarkSold(int id)
    {
        var uid = CurrentUserId!.Value;
        var product = await _db.Products
            .Include(p => p.Seller)
            .Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (product is null)
            return NotFound(new ErrorResponse("Produk tidak ditemukan."));
        if (product.SellerId != uid)
            return StatusCode(StatusCodes.Status403Forbidden, new ErrorResponse("Anda bukan pemilik produk ini."));

        product.Status = ProductStatus.Sold;
        await _db.SaveChangesAsync();
        return Ok(product.ToDto(HttpContext));
    }
}
