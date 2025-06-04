using Microsoft.Identity.Web;
using Azure.Identity;
using Azure.ResourceManager;
using Microsoft.Extensions.Options;
using static MonApplicationAzure.Controllers.ResourceController;
using MonApplicationAzure.Services.Interfaces;
using MonApplicationAzure.Services;

var builder = WebApplication.CreateBuilder(args);

// Authentification Entra ID
builder.Services.AddAuthentication(Microsoft.AspNetCore.Authentication.OpenIdConnect.OpenIdConnectDefaults.AuthenticationScheme)
    .AddMicrosoftIdentityWebApp(builder.Configuration.GetSection("AzureAd"));

// Razor & MVC
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

// 📦 Configuration AzureSettings
builder.Services.Configure<AzureSettings>(builder.Configuration.GetSection("AzureSettings"));

// ⚙️ ArmClient
builder.Services.AddSingleton(new ArmClient(new DefaultAzureCredential()));

// 🧠 Enregistrement des services
builder.Services.AddScoped<IAISearchService, AISearchService>();
builder.Services.AddScoped<IAIOpenAiService, OpenAiService>();
builder.Services.AddScoped<IKeyVaultService, KeyVaultService>();
builder.Services.AddScoped<IBlobStorageService, BlobStorageService>();
builder.Services.AddScoped<IAppServicePlanService, AppServicePlanService>();

// ✅ ILogicAppService avec injection de string via AzureSettings
builder.Services.AddScoped<ILogicAppService>(provider =>
{
    var azureSettings = provider.GetRequiredService<IOptions<AzureSettings>>().Value;
    var armClient = provider.GetRequiredService<ArmClient>();
    if (string.IsNullOrEmpty(azureSettings.SubscriptionId))
    {
        throw new ArgumentNullException(nameof(azureSettings.SubscriptionId), "SubscriptionId cannot be null or empty.");
    }

    return new LogicAppService(azureSettings.SubscriptionId, azureSettings.ResourceGroupName, armClient);
});



builder.Services.AddSingleton<ILogicAppStandardService>(provider =>
{
    var subscriptionId = "a2563a3f-cddd-4ce9-aa83-20a92d6027ce";
    var resourceGroupName = "kawtarRG";
    var credential = new DefaultAzureCredential();
    var armClient = new ArmClient(credential);

    return new LogicAppStandardService(subscriptionId, resourceGroupName, armClient);
});

var app = builder.Build();

app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapRazorPages();

app.Run();
