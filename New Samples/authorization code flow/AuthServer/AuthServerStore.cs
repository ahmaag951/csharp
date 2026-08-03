using System.Collections.Concurrent;
using System.Security.Cryptography;

// Singleton service that holds all in-memory OAuth2 state for the demo.
public class AuthServerStore
{
    public ConcurrentDictionary<string, AuthCode>   AuthCodes    { get; } = new();
    public ConcurrentDictionary<string, TokenInfo>  AccessTokens { get; } = new();

    public IReadOnlyDictionary<string, OAuthClient> Clients { get; } =
        new Dictionary<string, OAuthClient>
        {
            ["webclient"] = new("webclient", "secret123", "http://localhost:5001/callback")
        };

    public IReadOnlyDictionary<string, UserAccount> Users { get; } =
        new Dictionary<string, UserAccount>
        {
            ["alice"] = new("alice", "password", "Alice Smith", "alice@example.com"),
            ["bob"]   = new("bob",   "password", "Bob Jones",   "bob@example.com")
        };

    public static string GenerateToken() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .Replace("+", "-").Replace("/", "_").TrimEnd('=');
}
