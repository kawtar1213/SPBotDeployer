using Azure.ResourceManager.AppService;
using Azure.ResourceManager.Resources;

public interface IAppServicePlanService
{
    Task CreateAppServicePlanAsync(ResourceGroupResource resourceGroup, string appServicePlanName, string location);
    Task<IEnumerable<AppServicePlanResource>> GetAllAppServicePlansAsync(string subscriptionId);    
    }