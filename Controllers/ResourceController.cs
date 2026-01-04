using Microsoft.AspNetCore.Mvc;
using Azure.Identity;
using Azure.ResourceManager;
using Azure.ResourceManager.Resources;
using MonApplicationAzure.Services.Interfaces;
using MonApplicationAzure.Services;
using Microsoft.AspNetCore.Authorization;
using Azure.ResourceManager.Search;
using Azure.Core;
using MonApplicationAzure.Models;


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
        private readonly IWebAppService _webAppService;

        
        private readonly IBlobStorageService _blobStorageService;
        private readonly IResourceGroupService _resourceGroupService;

        private readonly ArmClient _client;

        private readonly string _subscriptionId = "**************************************";
        private readonly string _resourceGroupName = "Votre GR";

        public ResourceController(
            IAISearchService aiSearchService,
            IAIOpenAiService openAiService,
            IKeyVaultService keyVaultService,
            ILogicAppService logicAppService,
            ILogicAppStandardService logicAppStandardService,
            IAppServicePlanService appServicePlanService,
            IResourceGroupService resourceGroupService,
            IWebAppService webAppService,
            ArmClient client)
        {
            _aiSearchService = aiSearchService;
            _openAiService = openAiService;
            _keyVaultService = keyVaultService;
            _logicAppService = logicAppService;
            _logicAppStandardService = logicAppStandardService;
            _client = client;
            _blobStorageService = new BlobStorageService(_client);
            _appServicePlanService = appServicePlanService;
            _resourceGroupService = resourceGroupService;
            _webAppService = webAppService;
        }
        [HttpGet]

        public IActionResult CreateResources()
        {
            return View();
        }
[HttpPost]
public async Task<IActionResult> CreateResources(CreateResourceModel model)
{
    var rgName = HttpContext.Session.GetString("SelectedRG") ?? _resourceGroupName;
    var resourceGroupId = ResourceGroupResource.CreateResourceIdentifier(_subscriptionId, rgName);
    var resourceGroup = _client.GetResourceGroupResource(resourceGroupId);

    try
    {
        switch (model.ServiceType)
        {
            
            case "OpenAI":
                await _openAiService.CreateAzureOpenAi(resourceGroup, model.ServiceName, model.Sku, model.Location);
                HttpContext.Session.SetString("OpenAiResourceSelected", "true");
                break;
            case "AISearch":
                await _aiSearchService.CreateAzureAISearch(resourceGroup, model.ServiceName, model.Sku, model.Location);
                HttpContext.Session.SetString("AISearchResourceSelected", "true");
                break;
            case "KeyVault":
                await _keyVaultService.CreateKeyVaultAsync(resourceGroup, model.ServiceName, model.Sku, model.Location);
                HttpContext.Session.SetString("KeyVaultSelected", "true");
                break;

            case "BlobStorage":
                await _blobStorageService.CreateBlobStorageAccountAsync(resourceGroup, model.ServiceName, model.Location);
                HttpContext.Session.SetString("BlobStorageSelected", "true");
                TempData["blobStorageName"] = model.ServiceName;
                break;

            case "AppServicePlan":
                await _appServicePlanService.CreateAppServicePlanAsync(resourceGroup, model.ServiceName, model.Location);
                HttpContext.Session.SetString("AppServicePlanSelected", "true");
                HttpContext.Session.SetString("SelectedAppServicePlan", model.ServiceName);
                Console.WriteLine($"App Service Plan '{model.ServiceName}' créé avec succès dans la région '{model.Location}'.");
                break;

            default:
                return BadRequest("Type de service non reconnu.");
        }

        TempData["ResourceCreated"] = "true";
        TempData["LastResourceName"] = model.ServiceName;
        TempData["LastResourceType"] = model.ServiceType;

        return RedirectToAction("Dashboard", "Home");
    }
    catch (Exception ex)
    {
        TempData["ErrorMessage"] = $"Erreur : {ex.Message}";
        return RedirectToAction("Dashboard", "Home");
    }
}

