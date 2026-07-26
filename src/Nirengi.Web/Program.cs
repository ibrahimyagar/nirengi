using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Nirengi.Web;
using Nirengi.Web.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

var apiBase = builder.Configuration["ApiBaseUrl"]
    ?? "http://localhost:8080/";
var apiKey = builder.Configuration["ApiKey"];

builder.Services.AddScoped(_ =>
{
    var client = new HttpClient { BaseAddress = new Uri(apiBase) };
    if (!string.IsNullOrWhiteSpace(apiKey))
        client.DefaultRequestHeaders.TryAddWithoutValidation("X-Api-Key", apiKey);
    return client;
});
builder.Services.AddScoped<NirengiApiClient>();

await builder.Build().RunAsync();
