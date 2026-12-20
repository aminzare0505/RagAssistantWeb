using RagAssistant.Client;
using RagAssistant.Web.Authentication;
using RagAssistant.Web.Chat;
using RagAssistant.Web.Components;
using RagAssistant.Web.Account;
using RagAssistant.Web.Documents;
using RagAssistant.Web.Demo;
using RagAssistant.Web.Localization;
using RagAssistant.Web.Preferences;
using RagAssistant.Web.Seo;
using RagAssistant.Web.Tenancy;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Api:BaseUrl / Api:TimeoutSeconds (validated at startup) and the token-free refresh channel.
builder.Services.AddRagAssistantApiClient(builder.Configuration);

// Token custody, authentication use cases, bearer handler and authentication state.
// Must run after AddInteractiveServerComponents() so the framework's authentication state
// provider can be replaced.
builder.Services.AddRagAssistantAuthentication();

// Circuit-scoped tenant/workspace selection and discovery.
builder.Services.AddRagAssistantTenancy();

// Anonymous guest demo session state (separate protected session key) and demo use cases.
builder.Services.AddRagAssistantDemo();

// Circuit-scoped theme and language preferences (persisted in browser localStorage).
builder.Services.AddRagAssistantTheme();
builder.Services.AddRagAssistantLocalization();

// Request path for server-rendered document head metadata and configurable public base URL.
builder.Services.AddHttpContextAccessor();
builder.Services.AddRagAssistantSeo(builder.Configuration);

// Document use cases: wrap the circuit-scoped generated client; no HTTP in components.
builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddScoped<IOrganizationService, OrganizationService>();
builder.Services.AddScoped<IPlanUsageService, PlanUsageService>();
builder.Services.AddScoped<ISubscriptionService, SubscriptionService>();
builder.Services.AddScoped<ISubscriptionNotifier, SubscriptionNotifier>();
builder.Services.AddScoped<IDocumentUploadApi, DocumentUploadApi>();
builder.Services.AddScoped<IDocumentCatalogNotifier, DocumentCatalogNotifier>();
builder.Services.AddScoped<IDocumentService, DocumentService>();

// Chat use cases: paged reads via the generated client, answers via the SSE streaming client.
builder.Services.AddScoped<IChatService, ChatService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();

// The component endpoints are anonymous at the HTTP level on purpose: this application has no
// cookie/token authentication scheme reachable from a plain HTTP request (the tokens live in the
// circuit-scoped store) and prerendering is disabled, so the HTTP response only contains the
// application shell. Authorization is enforced inside the circuit by AuthorizeRouteView, which
// redirects anonymous users to /login. Without AllowAnonymous() the authorization middleware would
// try to challenge an unauthenticated HTTP request and fail because no authentication scheme exists.
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AllowAnonymous();

// Published only when a verified public base URL is configured; avoids emitting invented URLs.
app.MapGet("/sitemap.xml", (SeoService seo) =>
{
    var xml = seo.BuildSitemapXml();

    if (xml is null)
    {
        return Results.Text(
            "Sitemap not published: configure Seo:PublicBaseUrl with the absolute public base URL.",
            "text/plain; charset=utf-8",
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }

    return Results.Text(xml, "application/xml; charset=utf-8");
});

app.Run();
