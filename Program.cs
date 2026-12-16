
using BlazorApp.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

namespace BlazorApp
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebAssemblyHostBuilder.CreateDefault(args);

            builder.RootComponents.Add<App>("#app");
            builder.RootComponents.Add<HeadOutlet>("head::after");

            builder.Services.AddHttpClient("MonAPI", client =>
            {
                client.BaseAddress = new Uri("https://localhost:7151/");
            });

            builder.Services.AddAuthorizationCore();

            builder.Services.AddScoped<TokenService>();
            builder.Services.AddScoped<CustomAuthStateProvider>();

            builder.Services.AddScoped<AuthenticationStateProvider>(
                provider => provider.GetRequiredService<CustomAuthStateProvider>());

            builder.Services.AddScoped<AuthService>();

            builder.Services.AddScoped(sp => new HttpClient
            {
                BaseAddress = new Uri(builder.HostEnvironment.BaseAddress)
            });

            await builder.Build().RunAsync();
        }
    }
}
