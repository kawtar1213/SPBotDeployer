using System.Threading.Tasks;
using Azure.ResourceManager.Resources;
using Azure.ResourceManager.Storage;

namespace MonApplicationAzure.Services.Interfaces
{
    public interface IBlobStorageService
    {
        Task CreateBlobStorageAccountAsync(ResourceGroupResource resourceGroup, string storageAccountName, string location);
        Task<List<StorageAccountResource>> GetAllBlobStorageAccountsAsync(string subscriptionId);

    }
}
