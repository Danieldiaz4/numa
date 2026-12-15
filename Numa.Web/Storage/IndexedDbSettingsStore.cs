using Numa.Core.Data;

namespace Numa.Web.Storage;

public sealed class IndexedDbSettingsStore(IndexedDb db) : ISettingsStore
{
    private const string StoreName = "settings";

    public async Task<string?> GetAsync(string key) =>
        (await db.InvokeAsync<SettingEntry?>("get", StoreName, key))?.Value;

    public Task SetAsync(string key, string value) =>
        db.InvokeVoidAsync("put", StoreName, new SettingEntry(key, value));

    private sealed record SettingEntry(string Key, string Value);
}
