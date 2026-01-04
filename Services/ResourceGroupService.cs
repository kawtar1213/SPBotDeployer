using Azure;
using Azure.Core;
using Azure.Identity;
using Azure.ResourceManager;
using Azure.ResourceManager.Resources;
using Microsoft.Extensions.Logging;
using MonApplicationAzure.Services.Interfaces;

namespace MonApplicationAzure.Services
{
    public class ResourceGroupService : IResourceGroupService
    {
        private readonly ArmClient _armClient;
        private readonly ILogger<ResourceGroupService> _logger;

        public ResourceGroupService(ILogger<ResourceGroupService> logger)
        {
            _armClient = new ArmClient(new DefaultAzureCredential());
            _logger = logger;
        }

        public async Task<ResourceGroupResource> GetResourceGroupAsync(string subscriptionId, string resourceGroupName)
        {
            var resourceGroupId = ResourceGroupResource.CreateResourceIdentifier(subscriptionId, resourceGroupName);
            return await Task.FromResult(_armClient.GetResourceGroupResource(resourceGroupId));
        }

        public async Task CreateResourceGroupAsync(string subscriptionId, string resourceGroupName, string location)
        {
            var subscription = _armClient.GetSubscriptionResource(new ResourceIdentifier($"/subscriptions/{subscriptionId}"));
            var rgData = new ResourceGroupData(location);
            await subscription.GetResourceGroups().CreateOrUpdateAsync(WaitUntil.Completed, resourceGroupName, rgData);
            _logger.LogInformation($"Resource Group '{resourceGroupName}' created in location '{location}'.");
        }

        public async Task<List<string>> GetResourceGroupsAsync(string subscriptionId)
        {
            var subscription = _armClient.GetSubscriptionResource(new ResourceIdentifier($"/subscriptions/{subscriptionId}"));
            var resourceGroups = new List<ResourceGroupResource>();
            await foreach (var resourceGroup in subscription.GetResourceGroups().GetAllAsync())
            {
                resourceGroups.Add(resourceGroup);
            }
            return resourceGroups.Select(rg => rg.Data.Name).ToList();
        }
        
    }
}
