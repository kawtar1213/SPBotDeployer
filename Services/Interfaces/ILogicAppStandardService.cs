
using Azure.ResourceManager.AppService;

public interface ILogicAppStandardService
{
    Task CreateLogicAppStandard(string logicAppName, string storageAccountName, string appServicePlanName);
    Task<List<WebSiteResource>> GetAllLogicAppsStandardAsync();

    }

