using System.ComponentModel.DataAnnotations;

public record CreateStockAdjustmentRequest(
    [Required]
    [ValidSku]
    string Sku,

    [Required]
    [StringLength(10, MinimumLength = 3)]
    string WarehouseCode,

    [Required]
    [Range(-10000, 10000)]
    int? QuantityChange,

    [Required]
    [ValidReasonCode]
    string ReasonCode,

    [StringLength(250)]
    string? Notes
);
