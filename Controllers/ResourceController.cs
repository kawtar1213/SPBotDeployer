using Microsoft.AspNetCore.Mvc;
using Azure.Identity;
using Azure.ResourceManager;
using Azure.ResourceManager.Resources;
using Microsoft.Extensions.Options;
using MonApplicationAzure.Services.Interfaces;
using MonApplicationAzure.Services;
using Microsoft.AspNetCore.Authorization;
using Azure.ResourceManager.Search;
using Azure.Core;


namespace MonApplicationAzure.Controllers
{   
    [Authorize]
    public class ResourceController : Controller
    {
        private readonly IAISearchService _aiSearchService;
        private readonly IAIOpenAiService _openAiService;
        private readonly IKeyVaultService _keyVaultService;
        private readonly ILogicAppService _logicAppService;
        private readonly ILogicAppStandardService _logicAppStandardService;
        private readonly IAppServicePlanService _appServicePlanService;

        
        private readonly IBlobStorageService _blobStorageService;
        

        private readonly ArmClient _client;

        private readonly string _subscriptionId = "a2563a3f-cddd-4ce9-aa83-20a92d6027ce";
        private readonly string _resourceGroupName = "kawtarRG";

        public ResourceController(
            IAISearchService aiSearchService,
            IAIOpenAiService openAiService,
            IKeyVaultService keyVaultService,
            ILogicAppService logicAppService,
            ILogicAppStandardService logicAppStandardService,
            IAppServicePlanService appServicePlanService,
            ArmClient client)
        {
            _aiSearchService = aiSearchService;
            _openAiService = openAiService;
            _keyVaultService = keyVaultService;
            _logicAppService = logicAppService;
            _logicAppStandardService = logicAppStandardService;
            _client = client;
            _blobStorageService = new BlobStorageService();
            _appServicePlanService = appServicePlanService;
        }
        [HttpGet]
        
        public IActionResult CreateResources()
        {
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> CreateResources(string serviceName, string serviceType, string sku, string location)
        {
            var resourceGroupId = ResourceGroupResource.CreateResourceIdentifier(_subscriptionId, _resourceGroupName);
            var resourceGroup = _client.GetResourceGroupResource(resourceGroupId);

            try
            {
                switch (serviceType)
                {
                    case "AISearch":
                        await _aiSearchService.CreateAzureAISearch(resourceGroup, serviceName, sku, location);
                        TempData["AISearchCreated"] = "true";
                        break;
                    case "OpenAI":
                        await _openAiService.CreateAzureOpenAi(resourceGroup, serviceName, sku, location);
                        TempData["OpenAICreated"] = "true";
                        break;
                    case "KeyVault":
                        await _keyVaultService.CreateKeyVaultAsync(resourceGroup, serviceName, location);
                        TempData["KeyVaultCreated"] = "true";
                        break;
                    default:
                        return BadRequest("Type de service non reconnu.");
                }

                TempData["ResourceCreated"] = "true"; // Indicateur de succès
                TempData["OpenAIResourceName"] = serviceName; // Pour l’utiliser dans la vue
                TempData["OpenAIResourceType"] = serviceType; // Pour l’utiliser dans la vue
                TempData["LastAISearchName"] = serviceName; // Pour l’utiliser dans la vue
                TempData["aiSearchResourceType"] = serviceType; // Pour l’utiliser dans la vue
                TempData["KeyVaultResourceName"] = serviceName; // Pour l’utiliser dans la vue
                
                return RedirectToAction("Dashboard", "Home"); 


            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Erreur : {ex.Message}";
                return RedirectToAction("Result");
            }
        }

        
[HttpPost]
public async Task<IActionResult> DeployOpenAIModel(string serviceName, string deploymentName, string modelName, string modelVersion)
{
            try
            {
                var resourceGroupId = ResourceGroupResource.CreateResourceIdentifier(_subscriptionId, _resourceGroupName);
                var resourceGroup = _client.GetResourceGroupResource(resourceGroupId);

                string result = await _openAiService.DeployOpenAIModel(resourceGroup, serviceName, deploymentName, modelName, modelVersion);
                
                TempData["ModelDeployed"] = "true"; // Indicateur de succès
                return RedirectToAction("Dashboard", "Home");
        
    }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Erreur lors du déploiement du modèle OpenAI : {ex.Message}";
                return RedirectToAction("Result");
            }
}


[HttpPost]
public async Task<IActionResult> CreateIndex(string indexName,string serviceName)
{
    var credential = new DefaultAzureCredential();
    var armClient = new ArmClient(credential);
    var subscription = armClient.GetSubscriptionResource(new ResourceIdentifier($"/subscriptions/{_subscriptionId}"));
    var resourceGroup = await subscription.GetResourceGroupAsync(_resourceGroupName);

    

    var searchService = await resourceGroup.Value.GetSearchServices().GetAsync(serviceName);
    var endpoint = $"https://{searchService.Value.Data.Name}.search.windows.net";
    var keys = await searchService.Value.GetAdminKeyAsync();
    var apiKey = keys.Value.PrimaryKey;

    await _aiSearchService.CreateSearchIndex(searchService.Value, apiKey, indexName, serviceName);
    await _aiSearchService.AddSemanticConfigurationAsync(indexName, apiKey, endpoint);

    TempData["IndexCreated"] = "true";
    return RedirectToAction("Dashboard", "Home");
}


[HttpGet]

public IActionResult Success(string name, string type)
{
    ViewBag.ServiceName = name;
    ViewBag.ServiceType = type;
    return View();
}
[HttpGet]

public IActionResult dashboard(string name, string type)
{   TempData.Keep(); 
    ViewBag.ServiceName = name;
    ViewBag.ServiceType = type;
    
    return View();
}



