using Azure;
using Azure.Core;
using Azure.ResourceManager;
using Azure.ResourceManager.Resources;
using Azure.ResourceManager.Storage;
using Azure.ResourceManager.Storage.Models;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using MonApplicationAzure.Services.Interfaces;

namespace MonApplicationAzure.Services
{
    public class BlobStorageService : IBlobStorageService
    {
        private readonly ArmClient _client;

        public BlobStorageService(ArmClient client)
        {
            _client = client;
        }
        public async Task CreateBlobStorageAccountAsync(ResourceGroupResource resourceGroup, string storageAccountName, string location)
        {
            var storageCollection = resourceGroup.GetStorageAccounts();

            bool exists = await storageCollection.ExistsAsync(storageAccountName);
            if (exists)
            {
                Console.WriteLine($"Le compte de stockage '{storageAccountName}' existe déjà.");
                return;
            }

            var storageData = new StorageAccountCreateOrUpdateContent(
                new StorageSku(StorageSkuName.StandardLrs),
                StorageKind.StorageV2,
                location
            )
            {
                AccessTier = StorageAccountAccessTier.Hot,
                AllowBlobPublicAccess = true  // Permet l'accès public aux blobs
            };

            var operation = await storageCollection.CreateOrUpdateAsync(WaitUntil.Completed, storageAccountName, storageData);

            if (operation.HasCompleted && operation.Value != null)
            {
                Console.WriteLine($"Compte de stockage '{storageAccountName}' créé avec succès.");

                // Récupérer le compte de stockage
                var storageAccount = operation.Value;

                // Créer un client BlobServiceClient pour accéder au compte de stockage
                var keys = storageAccount.GetKeysAsync();
                string? key = null;

                await foreach (var storageKey in keys)
                {
                    key = storageKey.Value;
                    break; // Récupérer uniquement la première clé
                }

                if (key == null)
                {
                    throw new InvalidOperationException("Impossible de récupérer les clés du compte de stockage.");
                }

                // Construct the BlobServiceClient using the account name and key
                var blobServiceClient = new BlobServiceClient(
                    new Uri($"https://{storageAccount.Data.Name}.blob.core.windows.net"),
                    new Azure.Storage.StorageSharedKeyCredential(storageAccount.Data.Name, key)
                );

                // Définir le nom du conteneur
                string containerName = "documents";

                // Créer un conteneur
                var containerClient = blobServiceClient.GetBlobContainerClient(containerName);

                // Créer le conteneur avec le niveau d'accès public
                var containerCreateResponse = await containerClient.CreateIfNotExistsAsync(PublicAccessType.Blob);

                // Vérification du succès de la création du conteneur
                if (containerCreateResponse != null)
                {
                    Console.WriteLine($"Conteneur '{containerName}' créé avec succès avec un accès anonyme pour les blobs.");
                }
                else
                {
                    Console.WriteLine($"Erreur lors de la création du conteneur '{containerName}'.");
                }
            }
            else
            {
                Console.WriteLine($"Erreur lors de la création du compte de stockage '{storageAccountName}'.");
            }
        }
        
        
        public async Task<List<StorageAccountResource>> GetAllBlobStorageAccountsAsync(string subscriptionId)
        {
            var results = new List<StorageAccountResource>();
            var subscription = _client.GetSubscriptionResource(new ResourceIdentifier($"/subscriptions/{subscriptionId}"));
            var resourceGroups = subscription.GetResourceGroups();

            await foreach (var rg in resourceGroups)
            {
                var storageAccounts = rg.GetStorageAccounts();
                await foreach (var account in storageAccounts)
                {
                    results.Add(account);
                }
            }

            return results;
        }
    }
}
