using Microsoft.Extensions.Caching.Memory;

// Create IMemoryCache instance directly (no DI host needed for a console demo)
var cache = new MemoryCache(new MemoryCacheOptions());

// ─────────────────────────────────────────────
// 1. Basic Set / Get
// ─────────────────────────────────────────────
cache.Set("username", "Alice");

if (cache.TryGetValue("username", out string? name))
    Console.WriteLine($"[Basic]        username = {name}");          // Alice

// ─────────────────────────────────────────────
// 2. Absolute expiration (expires at a fixed time)
// ─────────────────────────────────────────────
var absoluteOptions = new MemoryCacheEntryOptions()
    .SetAbsoluteExpiration(TimeSpan.FromSeconds(2));

cache.Set("abs-key", "expires in 2 s", absoluteOptions);

Console.WriteLine($"[Absolute]     before expiry  = {cache.Get<string>("abs-key")}");

await Task.Delay(2500);   // wait for it to expire

var afterExpiry = cache.Get<string>("abs-key");
Console.WriteLine($"[Absolute]     after  expiry  = {afterExpiry ?? "(null – expired)"}");

// ─────────────────────────────────────────────
// 3. Sliding expiration (resets on every access)
// ─────────────────────────────────────────────
var slidingOptions = new MemoryCacheEntryOptions()
    .SetSlidingExpiration(TimeSpan.FromSeconds(2));

cache.Set("slide-key", "sliding value", slidingOptions);

// Access it twice within the window to keep it alive
await Task.Delay(1000);
Console.WriteLine($"[Sliding]      access 1 = {cache.Get<string>("slide-key")}");
await Task.Delay(1000);
Console.WriteLine($"[Sliding]      access 2 = {cache.Get<string>("slide-key")}");

// Now let it truly expire
await Task.Delay(2500);
Console.WriteLine($"[Sliding]      after idle = {cache.Get<string>("slide-key") ?? "(null – expired)"}");

// ─────────────────────────────────────────────
// 4. GetOrCreate – atomic read-or-populate
// ─────────────────────────────────────────────
int fetchCount = 0;

string Fetch(string key) =>
    cache.GetOrCreate(key, entry =>
    {
        entry.SetAbsoluteExpiration(TimeSpan.FromMinutes(1));
        fetchCount++;
        return $"value-for-{key}";
    })!;

Console.WriteLine($"[GetOrCreate]  call 1 = {Fetch("product:42")} (fetches: {fetchCount})");
Console.WriteLine($"[GetOrCreate]  call 2 = {Fetch("product:42")} (fetches: {fetchCount})"); // served from cache

// ─────────────────────────────────────────────
// 5. Size limit + eviction callback
// ─────────────────────────────────────────────
var sizedCache = new MemoryCache(new MemoryCacheOptions { SizeLimit = 3 });

void AddEntry(string key, string value, int size)
{
    var opts = new MemoryCacheEntryOptions()
        .SetSize(size)
        .RegisterPostEvictionCallback((k, v, reason, _) =>
            Console.WriteLine($"[Eviction]     '{k}' removed – reason: {reason}"));

    sizedCache.Set(key, value, opts);
}

AddEntry("a", "AAA", 1);
AddEntry("b", "BBB", 1);
AddEntry("c", "CCC", 1);   // cache is now full (size = 3)
AddEntry("d", "DDD", 1);   // triggers eviction of the least-recently-used entry

await Task.Delay(100); // let eviction callbacks fire

Console.WriteLine($"[SizeLimit]    'a' in cache = {sizedCache.TryGetValue("a", out _)}");
Console.WriteLine($"[SizeLimit]    'd' in cache = {sizedCache.TryGetValue("d", out _)}");

// ─────────────────────────────────────────────
// 6. Remove
// ─────────────────────────────────────────────
cache.Set("temp", "remove me");
cache.Remove("temp");
Console.WriteLine($"[Remove]       'temp' after remove = {cache.Get<string>("temp") ?? "(null)"}");

