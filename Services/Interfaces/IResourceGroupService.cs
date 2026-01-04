using Azure.ResourceManager.Resources;

namespace MonApplicationAzure.Services.Interfaces
{
    public interface IResourceGroupService
    {
        Task<ResourceGroupResource> GetResourceGroupAsync(string subscriptionId, string resourceGroupName);
        Task CreateResourceGroupAsync(string subscriptionId, string resourceGroupName, string location);
        Task<List<string>> GetResourceGroupsAsync(string subscriptionId);
    }
}
