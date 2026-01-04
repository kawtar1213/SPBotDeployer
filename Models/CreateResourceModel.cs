// Models/CreateResourceModel.cs
namespace MonApplicationAzure.Models
{
    public class CreateResourceModel
    {
        public required string ServiceName { get; set; }
        public required string ServiceType { get; set; }
        public required string Sku { get; set; }
        public required string Location { get; set; }
    }
}
