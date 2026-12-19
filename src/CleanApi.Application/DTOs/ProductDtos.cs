namespace CleanApi.Application.DTOs;

/// <summary>Read model returned by the API. Domain entities never cross the wire.</summary>
public record ProductDto(
    int Id,
    string Name,
    string? Description,
    decimal Price,
    int StockQuantity,
    DateTime CreatedUtc,
    DateTime? UpdatedUtc);

/// <summary>Payload for creating a product.</summary>
public record CreateProductRequest(
    string Name,
    string? Description,
    decimal Price,
    int StockQuantity);

/// <summary>Payload for updating a product.</summary>
public record UpdateProductRequest(
    string Name,
    string? Description,
    decimal Price,
    int StockQuantity);
