using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Identity.Web;
using Microsoft.Identity.Web.UI;
using Azure.Identity;
using Azure.ResourceManager;
using MonApplicationAzure.Services;
using MonApplicationAzure.Models;
using Microsoft.Extensions.Options;
using AutomaticDeploymentApp.Models;
using MonApplicationAzure.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);

// ✅ Configuration Azure Settings
builder.Services.Configure<AzureSettings>(builder.Configuration.GetSection("AzureSettings"));

// ✅ Services Azure
builder.Services.AddSingleton(new ArmClient(new DefaultAzureCredential()));

// ✅ Enregistrement des services personnalisés
builder.Services.AddScoped<IAISearchService, AISearchService>();
builder.Services.AddScoped<IAIOpenAiService, OpenAiService>();
builder.Services.AddScoped<IKeyVaultService, KeyVaultService>();
builder.Services.AddScoped<IBlobStorageService, BlobStorageService>();
builder.Services.AddScoped<IAppServicePlanService, AppServicePlanService>();
builder.Services.AddScoped<IResourceGroupService, ResourceGroupService>();
builder.Services.AddScoped<IWebAppService, WebAppService>();
builder.Services.AddHttpClient<LogicAppActions>();

// ✅ Injection propre du LogicAppService
builder.Services.AddScoped<ILogicAppService, LogicAppService>(sp =>
{
    var settings = sp.GetRequiredService<IOptions<AzureSettings>>().Value;
    var armClient = sp.GetRequiredService<ArmClient>();
    var logicAppActions = sp.GetRequiredService<LogicAppActions>();

    if (string.IsNullOrEmpty(settings.SubscriptionId))
        throw new ArgumentNullException(nameof(settings.SubscriptionId), "SubscriptionId cannot be null or empty.");

    if (string.IsNullOrEmpty(settings.ResourceGroupName))
        throw new ArgumentNullException(nameof(settings.ResourceGroupName), "ResourceGroupName cannot be null or empty.");

    return new LogicAppService(settings.SubscriptionId, settings.ResourceGroupName, armClient, logicAppActions);
});

// ✅ Logic App Standard Service
builder.Services.AddSingleton<ILogicAppStandardService>(provider =>
{
    var subscriptionId = "a2563a3f-cddd-4ce9-aa83-20a92d6027ce";
    var resourceGroupName = "kawtarRG";
    var credential = new DefaultAzureCredential();
    var armClient = new ArmClient(credential);

    return new LogicAppStandardService(subscriptionId, resourceGroupName, armClient);
});

// ✅ Authentification Microsoft Entra ID (ancien Azure AD)
builder.Services.AddAuthentication(OpenIdConnectDefaults.AuthenticationScheme)
    .AddMicrosoftIdentityWebApp(builder.Configuration.GetSection("AzureAd"));

// ✅ UI + Razor
builder.Services.AddControllersWithViews().AddMicrosoftIdentityUI();
builder.Services.AddRazorPages();

// ✅ Configuration des sessions (⚠️ avant builder.Build())
builder.Services.AddDistributedMemoryCache(); // Session en mémoire
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// ✅ Construction de l'application
var app = builder.Build();

// ✅ Middleware du pipeline HTTP
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// ✅ Middleware de session (⚠️ après UseRouting, avant Auth)
app.UseSession();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapRazorPages();

app.Run();
