using MediaLib.Web.Client.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

var apiUrl = builder.Configuration["ApiBaseUrl"]
             ?? throw new InvalidOperationException("ApiBaseUrl manquant dans wwwroot/appsettings.json.");

builder.Services.AddAuthorizationCore();

// Singletons : dans WebAssembly il n'y a qu'un seul "scope", et le handler HTTP
// vit dans un scope séparé. Singleton garantit une seule instance partagée.
builder.Services.AddSingleton<TokenStore>();
builder.Services.AddSingleton<AuthService>();
builder.Services.AddSingleton<AuthenticationStateProvider, JwtAuthenticationStateProvider>();
builder.Services.AddTransient<BearerHandler>();

builder.Services.AddHttpClient("AuthApi", c => c.BaseAddress = new Uri(apiUrl));
builder.Services.AddHttpClient("Api", c => c.BaseAddress = new Uri(apiUrl))
                .AddHttpMessageHandler<BearerHandler>();

// HttpClient injectable directement dans les pages (@inject HttpClient Http)
builder.Services.AddScoped(sp => sp.GetRequiredService<IHttpClientFactory>().CreateClient("Api"));
builder.Services.AddScoped<MediaLibApi>();
await builder.Build().RunAsync();