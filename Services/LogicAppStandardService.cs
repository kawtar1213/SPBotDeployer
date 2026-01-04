using Azure;
using Azure.Core;
using Azure.ResourceManager;
using Azure.ResourceManager.AppService;
using Azure.ResourceManager.AppService.Models;
using Azure.ResourceManager.Resources;


namespace MonApplicationAzure.Services
{
    public class LogicAppStandardService : ILogicAppStandardService
    {
        private readonly ArmClient _client;
        private readonly string _subscriptionId;
        private readonly string _resourceGroupName;

        public LogicAppStandardService(string subscriptionId, string resourceGroupName, ArmClient client)
        {
            _subscriptionId = subscriptionId ?? throw new ArgumentNullException(nameof(subscriptionId));
            _resourceGroupName = resourceGroupName ?? throw new ArgumentNullException(nameof(resourceGroupName));
            _client = client ?? throw new ArgumentNullException(nameof(client));
        }
        
        public async Task<List<WebSiteResource>> GetAllLogicAppsStandardAsync()
{
    var logicApps = new List<WebSiteResource>();

    try
    {
        var subscription = _client.GetSubscriptionResource(new ResourceIdentifier($"/subscriptions/{_subscriptionId}"));
        await foreach (var resourceGroup in subscription.GetResourceGroups().GetAllAsync())
        {
            await foreach (var webApp in resourceGroup.GetWebSites().GetAllAsync())
            {
                // Filtrer les Logic Apps Standard (fonction app avec kind = workflowapp)
                if (webApp.Data.Kind != null && webApp.Data.Kind.Contains("workflowapp"))
                {
                    logicApps.Add(webApp);
                }
            }
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine("Erreur lors de la récupération des Logic Apps Standard : " + ex.Message);
    }

    return logicApps;
}

        public async Task CreateLogicAppStandard(string logicAppName, string storageAccountName, string appServicePlanName)
        {
            Console.WriteLine("Début de création de la Logic App...");

            var rgId = ResourceGroupResource.CreateResourceIdentifier(_subscriptionId, _resourceGroupName);
            var resourceGroup = _client.GetResourceGroupResource(rgId);
            var appServicePlan = await resourceGroup.GetAppServicePlans().GetAsync(appServicePlanName);

            var siteConfig = new SiteConfigProperties()
            {
                AppSettings =
                {
                    new AppServiceNameValuePair
                    {
                        Name = "AzureWebJobsStorage",
                        Value = $"DefaultEndpointsProtocol=https;AccountName={storageAccountName};..." // Remplace par la vraie chaîne de connexion
                    },
                    new AppServiceNameValuePair
                    {
                        Name = "FUNCTIONS_WORKER_RUNTIME",
                        Value = "dotnet"
                    },
                    new AppServiceNameValuePair
                    {
                        Name = "WEBSITE_RUN_FROM_PACKAGE",
                        Value = "1"
                    }
                }
            };

            var data = new WebSiteData(appServicePlan.Value.Data.Location)
            {
                Kind = "functionapp,workflowapp",
                AppServicePlanId = appServicePlan.Value.Id,
                SiteConfig = siteConfig
            };

            var logicAppLro = await resourceGroup.GetWebSites().CreateOrUpdateAsync(WaitUntil.Completed, logicAppName, data);
            Console.WriteLine("Logic App créée avec succès.");

        }

     
    }
}
