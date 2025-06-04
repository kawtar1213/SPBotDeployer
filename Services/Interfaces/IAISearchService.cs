using Azure.ResourceManager.Resources;
using Azure.ResourceManager.Search;

public interface IAISearchService
{
    Task CreateAzureAISearch(ResourceGroupResource resourceGroup, string serviceName, string sku, string location);
    Task StoreSearchServiceKeysInKeyVault(string indexName, string apiKey, string endpoint);
    Task AddSemanticConfigurationAsync(string indexName, string apiKey, string endpoint);
    Task CreateSearchIndex(SearchServiceResource searchService, string apiKey, string indexName,string serviceName);
    
}
