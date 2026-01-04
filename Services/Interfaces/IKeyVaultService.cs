using Azure.ResourceManager.KeyVault;
using Azure.ResourceManager.Resources;

public interface IKeyVaultService
{
   Task<KeyVaultResource> CreateKeyVaultAsync(ResourceGroupResource resourceGroup, string keyVaultName,string sku, string location);
   
}