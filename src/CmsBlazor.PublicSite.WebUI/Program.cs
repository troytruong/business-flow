using CmsBlazor.PublicSite.WebUI.Components;
using CmsBlazor.PublicSite.WebUI.Endpoints;
using CmsBlazor.PublicSite.WebUI.Options;
using CmsBlazor.PublicSite.WebUI.Services;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddAuthorization();
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, options =>
    {
        // Without an explicit name, this defaults to ".AspNetCore.Cookies" -- the same default
        // BackOffice.WebUI uses. Cookies are scoped by (name, domain, path) only, never by port,
        // so both apps sharing "localhost" as their host would silently overwrite each other's
        // session cookie in the same browser (logging into one would sign the other out).
        options.Cookie.Name = ".CmsBlazor.PublicSite.Auth";
        options.LoginPath = "/login";
        options.AccessDeniedPath = "/login";
        options.ExpireTimeSpan = TimeSpan.FromHours(2);
        options.SlidingExpiration = true;
    });

builder.Services.Configure<CmsApiOptions>(builder.Configuration.GetSection("CmsApi"));
builder.Services.Configure<PartnerOptions>(builder.Configuration.GetSection("Partner"));

var cmsApiOptions = builder.Configuration.GetSection("CmsApi").Get<CmsApiOptions>() ?? new CmsApiOptions();

// Named (not typed) client for PartnerTokenClient -- it's a singleton with its own cached token,
// so it can't use AddHttpClient<TClient>() (that registers the typed client as transient).
builder.Services.AddHttpClient(HttpClientNames.Identity, client =>
{
    client.BaseAddress = new Uri(cmsApiOptions.IdentityBaseUrl);
});
builder.Services.AddSingleton<PartnerTokenClient>();

builder.Services.AddHttpClient<ConsumerAuthApiClient>(client =>
{
    client.BaseAddress = new Uri(cmsApiOptions.IdentityBaseUrl);
});
builder.Services.AddHttpClient<PublicSiteApiClient>(client =>
{
    client.BaseAddress = new Uri(cmsApiOptions.PublicSiteBaseUrl);
});

builder.Services.AddScoped<CurrentConsumerAccessor>();
builder.Services.AddScoped<EstimationExportRealtimeClient>();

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

app.UseAuthentication();
app.UseAuthorization();

app.UseAntiforgery();

app.MapAccountEndpoints();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
