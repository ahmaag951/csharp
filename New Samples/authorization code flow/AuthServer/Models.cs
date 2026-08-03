public record OAuthClient(string Id, string Secret, string RedirectUri);
public record UserAccount(string Username, string Password, string FullName, string Email);
public record AuthCode(string Code, string ClientId, string RedirectUri, string Subject, DateTime ExpiresAt);
public record TokenInfo(string Token, string Subject, DateTime ExpiresAt);
