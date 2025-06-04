using System.ComponentModel.DataAnnotations;

public class ResourceCreationRequest
{
    [Required]
    public required string ServiceName { get; set; }

    [Required]
    public required string ServiceType { get; set; }

    [Required]
    public required string Sku { get; set; }

    [Required]
    public required string Location { get; set; }
}
