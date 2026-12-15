namespace Numa.Core.Data;

/// <summary>
/// Pares clave-valor persistidos junto a los datos (marcas de migración, preferencias...).
/// </summary>
public interface ISettingsStore
{
    Task<string?> GetAsync(string key);
    Task SetAsync(string key, string value);
}
