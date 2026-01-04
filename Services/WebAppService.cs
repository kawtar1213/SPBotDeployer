using Azure;
using Azure.ResourceManager;
using Azure.ResourceManager.AppService;
using Azure.ResourceManager.AppService.Models;
using Azure.ResourceManager.Resources;

public class WebAppService : IWebAppService
{
    private readonly ArmClient _client;

    public WebAppService(ArmClient client)
    {
        _client = client;
    }

    public async Task CreateWebAppAsync(ResourceGroupResource resourceGroup, string webAppName, string location, string appServicePlanName)
    {
        var appServicePlans = resourceGroup.GetAppServicePlans();
        var appServicePlan = await appServicePlans.GetAsync(appServicePlanName);

        var siteData = new WebSiteData(location)
        {
            AppServicePlanId = appServicePlan.Value.Data.Id
        };

        var webAppLro = await resourceGroup.GetWebSites().CreateOrUpdateAsync(WaitUntil.Completed, webAppName, siteData);
        var webApp = webAppLro.Value;

        Console.WriteLine($"✅ Web App '{webAppName}' déployée dans la région '{location}' avec App Service Plan '{appServicePlanName}'.");
    }
}