[HttpPost]
public async Task<IActionResult> CreateWebApp(string webAppName, string location)
{
    try
    {
        var rgName = HttpContext.Session.GetString("SelectedRG") ?? _resourceGroupName;
        var appServicePlanName = HttpContext.Session.GetString("SelectedAppServicePlan");

        if (string.IsNullOrEmpty(appServicePlanName))
        {
            TempData["ErrorMessage"] = "Aucun App Service Plan sélectionné.";
            return RedirectToAction("dashboard", "Home");
        }

        var resourceGroupId = ResourceGroupResource.CreateResourceIdentifier(_subscriptionId, rgName);
        var resourceGroup = _client.GetResourceGroupResource(resourceGroupId);

        await _webAppService.CreateWebAppAsync(resourceGroup, webAppName, location, appServicePlanName);

        
        
        TempData["LastResourceName"] = webAppName;
        TempData["LastResourceType"] = "WebApp";
        TempData["WebAppCreated"] = "true"; // Indicateur de succès
        HttpContext.Session.SetString("WebAppCreated", "true");
        return RedirectToAction("Dashboard", "Home");
    }
    catch (Exception ex)
    {
        TempData["ErrorMessage"] = $"Erreur lors de la création de la Web App : {ex.Message}";
        return RedirectToAction("Dashboard", "Home");
    }
}
[HttpGet]
public IActionResult CreateWebApp()
{
    return View();
}


[HttpGet]
public async Task<IActionResult> ListOpenAiResources()
{
    try
    {
        var openAiResources = await _openAiService.GetAllOpenAiResourcesAsync(_subscriptionId);
        return Json(openAiResources);
    }
    catch (Exception ex)
    {
        return StatusCode(500, $"Erreur : {ex.Message}");
    }
}


        [HttpPost]
        public async Task<IActionResult> DeployOpenAIModel(string serviceName, string deploymentName, string modelName, string modelVersion)
        {
            try
            {
                var rgName = HttpContext.Session.GetString("SelectedRG") ?? "kawtarRG"; // valeur par défaut
                var resourceGroupId = ResourceGroupResource.CreateResourceIdentifier(_subscriptionId, rgName);

                var resourceGroup = _client.GetResourceGroupResource(resourceGroupId);

                string result = await _openAiService.DeployOpenAIModel(resourceGroup, serviceName, deploymentName, modelName, modelVersion);

                HttpContext.Session.SetString("ModelDeployed", "true");
                return RedirectToAction("Dashboard", "Home");

            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Erreur lors du déploiement du modèle OpenAI : {ex.Message}";
                return RedirectToAction("Result");
            }
        }

[HttpGet]
public async Task<IActionResult> GetAllAISearchResources()
{
    try
    {
        var subscription = _client.GetSubscriptionResource(new ResourceIdentifier($"/subscriptions/{_subscriptionId}"));
        var resourceGroups = subscription.GetResourceGroups();
        var results = new List<object>();

        await foreach (var rg in resourceGroups)
        {
            await foreach (var searchService in rg.GetSearchServices())
            {
                results.Add(new
                {
                    name = searchService.Data.Name,
                    resourceGroup = rg.Data.Name,
                    location = searchService.Data.Location,
                    sku = searchService.Data.SkuName?.ToString()
                });
            }
        }

        return Json(results);
    }
    catch (Exception ex)
    {
        return StatusCode(500, $"Erreur lors de la récupération des services AI Search : {ex.Message}");
    }
}

[HttpPost]
public async Task<IActionResult> CreateResourceGroup(string resourceGroupName, string location)
{
    try
    {
        await _resourceGroupService.CreateResourceGroupAsync(_subscriptionId, resourceGroupName, location);

        // ✅ Enregistrer le groupe créé comme groupe global sélectionné
        HttpContext.Session.SetString("SelectedRG", resourceGroupName);
        HttpContext.Session.SetString("ResourceGroupSelected", "true");  

        Console.WriteLine($"Groupe de ressources '{resourceGroupName}' créé avec succès dans la région '{location}'.");

        return RedirectToAction("Dashboard", "Home");
    }
    catch (Exception ex)
    
    {
        TempData["ErrorMessage"] = $"Erreur lors de la création du groupe de ressources : {ex.Message}";
        
        Console.WriteLine("ErrorMessage");
        return RedirectToAction("Dashboard", "Home");
    }
}

