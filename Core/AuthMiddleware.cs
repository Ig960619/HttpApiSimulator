using System;
using System.Net;

namespace HttpApiSimulator.Core
{
    public class AuthMiddleware
    {
        private readonly Services.TokenService _tokenService;

        public AuthMiddleware(Services.TokenService tokenService)
        {
            _tokenService = tokenService;
        }

        public bool Authorize(HttpListenerRequest request, out string errorMessage)
        {
            errorMessage = string.Empty;

            // Extract Authorization header
            var authHeader = request.Headers["Authorization"];

            if (string.IsNullOrWhiteSpace(authHeader))
            {
                errorMessage = "Authorization header is missing";
                return false;
            }

            // Check if it starts with "Bearer "
            if (!authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                errorMessage = "Authorization header must use Bearer scheme";
                return false;
            }

            // Extract token (remove "Bearer " prefix)
            var token = authHeader.Substring(7).Trim();

            if (string.IsNullOrWhiteSpace(token))
            {
                errorMessage = "Bearer token is empty";
                return false;
            }

            // Validate token
            if (!_tokenService.ValidateToken(token))
            {
                errorMessage = "Invalid or expired token";
                return false;
            }

            return true;
        }
    }
}
