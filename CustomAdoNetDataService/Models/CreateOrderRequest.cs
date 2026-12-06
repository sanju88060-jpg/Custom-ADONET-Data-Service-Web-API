using System.ComponentModel.DataAnnotations;

namespace CustomAdoNetDataService.Models;

public sealed class CreateOrderRequest
{
    [Required, StringLength(150, MinimumLength = 1)]
    public string CustomerName { get; set; } = string.Empty;

    [MinLength(1)]
    public List<OrderItemRequest> Items { get; set; } = new();
}
