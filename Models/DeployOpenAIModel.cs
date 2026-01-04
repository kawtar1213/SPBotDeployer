// Models/DeployOpenAIModel.cs
using System.ComponentModel.DataAnnotations;

namespace MonApplicationAzure.Models
{
    public class DeployOpenAIModel
    {
        public required string ServiceName { get; set; }
        public required string DeploymentName { get; set; }
        public required string ModelName { get; set; }
        public required string ModelVersion { get; set; }
    }
}