[HttpPost]
public IActionResult SelectResourceGroup(string selectedResourceGroup)
{
    HttpContext.Session.SetString("SelectedRG", selectedResourceGroup); // Stocker le nom du groupe
    HttpContext.Session.SetString("ResourceGroupSelected", "true");     // Indiquer qu'un groupe a été sélectionné

    Console.WriteLine($"Groupe de ressources '{selectedResourceGroup}' sélectionné avec succès.");

    return RedirectToAction("Dashboard", "Home");
}

[HttpGet]
public async Task<IActionResult> GetAllLogicAppsStandard()
{
    try
    {
        var logicApps = await _logicAppStandardService.GetAllLogicAppsStandardAsync();

        var result = logicApps.Select(app => new
        {
            name = app.Data.Name,
            resourceGroup = app.Data.Id.ResourceGroupName,
            location = app.Data.Location,
            kind = app.Data.Kind
        });

        return Json(result);
    }
    catch (Exception ex)
    {
        return StatusCode(500, $"Erreur lors de la récupération des Logic Apps Standard : {ex.Message}");
    }
}


        [HttpPost]
        public IActionResult SelectKeyVault(string selectedKeyVault)
        {
            if (!string.IsNullOrEmpty(selectedKeyVault))
            {
                HttpContext.Session.SetString("SelectedKeyVault", selectedKeyVault);
                HttpContext.Session.SetString("KeyVaultSelected", "true"); // Indicateur de succès
                Console.WriteLine($"Key Vault '{selectedKeyVault}' sélectionné avec succès.");
            }
            else
            {
                TempData["ErrorMessage"] = "Aucun Key Vault sélectionné.";
            }
            return RedirectToAction("Dashboard", "Home");
        }

    [HttpPost]
public IActionResult SelectOpenAi(string selectedOpenAiResource)
{
    if (!string.IsNullOrEmpty(selectedOpenAiResource))
    {
        
        HttpContext.Session.SetString("SelectedOpenAiName", selectedOpenAiResource);
        HttpContext.Session.SetString("OpenAiResourceSelected", "true"); // Indicateur de succès
        Console.WriteLine($"Ressource OpenAI '{selectedOpenAiResource}' sélectionnée avec succès.");
        TempData["ResourceCreated"] = "true";
        return RedirectToAction("Dashboard", "Home");
    }
    TempData["ErrorMessage"] = "Veuillez sélectionner une ressource OpenAI.";
    return RedirectToAction("Result");
}

   [HttpGet]
    public IActionResult SelectKeyVault()
    {
        return View();
    }

 [HttpPost]
[ValidateAntiForgeryToken]
public IActionResult SaveSelectedLogicAppStandard(string selectedLogicAppName)
{
            if (!string.IsNullOrEmpty(selectedLogicAppName))
            {
                HttpContext.Session.SetString("SelectedLogicAppStandard", selectedLogicAppName);
                HttpContext.Session.SetString("LogicAppStandardSelected", "true"); // Indicateur de succès
                Console.WriteLine($"Logic App Standard '{selectedLogicAppName}' sélectionnée avec succès.");
    }
            else
            {
                TempData["ErrorMessage"] = "Veuillez sélectionner une Logic App Standard valide.";
            }
    return RedirectToAction("ListLogicAppsStandard"); // Ou ta vue où tu veux revenir après la sélection
}
   
 [HttpGet]
    public IActionResult ListLogicAppsStandard()
    {
        return View();
    }
    // récupérer la liste des RG
    [HttpGet]
    public async Task<IActionResult> GetResourceGroups()
    {
        try
        {
            var groupNames = await _resourceGroupService.GetResourceGroupsAsync(_subscriptionId);
            return Json(groupNames);
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Erreur lors de la récupération des groupes de ressources : {ex.Message}");
        }
    }
