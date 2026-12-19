using System.Text.Json;
using CleanApi.Application.DTOs;
using CleanApi.Domain;
using CleanApi.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;

namespace CleanApi.Application.Services;

/// <summary>
/// Product use cases with the cache-aside pattern:
/// reads check the distributed cache first, writes invalidate affected keys.
/// </summary>
public class ProductService
{
    private readonly AppDbContext _db;
    private readonly IDistributedCache _cache;

    private static readonly DistributedCacheEntryOptions CacheOptions = new()
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
    };

    public ProductService(AppDbContext db, IDistributedCache cache)
    {
        _db = db;
        _cache = cache;
    }

    public async Task<IReadOnlyList<ProductDto>> GetAllAsync(CancellationToken ct = default)
    {
        const string cacheKey = "products:all";

        var cached = await _cache.GetStringAsync(cacheKey, ct);
        if (cached is not null)
            return JsonSerializer.Deserialize<List<ProductDto>>(cached)!;

        var products = await _db.Products
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .Select(p => ToDto(p))
            .ToListAsync(ct);

        await _cache.SetStringAsync(cacheKey, JsonSerializer.Serialize(products), CacheOptions, ct);
        return products;
    }

    public async Task<ProductDto?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var cacheKey = $"products:{id}";

        var cached = await _cache.GetStringAsync(cacheKey, ct);
        if (cached is not null)
            return JsonSerializer.Deserialize<ProductDto>(cached);

        var product = await _db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, ct);
        if (product is null)
            return null;

        var dto = ToDto(product);
        await _cache.SetStringAsync(cacheKey, JsonSerializer.Serialize(dto), CacheOptions, ct);
        return dto;
    }

    public async Task<ProductDto> CreateAsync(CreateProductRequest request, CancellationToken ct = default)
    {
        var product = new Product
        {
            Name = request.Name.Trim(),
            Description = request.Description,
            Price = request.Price,
            StockQuantity = request.StockQuantity,
            CreatedUtc = DateTime.UtcNow
        };

        _db.Products.Add(product);
        await _db.SaveChangesAsync(ct);
        await InvalidateListCacheAsync(ct);

        return ToDto(product);
    }

    public async Task<ProductDto?> UpdateAsync(int id, UpdateProductRequest request, CancellationToken ct = default)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (product is null)
            return null;

        product.Name = request.Name.Trim();
        product.Description = request.Description;
        product.Price = request.Price;
        product.StockQuantity = request.StockQuantity;
        product.UpdatedUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        await _cache.RemoveAsync($"products:{id}", ct);
        await InvalidateListCacheAsync(ct);

        return ToDto(product);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (product is null)
            return false;

        _db.Products.Remove(product);
        await _db.SaveChangesAsync(ct);
        await _cache.RemoveAsync($"products:{id}", ct);
        await InvalidateListCacheAsync(ct);

        return true;
    }

    private Task InvalidateListCacheAsync(CancellationToken ct) =>
        _cache.RemoveAsync("products:all", ct);

    private static ProductDto ToDto(Product p) => new(
        p.Id, p.Name, p.Description, p.Price, p.StockQuantity, p.CreatedUtc, p.UpdatedUtc);
}
