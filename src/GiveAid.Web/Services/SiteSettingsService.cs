using GiveAid.Web.Data;
using GiveAid.Web.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace GiveAid.Web.Services;

/// <summary>Reads the admin-editable site settings (cached) so every page can show contact details.</summary>
public interface ISiteSettingsService
{
    Task<IReadOnlyDictionary<string, string>> GetAllAsync();
    Task<string> GetAsync(string key, string fallback = "");
    void Invalidate();
}

public class SiteSettingsService : ISiteSettingsService
{
    private const string CacheKey = "site-settings";
    private readonly ApplicationDbContext _db;
    private readonly IMemoryCache _cache;

    public SiteSettingsService(ApplicationDbContext db, IMemoryCache cache) { _db = db; _cache = cache; }

    public async Task<IReadOnlyDictionary<string, string>> GetAllAsync()
    {
        if (_cache.TryGetValue(CacheKey, out IReadOnlyDictionary<string, string>? cached) && cached != null)
            return cached;

        var dict = await _db.SiteSettings.AsNoTracking()
            .ToDictionaryAsync(s => s.Key, s => s.Value ?? string.Empty);
        _cache.Set(CacheKey, (IReadOnlyDictionary<string, string>)dict, TimeSpan.FromMinutes(10));
        return dict;
    }

    public async Task<string> GetAsync(string key, string fallback = "")
    {
        var all = await GetAllAsync();
        return all.TryGetValue(key, out var v) && !string.IsNullOrWhiteSpace(v) ? v : fallback;
    }

    public void Invalidate() => _cache.Remove(CacheKey);
}
