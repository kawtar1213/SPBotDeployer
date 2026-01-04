using System.Text;
using Azure;
using Azure.Core;
using Azure.Identity;
using Azure.ResourceManager;
using Azure.ResourceManager.Resources;
using Azure.ResourceManager.Search;
using Azure.ResourceManager.Search.Models;
using Azure.Search.Documents.Indexes.Models;
using Azure.Security.KeyVault.Secrets;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

public class AISearchService : IAISearchService
{
    public async Task CreateAzureAISearch(ResourceGroupResource resourceGroup, string serviceName, string sku, string location)
    {
    var searchCollection = resourceGroup.GetSearchServices();
    var searchData = new SearchServiceData(location)
    {
        SkuName = SearchSkuName.Basic 
    };

    // Créer ou mettre à jour le service de recherche
    var operation = await searchCollection.CreateOrUpdateAsync(Azure.WaitUntil.Completed, serviceName, searchData);
    SearchServiceResource searchService = operation.Value;

    // Récupérer les clés d'administration du service de recherche
    var searchServiceKeys = await searchService.GetAdminKeyAsync();
    string primaryKey = searchServiceKeys.Value.PrimaryKey;
    string secondaryKey = searchServiceKeys.Value.SecondaryKey;

    // Endpoint du service de recherche
    string endpoint = searchService.Data.HostingMode == SearchServiceHostingMode.Default ? $"https://{serviceName}.search.windows.net" : string.Empty;

    // Enregistrer la clé API et l'endpoint dans Azure Key Vault
    await StoreSearchServiceKeysInKeyVault(serviceName, primaryKey, endpoint);

   
    
    
}
private async Task AddSemanticConfigurationAsync(string indexName, string apiKey, string endpoint)
{
    using var httpClient = new HttpClient();
    httpClient.DefaultRequestHeaders.Add("api-key", apiKey);

    // Étape 1 : Récupérer l'index existant
    var getUrl = $"{endpoint}/indexes/{indexName}?api-version=2023-07-01-Preview";
    var getResponse = await httpClient.GetAsync(getUrl);
    var indexJson = await getResponse.Content.ReadAsStringAsync();

    if (!getResponse.IsSuccessStatusCode)
    {
        Console.WriteLine("Erreur lors de la récupération de l'index : " + indexJson);
        return;
    }

    // Étape 2 : Désérialiser et ajouter la configuration sémantique
    try
    {
        dynamic indexDefinition = JsonConvert.DeserializeObject(indexJson) ?? new JObject();

        // Vérifiez si l'objet indexDefinition est null après la désérialisation
        if (indexDefinition == null)
        {
            Console.WriteLine("Erreur : L'index n'a pas pu être désérialisé correctement.");
            return;
        }

        // Créer la configuration sémantique en utilisant JObject pour éviter l'erreur de conversion
        var semanticConfig = new
        {
            defaultConfiguration = "my-semantic-config",
            configurations = new[]
            {
                new
                {
                    name = "my-semantic-config",
                    prioritizedFields = new
                    {
                        titleField = new { fieldName = "metadata_storage_name" } // Utilisation uniquement de titleField
                    }
                }
            }
        };

        // Convertir la configuration sémantique en JObject
        var semanticJToken = JObject.FromObject(semanticConfig);

        // Ajouter la configuration sémantique au indexDefinition
        indexDefinition["semantic"] = semanticJToken;

        string fullJson = JsonConvert.SerializeObject(indexDefinition, Formatting.Indented);

        // Étape 3 : PUT avec tout le corps
        var content = new StringContent(fullJson, Encoding.UTF8, "application/json");
        var putUrl = $"{endpoint}/indexes/{indexName}?api-version=2023-07-01-Preview";
        var putResponse = await httpClient.PutAsync(putUrl, content);

        if (putResponse.IsSuccessStatusCode)
        {
            Console.WriteLine("Configuration sémantique ajoutée avec succès.");
        }
        else
        {
            string error = await putResponse.Content.ReadAsStringAsync();
            Console.WriteLine($"StatusCode : {putResponse.StatusCode}");
            Console.WriteLine($"Erreur lors de l'ajout de la configuration sémantique : {error}");
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Erreur lors de la modification de l'index : {ex.Message}");
    }
}
public async Task<List<string>> GetAllAISearchServicesAsync(string subscriptionId)
{
    var credential = new DefaultAzureCredential();
    var client = new ArmClient(credential);

    var result = new List<string>();
    var subscription = client.GetSubscriptionResource(new ResourceIdentifier($"/subscriptions/{subscriptionId}"));
    var resourceGroups = subscription.GetResourceGroups();

    await foreach (var rg in resourceGroups)
    {
        var searchServices = rg.GetSearchServices();

        await foreach (var service in searchServices)
        {
            result.Add($"{service.Data.Name} (RG: {rg.Data.Name})");
        }
    }

    return result;
}

// Méthode pour stocker les informations du service de recherche dans Azure Key Vault
private async Task StoreSearchServiceKeysInKeyVault(string indexName, string apiKey, string endpoint)
{
    var keyVaultUrl = "**************************************";
    var credential = new DefaultAzureCredential();
    var client = new SecretClient(new Uri(keyVaultUrl), credential);

    // Enregistrer la clé API primaire
    await client.SetSecretAsync(new KeyVaultSecret($"{indexName}-primaryKey", apiKey));

    // Enregistrer l'endpoint
    await client.SetSecretAsync(new KeyVaultSecret($"{indexName}-endpoint", endpoint));

    // Enregistrer le nom de l'index
    await client.SetSecretAsync(new KeyVaultSecret($"{indexName}-indexName", indexName));

    Console.WriteLine($"Clé API, endpoint et nom d'index pour {indexName} enregistrés avec succès dans Key Vault.");
}

   

    Task IAISearchService.AddSemanticConfigurationAsync(string indexName, string apiKey, string endpoint)
    {
        return AddSemanticConfigurationAsync(indexName, apiKey, endpoint);
    }

public async Task<Task> CreateSearchIndex(SearchServiceResource searchService, string apiKey, string indexName,string serviceName)
{
    var searchIndexClient = new Azure.Search.Documents.Indexes.SearchIndexClient(
        new Uri($"https://{searchService.Data.Name}.search.windows.net"),
        new AzureKeyCredential(apiKey)
    );



    try
    {
        // Vérifier si l'index existe déjà
        var existingIndex = await searchIndexClient.GetIndexAsync(indexName);
        if (existingIndex != null)
        {
            Console.WriteLine($"L'index '{indexName}' existe déjà. Aucune création nécessaire.");
            return Task.CompletedTask;
        }
    }
    catch (RequestFailedException ex) when (ex.Status == 404)
    {
        // Index n'existe pas, on peut le créer
        Console.WriteLine($"Index '{indexName}' non trouvé. Création en cours...");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Erreur lors de la vérification de l'index : {ex.Message}");
        return Task.CompletedTask;
    }

    var definition = new SearchIndex(indexName)
    {
        Fields =
        {
            new SearchField("sharepointlink", SearchFieldDataType.String) { IsSearchable = true, IsFilterable = true, AnalyzerName = LexicalAnalyzerName.EnLucene },
            new SearchField("lastmodified", SearchFieldDataType.String) { IsSearchable = true, IsFilterable = true, AnalyzerName = LexicalAnalyzerName.EnLucene },
            new SearchField("lastmodifiedby", SearchFieldDataType.String) { IsSearchable = true, IsFilterable = true, AnalyzerName = LexicalAnalyzerName.EnLucene },
            new SearchField("created", SearchFieldDataType.String) { IsSearchable = true, IsFilterable = true, AnalyzerName = LexicalAnalyzerName.EnLucene },
            new SearchField("createdby", SearchFieldDataType.String) { IsSearchable = true, IsFilterable = true, AnalyzerName = LexicalAnalyzerName.EnLucene },
            new SearchField("metadata_storage_content_type", SearchFieldDataType.String) { IsSearchable = true, IsFacetable = true, AnalyzerName = LexicalAnalyzerName.EnLucene },
            new SearchField("metadata_storage_size", SearchFieldDataType.Int64) { IsFilterable = true },
            new SearchField("metadata_storage_last_modified", SearchFieldDataType.DateTimeOffset),
            new SearchField("metadata_storage_content_md5", SearchFieldDataType.String),
            new SearchField("metadata_storage_name", SearchFieldDataType.String) { IsSearchable = true, IsFilterable = true, AnalyzerName = LexicalAnalyzerName.EnLucene },
            new SearchField("metadata_storage_path", SearchFieldDataType.String) { IsSearchable = true, IsKey = true, AnalyzerName = LexicalAnalyzerName.EnLucene },
            new SearchField("metadata_storage_file_extension", SearchFieldDataType.String) { IsSearchable = true, IsFilterable = true, AnalyzerName = LexicalAnalyzerName.EnLucene },
            new SearchField("AzureSearch_NativeSoftDelete", SearchFieldDataType.Boolean),
            new SearchField("merged_content", SearchFieldDataType.String) { IsSearchable = true, AnalyzerName = LexicalAnalyzerName.EnLucene },
            new SearchField("text", SearchFieldDataType.Collection(SearchFieldDataType.String)),
            new SearchField("layoutText", SearchFieldDataType.Collection(SearchFieldDataType.String)),
            new SearchField("datebo", SearchFieldDataType.String) { IsSearchable = true, IsFilterable = true, AnalyzerName = LexicalAnalyzerName.EnLucene },
            new SearchField("sharepointid", SearchFieldDataType.String) { IsSearchable = true, IsFilterable = true, AnalyzerName = LexicalAnalyzerName.EnLucene }
        },
        Similarity = new BM25Similarity(),
    };

    try
    {
        await searchIndexClient.CreateIndexAsync(definition);
        Console.WriteLine("Index créé avec succès.");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Erreur lors de la création de l'index : {ex.Message}");
    }

    return Task.CompletedTask;
}


    Task IAISearchService.StoreSearchServiceKeysInKeyVault(string indexName, string apiKey, string endpoint)
    {
        return StoreSearchServiceKeysInKeyVault(indexName, apiKey, endpoint);
    }

    Task IAISearchService.CreateSearchIndex(SearchServiceResource searchService, string apiKey, string indexName,string serviceName)
    {
        return CreateSearchIndex(searchService, apiKey, indexName, serviceName);
    }
}