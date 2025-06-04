using System.Threading.Tasks;
using Azure.ResourceManager.Resources;

namespace MonApplicationAzure.Services.Interfaces
{
    public interface IBlobStorageService
    {
        Task CreateBlobStorageAccountAsync(ResourceGroupResource resourceGroup, string storageAccountName, string location);
    }
}