[HttpPost]
public async Task<IActionResult> CreateIndex(string indexName,string serviceName)
{
    var credential = new DefaultAzureCredential();
    var armClient = new ArmClient(credential);
    var subscription = armClient.GetSubscriptionResource(new ResourceIdentifier($"/subscriptions/{_subscriptionId}"));
    var rgName = HttpContext.Session.GetString("SelectedRG") ?? "kawtarRG"; // valeur par défaut
    var resourceGroupId = ResourceGroupResource.CreateResourceIdentifier(_subscriptionId, rgName);

    var resourceGroup = _client.GetResourceGroupResource(resourceGroupId);

    

    var searchService = await resourceGroup.GetSearchServices().GetAsync(serviceName);
    var endpoint = $"https://{searchService.Value.Data.Name}.search.windows.net";
    var keys = await searchService.Value.GetAdminKeyAsync();
    var apiKey = keys.Value.PrimaryKey;

    await _aiSearchService.CreateSearchIndex(searchService.Value, apiKey, indexName, serviceName);
    await _aiSearchService.AddSemanticConfigurationAsync(indexName, apiKey, endpoint);

    HttpContext.Session.SetString("IndexCreated", "true");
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
{
    var selectedOpenAiName = HttpContext.Session.GetString("SelectedOpenAiName");
    ViewBag.SelectedOpenAiName = selectedOpenAiName;
    
    return View();
}



        [HttpPost]
    public async Task<IActionResult> CreateLogicApp( string logicAppName, string location)
    {

        try
        {
            await _logicAppService.CreateLogicApp(logicAppName, location);
            HttpContext.Session.SetString("CreatedLogicApp", logicAppName); // Stocker le nom de la Logic App Standard
            HttpContext.Session.SetString("LogicAppCreated", "true"); // Indicateur de succès
            TempData["LogicAppCreatedSuccess"] = "true";
            Console.WriteLine($"Logic App '{logicAppName}' created successfully .");
            return RedirectToAction("dashboard", "Home");
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Erreur lors de la création de la Logic App : {ex.Message}");
        }
    }
    [HttpGet]
public IActionResult ConfigureSharePoint()
{
    return View();
}
[HttpPost]
[ValidateAntiForgeryToken]
public IActionResult ConfigureSharePoint(string siteId, string listId)
{
    if (string.IsNullOrWhiteSpace(siteId) || string.IsNullOrWhiteSpace(listId))
    {
        TempData["ErrorMessage"] = "Veuillez renseigner les deux identifiants.";
        return View();
    }

    HttpContext.Session.SetString("SharePointSiteId", siteId);
    HttpContext.Session.SetString("SharePointListId", listId);
    Console.WriteLine($"✅ SiteId: {siteId}");
    Console.WriteLine($"✅ ListId: {listId}");
    HttpContext.Session.SetString("SharePointConfigured", "true");
    return RedirectToAction("Dashboard", "Home");
}

[HttpGet]
public async Task<IActionResult> GetAllKeyVaults()
{
    try
    {
        var keyVaults = new List<string>();
        var subscription = _client.GetSubscriptionResource(new ResourceIdentifier($"/subscriptions/{_subscriptionId}"));
        var resourceGroups = subscription.GetResourceGroups();

        await foreach (var rg in resourceGroups)
        {
            var vaults = rg.GetGenericResourcesAsync(filter: "resourceType eq 'Microsoft.KeyVault/vaults'");

            await foreach (var vault in vaults)
            {
                keyVaults.Add($"{vault.Data.Name} (RG: {rg.Data.Name})");
            }
        }

        return Json(keyVaults);
    }
    catch (Exception ex)
    {
        return StatusCode(500, $"Erreur lors de la récupération des Key Vaults : {ex.Message}");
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



     public async Task<IActionResult> CreateLogicAppStandard(string logicAppName, string location, string storageAccountName, string appServicePlanName)
    {

            try
            {
                await _logicAppStandardService.CreateLogicAppStandard(logicAppName, storageAccountName, appServicePlanName);
                HttpContext.Session.SetString("SelectedLogicAppStandard", logicAppName); // Stocker le nom de la Logic App Standard
                HttpContext.Session.SetString("LogicAppStandardCreated", "true"); // Indicateur de succès
                Console.WriteLine($"Logic App Standard '{logicAppName}' created successfully with storage account '{storageAccountName}' and app service plan '{appServicePlanName}'.");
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
        [HttpGet]
public async Task<IActionResult> SelectResourceGroup()
{
    var groupNames = await _resourceGroupService.GetResourceGroupsAsync(_subscriptionId);
    return View(groupNames);
}

 
[HttpGet]
public async Task<IActionResult> GetAllBlobStorages()
{
    try
    {
        var blobStorages = await _blobStorageService.GetAllBlobStorageAccountsAsync(_subscriptionId);

        var result = blobStorages.Select(b => new
        {
            Name = b.Data.Name,
            ResourceGroup = b.Data.Id.ResourceGroupName,
            Location = b.Data.Location,
            Sku = b.Data.Sku.Name.ToString()
        });

        return Json(result);
    }
    catch (Exception ex)
    {
        return StatusCode(500, $"Erreur lors de la récupération des Blob Storages : {ex.Message}");
    }
}
[HttpPost]
public IActionResult SelectBlobStorageResource(string selectedBlobStorage)
{
    if (string.IsNullOrEmpty(selectedBlobStorage))
    {
        TempData["ErrorMessage"] = "Veuillez sélectionner un compte de stockage.";
        return RedirectToAction("dashboard", "Home"); 
    }

    HttpContext.Session.SetString("SelectedBlobStorage", selectedBlobStorage);
    HttpContext.Session.SetString("BlobStorageSelected", "true"); // Indicateur de succès
    Console.WriteLine($"Blob Storage '{selectedBlobStorage}' sélectionné avec succès.");
    return RedirectToAction("dashboard", "Home"); 
}
        [HttpGet]
        public async Task<IActionResult> GetAllAppServicePlans()
        {
            try
            {
                var plans = await _appServicePlanService.GetAllAppServicePlansAsync(_subscriptionId);
                var result = plans.Select(p => new
                {
                    Name = p.Data.Name,
                    ResourceGroup = p.Data.Id.ResourceGroupName,
                    Location = p.Data.Location,
                    Sku = p.Data.Sku?.Name
                });

                return Json(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Erreur lors de la récupération des App Service Plans : {ex.Message}");
            }
        }
[HttpPost]
public IActionResult SelectAppServicePlan(string selectedAppServicePlan)
{
    if (string.IsNullOrEmpty(selectedAppServicePlan))
    {
        TempData["ErrorMessage"] = "Veuillez sélectionner un App Service Plan.";
        return RedirectToAction("dashboard", "Home"); 
    }

    HttpContext.Session.SetString("SelectedAppServicePlan", selectedAppServicePlan);
    HttpContext.Session.SetString("AppServicePlanSelected", "true"); // Indicateur de succès
    Console.WriteLine($"App Service Plan '{selectedAppServicePlan}' sélectionné avec succès.");
    return RedirectToAction("dashboard", "Home"); 
}

[HttpGet]
public IActionResult ListAppServicePlans()
{
    return View();
}

[HttpGet]
public IActionResult ListBlobStorages()
{
    return View();
}
[HttpPost]
public IActionResult SelectAISearchResource(string selectedAISearchResource)
{
    if (string.IsNullOrEmpty(selectedAISearchResource))
    {
        TempData["ErrorMessage"] = "Veuillez sélectionner une ressource Azure AI Search.";
        return RedirectToAction("dashboard", "Home"); 
    }

    // Stocker dans la session
    HttpContext.Session.SetString("SelectedAISearchResource", selectedAISearchResource);
    HttpContext.Session.SetString("AISearchResourceSelected", "true"); // Indicateur de succès
    HttpContext.Session.SetString("SelectedAISearchName", selectedAISearchResource); // Pour l’utiliser dans la vue
    Console.WriteLine($"Ressource Azure AI Search '{selectedAISearchResource}' sélectionnée avec succès.");
    return RedirectToAction("dashboard", "Home"); // Redirige vers la page de tableau de bord
}

 [HttpGet]
        public IActionResult CreateLogicAppStandard()
        {
            return View();
        }
         [HttpGet]
        public IActionResult ListAISearchResources()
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