        [HttpPost]
    public async Task<IActionResult> CreateLogicApp( string logicAppName, string location)
    {

        try
        {
            await _logicAppService.CreateLogicApp(logicAppName, location);
            return RedirectToAction("Success", new { name = logicAppName, type = "LogicApp" });

        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Erreur lors de la création de la Logic App : {ex.Message}");
        }
    }

public IActionResult DocSearchOverview()
{
    return View("~/Views/Home/DocSearchOverview.cshtml");
}
public IActionResult Indexs()
{
    return View("~/Views/Home/index.cshtml");
}


[HttpPost]
public async Task<IActionResult> CreateAppServicePlan(string appServicePlanName, string location)
{
    try
    {
        var resourceGroupId = ResourceGroupResource.CreateResourceIdentifier(_subscriptionId, _resourceGroupName);
        var resourceGroup = _client.GetResourceGroupResource(resourceGroupId);

        await _appServicePlanService.CreateAppServicePlanAsync(resourceGroup, appServicePlanName, location);
        TempData["AppServicePlanCreated"] = "true"; // Indicateur de succès
        TempData["AppServicePlanName"] = appServicePlanName; // Pour l’utiliser dans la vue
        Console.WriteLine($"App Service Plan '{appServicePlanName}' created successfully in location '{location}'.");
        return RedirectToAction("dashboard", "Home");
    }
    catch (Exception ex)
    {
        return StatusCode(500, $"Erreur lors de la création du plan App Service : {ex.Message}");
    }
}

     public async Task<IActionResult> CreateLogicAppStandard(string logicAppName, string location, string storageAccountName, string appServicePlanName)
    {

            try
            {
                await _logicAppStandardService.CreateLogicAppStandard(logicAppName, storageAccountName, appServicePlanName);
                TempData["LogicAppStandardCreated"] = "true"; // Indicateur de succès
                TempData["LogicAppStandardName"] = logicAppName; // Pour l’utiliser dans la vue
                Console.WriteLine($"Logic App Standard '{logicAppName}' created successfully in location '{location}' with storage account '{storageAccountName}' and app service plan '{appServicePlanName}'.");
                return RedirectToAction("dashboard", "Home");

        }
            catch (Exception ex)
            {
                return StatusCode(500, $"Erreur lors de la création de la Logic App : {ex.Message}");
            }
    }
public class AzureSettings
{
    public string? SubscriptionId { get; set; }
    public required string ResourceGroupName { get; set; }
}



[HttpGet]
public IActionResult CreateAppServicePlan()
{
    return View(); 
}

[HttpGet]
        
public IActionResult CreateBlobStorage()
 {
            return View();
        }
[HttpPost]
public async Task<IActionResult> CreateBlobStorage(string storageAccountName, string location)
{
    try
    {
        var resourceGroupId = ResourceGroupResource.CreateResourceIdentifier(_subscriptionId, _resourceGroupName);
        var resourceGroup = _client.GetResourceGroupResource(resourceGroupId);
        await _blobStorageService.CreateBlobStorageAccountAsync(resourceGroup, storageAccountName, location);        
        TempData["Blobstoragecreated"] = "true"; // Indicateur de succès
        TempData["blobStorageName"] = storageAccountName; // Pour l’utiliser dans la vue
        return RedirectToAction("dashboard", "Home"); // Redirige vers la page de tableau de bord
    }
    catch (Exception ex)
    {
        TempData["ErrorMessage"] = $"Erreur : {ex.Message}";
        Console.WriteLine($"Erreur lors de la création du compte de stockage : {ex.Message}");
        return RedirectToAction("dashboard", "Home"); // Redirige vers la page de tableau de bord en cas d'erreur
    }
}

 [HttpGet]
        public IActionResult CreateLogicAppStandard()
        {
            return View();
        }
 [HttpGet]
        public IActionResult CreateLogicApp()
        {
            return View();
        }

    }
}
