using Azure.ResourceManager.Resources;

public interface IWebAppService
{
    Task CreateWebAppAsync(ResourceGroupResource resourceGroup, string webAppName, string location, string appServicePlanName);
}
