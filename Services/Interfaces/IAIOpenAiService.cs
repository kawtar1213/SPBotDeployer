using Azure.ResourceManager.CognitiveServices;
using Azure.ResourceManager.Resources;

public interface IAIOpenAiService
{
    Task CreateAzureOpenAi(ResourceGroupResource resourceGroup, string serviceName, string sku, string location);
    Task<string> GetOpenAIKey(ResourceGroupResource resourceGroup, string serviceName);
    Task<string> DeployOpenAIModel(ResourceGroupResource resourceGroup, string serviceName, string deploymentName, string modelName, string modelVersion);
    Task<List<CognitiveServicesAccountResource>> GetAllOpenAiResourcesAsync(string subscriptionId);
}