
using BlazorApp.Models;
using System.Net.Http.Json;

namespace BlazorApp.Services
{
    public class AuthService(
        IHttpClientFactory httpClientFactory,
        TokenService tokenService,
        CustomAuthStateProvider authProvider)
    {
        private readonly HttpClient _http =
            httpClientFactory.CreateClient("MonAPI");

        private readonly TokenService _tokenService = tokenService;
        private readonly CustomAuthStateProvider _authProvider = authProvider;

        public async Task<bool> Login(string username, string password)
        {
            Console.WriteLine($"Username envoyé : [{username}]");
            Console.WriteLine($"Longueur du mot de passe : {password.Length}");
            var response = await _http.PostAsJsonAsync(
                "api/auth/login",
                new
                {
                    Username = username,
                    Password = password,
                    Audience = "BlazorApp"
                });

            if (!response.IsSuccessStatusCode)
            {
                var message = await response.Content.ReadAsStringAsync();

                Console.WriteLine($"Erreur API : {(int)response.StatusCode}");
                Console.WriteLine($"Réponse API : {message}");

                return false;
            }

            var result = await response.Content
                .ReadFromJsonAsync<TokenResponse>();

            if (result is null ||
                string.IsNullOrEmpty(result.Token) ||
                string.IsNullOrEmpty(result.RefreshToken))
                return false;

            await _tokenService.StoreTokens(
                result.Token,
                result.RefreshToken);

            Console.WriteLine("JWT enregistré.");
            Console.WriteLine($"JWT valide : {!TokenService.IsTokenExpired(result.Token)}");
            Console.WriteLine($"Nombre de claims : {TokenService.GetClaimsFromToken(result.Token).Count()}");

            _authProvider.MarkUserAsAuthenticated(result.Token);

            return true;

        }

        public async Task Logout()
        {
            await _tokenService.ClearTokens();

            _authProvider.MarkUserAsLoggedOut();
        }
    }
}
