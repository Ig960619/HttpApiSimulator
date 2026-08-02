using System;

namespace HttpApiSimulator.Services
{
    public class TokenService
    {
        private readonly string _currentToken;

        public string CurrentToken => _currentToken;

        public TokenService()
        {
            _currentToken = Guid.NewGuid().ToString();
        }

        public bool ValidateToken(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
                return false;

            // Remove "Bearer " prefix if present
            var cleanToken = token.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                ? token.Substring(7).Trim()
                : token.Trim();

            return cleanToken.Equals(_currentToken, StringComparison.Ordinal);
        }
    }
}
