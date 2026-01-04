using Azure;
using Azure.Core;
using Azure.ResourceManager;
using Azure.ResourceManager.AppService;
using Azure.ResourceManager.AppService.Models;
using Azure.ResourceManager.Resources;
using System.Threading.Tasks;

public class AppServicePlanService : IAppServicePlanService
{
    private readonly ArmClient _armClient;

    public AppServicePlanService(ArmClient armClient)
    {
        _armClient = armClient;
    }
    public async Task CreateAppServicePlanAsync(ResourceGroupResource resourceGroup, string appServicePlanName, string location)
    {
        var planData = new AppServicePlanData(location)
{
    Sku = new AppServiceSkuDescription
    {
        Name = "B1",
        Tier = "Basic",  // B1 fait partie de la famille Basic
        Capacity = 1
    },
    Kind = "app", // Type pour Web App
    IsReserved = false // true pour Linux, false pour Windows
};


        // Créer ou mettre à jour l'App Service Plan
        await resourceGroup.GetAppServicePlans().CreateOrUpdateAsync(WaitUntil.Completed, appServicePlanName, planData);
    }
    
        public async Task<IEnumerable<AppServicePlanResource>> GetAllAppServicePlansAsync(string subscriptionId)
    {
        var result = new List<AppServicePlanResource>();
        var subscription = _armClient.GetSubscriptionResource(new ResourceIdentifier($"/subscriptions/{subscriptionId}"));
        await foreach (ResourceGroupResource rg in subscription.GetResourceGroups().GetAllAsync())
        {
            try
            {
                await foreach (AppServicePlanResource plan in rg.GetAppServicePlans().GetAllAsync())
                {
                    result.Add(plan);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erreur lors de la récupération des plans pour le groupe {rg.Data.Name} : {ex.Message}");
                // Continue avec les autres groupes
            }
        }
        return result;
    }
}
