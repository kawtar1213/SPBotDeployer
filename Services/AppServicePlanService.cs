using Azure;
using Azure.ResourceManager.AppService;
using Azure.ResourceManager.AppService.Models;
using Azure.ResourceManager.Resources;
using System.Threading.Tasks;

public class AppServicePlanService : IAppServicePlanService
{
    public async Task CreateAppServicePlanAsync(ResourceGroupResource resourceGroup, string appServicePlanName, string location)
    {
         var planData = new AppServicePlanData(location)
    {
        Sku = new AppServiceSkuDescription
        {
            Name = "WS1",  // Spécifique pour Logic Apps Standard
            Tier = "Workflow Standard", 
            Capacity = 1
        },
        Kind = "workflowapp", // Important pour Logic Apps Standard
       
    };

        // Créer ou mettre à jour l'App Service Plan
        await resourceGroup.GetAppServicePlans().CreateOrUpdateAsync(WaitUntil.Completed, appServicePlanName, planData);
    }
}
