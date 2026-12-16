
using BlazorApp.Models;
using Microsoft.JSInterop;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace BlazorApp.Services
{
    public class TokenService
    {
        private readonly IJSRuntime _js;
        private readonly HttpClient _http;

        private const string TokenKey = "jwt_token";
        private const string RefreshKey = "refresh_token";

        public TokenService(
            IHttpClientFactory httpClientFactory,
            IJSRuntime js)
        {
            _http = httpClientFactory.CreateClient("MonAPI");
            _js = js;
        }

        public async Task<string?> GetToken()
        {
            var token = await _js.InvokeAsync<string>("localStorage.getItem", TokenKey);

            if (string.IsNullOrEmpty(token) || IsTokenExpired(token))
            {
                var refreshed = await TryRefreshToken();

                if (!refreshed)
                    return null;

                token = await _js.InvokeAsync<string>("localStorage.getItem", TokenKey);
            }

            return token;
        }

        public async Task<bool> TryRefreshToken()
        {
            var refreshToken = await _js.InvokeAsync<string>("localStorage.getItem", RefreshKey);

            if (string.IsNullOrEmpty(refreshToken))
                return false;

            var token = await _js.InvokeAsync<string>("localStorage.getItem", TokenKey);

            if (string.IsNullOrEmpty(token))
                return false;

            var username = GetClaimsFromToken(token)
                .FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Sub)?.Value;

            if (string.IsNullOrEmpty(username))
                return false;

            var response = await _http.PostAsJsonAsync(
                "api/auth/refresh",
                new
                {
                    Username = username,
                    RefreshToken = refreshToken,
                    Audience = "BlazorApp"
                });

            if (!response.IsSuccessStatusCode)
                return false;

            var result = await response.Content
                .ReadFromJsonAsync<TokenResponse>();

            if (result is null ||
                string.IsNullOrEmpty(result.Token) ||
                string.IsNullOrEmpty(result.RefreshToken))
                return false;

            await StoreTokens(result.Token, result.RefreshToken);

            return true;
        }

        public async Task StoreTokens(string jwt, string refresh)
        {
            await _js.InvokeVoidAsync("localStorage.setItem", TokenKey, jwt);

            await _js.InvokeVoidAsync("localStorage.setItem", RefreshKey, refresh);
        }

        public async Task ClearTokens()
        {
            await _js.InvokeVoidAsync("localStorage.removeItem", TokenKey);

            await _js.InvokeVoidAsync("localStorage.removeItem", RefreshKey);
        }

        public static bool IsTokenExpired(string token)
        {
            try
            {
                var handler = new JwtSecurityTokenHandler();

                if (!handler.CanReadToken(token))
                    return true;

                var jwt = handler.ReadJwtToken(token);

                return jwt.ValidTo <= DateTime.UtcNow;
            }
            catch
            {
                return true;
            }
        }

        public static IEnumerable<Claim> GetClaimsFromToken(string token)
        {
            try
            {
                var handler = new JwtSecurityTokenHandler();

                if (!handler.CanReadToken(token))
                    return Enumerable.Empty<Claim>();

                var jwt = handler.ReadJwtToken(token);

                return jwt.Claims;
            }
            catch
            {
                return Enumerable.Empty<Claim>();
            }
        }
    }
}
