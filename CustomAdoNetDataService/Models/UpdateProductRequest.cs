using System.ComponentModel.DataAnnotations;

namespace CustomAdoNetDataService.Models;

public sealed class UpdateProductRequest
{
    [Required, StringLength(150, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;

    [Range(0, double.MaxValue)]
    public decimal Price { get; set; }

    [Range(0, int.MaxValue)]
    public int StockQuantity { get; set; }
}
