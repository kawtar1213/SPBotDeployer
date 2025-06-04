using System.Net.Http.Headers;
using System.Text;
using Azure.Identity;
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

    // Enregistrer la clé API, l'endpoint et le nom de la ressource dans Azure Key Vault
    await StoreOpenAIServiceKeysInKeyVault(serviceName, apiKey, endpoint);

        
    }

    public async Task<string> DeployOpenAIModel(ResourceGroupResource resourceGroup, string serviceName, string deploymentName, string modelName, string modelVersion)
{
    string subscriptionId = "a2563a3f-cddd-4ce9-aa83-20a92d6027ce";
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

   

    public async Task<string> StoreOpenAIServiceKeysInKeyVault(string serviceName, string apiKey, string endpoint)
    {   var keyVaultUrl = "https://ennasserkeyvault.vault.azure.net/";
    var credential = new DefaultAzureCredential();
    var client = new SecretClient(new Uri(keyVaultUrl), credential);

    // Enregistrer la clé API
    await client.SetSecretAsync(new KeyVaultSecret($"{serviceName}-apiKey", apiKey));

    // Enregistrer l'endpoint
    await client.SetSecretAsync(new KeyVaultSecret($"{serviceName}-endpoint", endpoint));

    // Enregistrer le nom du service
    await client.SetSecretAsync(new KeyVaultSecret($"{serviceName}-serviceName", serviceName));

    Console.WriteLine($"Clé API, endpoint et nom de la ressource pour {serviceName} enregistrés avec succès dans Key Vault.");
    
    return $"Keys and endpoint for {serviceName} successfully stored in Key Vault.";
    }

    public async Task<string> GetOpenAIKey(ResourceGroupResource resourceGroup, string serviceName)
    {    try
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