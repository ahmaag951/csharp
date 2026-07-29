using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Text.Json;

// ─── Settings ──────────────────────────────────────────────────────────────
const string tokenEndpoint = "http://localhost:5001/token";
const string apiEndpoint   = "http://localhost:5001/api/data";
const string clientId      = "client-app";
const string clientSecret  = "client-secret-123";

using var http = new HttpClient();

Console.WriteLine("=== OAuth2 Client Credentials Demo ===\n");

// ─── Step 1: Request an Access Token ───────────────────────────────────────
Console.WriteLine("Step 1: Requesting access token from Authorization Server...");

var tokenRequest = new FormUrlEncodedContent(new[]
{
    new KeyValuePair<string, string>("grant_type",    "client_credentials"),
    new KeyValuePair<string, string>("client_id",     clientId),
    new KeyValuePair<string, string>("client_secret", clientSecret)
});

var tokenResponse = await http.PostAsync(tokenEndpoint, tokenRequest);

if (!tokenResponse.IsSuccessStatusCode)
{
    Console.WriteLine($"  ERROR: Token request failed — {tokenResponse.StatusCode}");
    return;
}

var tokenJson  = await tokenResponse.Content.ReadAsStringAsync();
var tokenDoc   = JsonDocument.Parse(tokenJson);
var tokenRoot  = tokenDoc.RootElement;

var accessToken = tokenRoot.GetProperty("access_token").GetString()!;
var tokenType   = tokenRoot.GetProperty("token_type").GetString();
var expiresIn   = tokenRoot.GetProperty("expires_in").GetInt32();
var scope       = tokenRoot.GetProperty("scope").GetString();

Console.WriteLine($"  Token Type  : {tokenType}");
Console.WriteLine($"  Expires In  : {expiresIn} seconds");
Console.WriteLine($"  Scope       : {scope}");
Console.WriteLine($"  Access Token: {accessToken[..40]}...\n");

// ─── Step 2: Inspect the JWT ────────────────────────────────────────────────
Console.WriteLine("Step 2: Inspecting the JWT claims...");
var handler = new JwtSecurityTokenHandler();
var jwt     = handler.ReadJwtToken(accessToken);

Console.WriteLine($"  Issuer   : {jwt.Issuer}");
Console.WriteLine($"  Audience : {string.Join(", ", jwt.Audiences)}");
Console.WriteLine($"  Subject  : {jwt.Subject}");
Console.WriteLine($"  Expires  : {jwt.ValidTo:u}");
Console.WriteLine($"  Claims:");
foreach (var claim in jwt.Claims)
    Console.WriteLine($"    {claim.Type} = {claim.Value}");

Console.WriteLine();

// ─── Step 3: Call the Protected API with Bearer Token ───────────────────────
Console.WriteLine("Step 3: Calling protected API with Bearer token...");

var apiRequest = new HttpRequestMessage(HttpMethod.Get, apiEndpoint);
apiRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

var apiResponse = await http.SendAsync(apiRequest);

Console.WriteLine($"  HTTP Status : {(int)apiResponse.StatusCode} {apiResponse.StatusCode}");

var apiJson    = await apiResponse.Content.ReadAsStringAsync();
var apiPretty  = JsonSerializer.Serialize(
    JsonSerializer.Deserialize<JsonElement>(apiJson),
    new JsonSerializerOptions { WriteIndented = true }
);
Console.WriteLine($"  Response:\n{apiPretty}\n");

// ─── Step 4: Try calling WITHOUT a token (should fail) ──────────────────────
Console.WriteLine("Step 4: Calling protected API WITHOUT a token (expect 401)...");
var unauthResponse = await http.GetAsync(apiEndpoint);
Console.WriteLine($"  HTTP Status : {(int)unauthResponse.StatusCode} {unauthResponse.StatusCode}");
Console.WriteLine("\n=== Demo complete ===");

