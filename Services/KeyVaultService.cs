using Azure;
using Azure.ResourceManager;
using Azure.ResourceManager.KeyVault;
using Azure.ResourceManager.KeyVault.Models;
using Azure.ResourceManager.Resources;

public class KeyVaultService : IKeyVaultService
{
    private readonly ArmClient _client;

    public KeyVaultService(ArmClient client)
    {
        _client = client;
    }

    async Task<KeyVaultResource> IKeyVaultService.CreateKeyVaultAsync(ResourceGroupResource resourceGroup, string keyVaultName,string sku, string location)
    {
        try
        {
            Console.WriteLine("Début de la création du Key Vault...");
            var keyVaultCollection = resourceGroup.GetKeyVaults();

            Console.WriteLine("Récupération du Tenant ID...");
            string? tenantId = null;
            await foreach (var tenant in _client.GetTenants().GetAllAsync())
            {
                tenantId = tenant.Data.TenantId?.ToString();
                break; // Première valeur trouvée
            }

            if (string.IsNullOrEmpty(tenantId))
            {
                Console.WriteLine("Erreur : le Tenant ID est null ou vide.");
                throw new InvalidOperationException("Tenant ID cannot be null or empty.");
            }

            Console.WriteLine($"Tenant ID récupéré : {tenantId}");
            Console.WriteLine("Construction des paramètres du Key Vault...");

            var parameters = new KeyVaultCreateOrUpdateContent(
                location,
                new KeyVaultProperties(Guid.Parse(tenantId), new KeyVaultSku(KeyVaultSkuFamily.A, KeyVaultSkuName.Standard))
                {
                    EnabledForDeployment = true,
                    EnabledForDiskEncryption = true,
                    EnabledForTemplateDeployment = true,
                    AccessPolicies = { }
                }
            );

            Console.WriteLine("Envoi de la requête de création...");
            var operation = await keyVaultCollection.CreateOrUpdateAsync(WaitUntil.Completed, keyVaultName, parameters);
            Console.WriteLine($"Key Vault '{keyVaultName}' créé avec succès à l'emplacement : {location}");

            return operation.Value;
        }
        catch (RequestFailedException ex)
        {
            Console.WriteLine($"Erreur Azure (RequestFailedException) : {ex.Message}");
            Console.WriteLine($"Code : {ex.ErrorCode}, Status : {ex.Status}");
            throw;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Erreur inattendue : {ex.Message}");
            throw;
        }
    }
    
  
}
