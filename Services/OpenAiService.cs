using System.Net.Http.Headers;
using System.Text;
using Azure.Core;
using Azure.Identity;
using Azure.ResourceManager;
using Azure.ResourceManager.CognitiveServices;
using Azure.ResourceManager.CognitiveServices.Models;
using Azure.ResourceManager.Resources;
using Azure.Security.KeyVault.Secrets;
using Newtonsoft.Json;

public class OpenAiService : IAIOpenAiService
{
    public async Task CreateAzureOpenAi(ResourceGroupResource resourceGroup, string serviceName, string sku, string location)
    {   var openAiAccountData = new CognitiveServicesAccountData(location)
    {
        Sku = new CognitiveServicesSku(sku),
        Kind = "OpenAI"
    };

    // Créer ou mettre à jour le service OpenAI
    await resourceGroup.GetCognitiveServicesAccounts().CreateOrUpdateAsync(
        Azure.WaitUntil.Completed,
        serviceName,
        openAiAccountData);

    // Récupérer la clé API de la ressource OpenAI
    var apiKey = await GetOpenAIKey(resourceGroup, serviceName);

    // Récupérer l'endpoint du service OpenAI
    var cognitiveService = await resourceGroup.GetCognitiveServicesAccounts().GetAsync(serviceName);
    string endpoint = cognitiveService.Value.Data.Properties.Endpoint;
    


        
    }

    public async Task<string> DeployOpenAIModel(ResourceGroupResource resourceGroup, string serviceName, string deploymentName, string modelName, string modelVersion)
{
    string subscriptionId = "**************************************";
    resourceGroup = await resourceGroup.GetAsync();
    string resourceGroupName = resourceGroup.Data.Name;

    var tokenCredential = new DefaultAzureCredential();
    var token = await tokenCredential.GetTokenAsync(
        new Azure.Core.TokenRequestContext(
            new[] { "https://management.azure.com/.default" }));

    using var httpClient = new HttpClient();
    httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);

    var deploymentData = new
    {
        properties = new
        {
            model = new
            {
                format = "OpenAI",
                name = modelName,
                version = modelVersion
            }
        }
    };

    var jsonContent = new StringContent(JsonConvert.SerializeObject(deploymentData), Encoding.UTF8, "application/json");

    string requestUrl = $"https://management.azure.com/subscriptions/{subscriptionId}/resourceGroups/{resourceGroupName}/providers/Microsoft.CognitiveServices/accounts/{serviceName}/deployments/{deploymentName}?api-version=2023-05-01";

    var response = await httpClient.PutAsync(requestUrl, jsonContent);
    string result = await response.Content.ReadAsStringAsync();

    if (response.IsSuccessStatusCode)
    {
        Console.WriteLine("✅ Modèle déployé avec succès !");
        return "Modèle déployé avec succès !";
    }
    else
    {
        Console.WriteLine($"❌ Erreur lors du déploiement : {result}");
        return $"Erreur lors du déploiement : {result}";
    }
    }

    public async Task<List<CognitiveServicesAccountResource>> GetAllOpenAiResourcesAsync(string subscriptionId)
{
    var credential = new DefaultAzureCredential();
    var armClient = new ArmClient(credential);
    var subscription = armClient.GetSubscriptionResource(new ResourceIdentifier($"/subscriptions/{subscriptionId}"));

    var openAiResources = new List<CognitiveServicesAccountResource>();

    await foreach (var rg in subscription.GetResourceGroups().GetAllAsync())
    {
        await foreach (var csAccount in rg.GetCognitiveServicesAccounts().GetAllAsync())
        {
            if (csAccount.Data.Kind.Equals("OpenAI", StringComparison.OrdinalIgnoreCase))
            {
                openAiResources.Add(csAccount);
            }
        }
    }

    return openAiResources;
}


    public async Task<string> GetOpenAIKey(ResourceGroupResource resourceGroup, string serviceName)
    {
        try
        {
            var cognitiveService = await resourceGroup.GetCognitiveServicesAccounts().GetAsync(serviceName);
            var keys = await cognitiveService.Value.GetKeysAsync();
            return keys.Value.Key1;
        }
        catch (Exception ex)
        {
            throw new Exception($"Erreur lors de la récupération de la clé API : {ex.Message}");
        }

    }
}