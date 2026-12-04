using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using VerbsIrregulars;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddScoped<VerbsIrregulars.Services.JsonStore>();
builder.Services.AddScoped<VerbsIrregulars.Services.Bloqueig>();
builder.Services.AddScoped<VerbsIrregulars.Services.Publicador>();

await builder.Build().RunAsync();
