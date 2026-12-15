using System.Globalization;
using System.Security.Cryptography;
using Numa.Core.Data;

namespace Numa.Core.Services;

/// <summary>
/// PIN opcional para abrir la app. Se guarda solo un hash PBKDF2 con sal en <see cref="ISettingsStore"/>.
/// </summary>
/// <remarks>
/// Es una cortina frente a quien coge el móvil desbloqueado, no un cifrado: los datos siguen en IndexedDB sin cifrar
/// y quien tenga acceso al navegador puede borrarlos (y con ellos el PIN). Por eso olvidarlo no tiene otra salida
/// que borrar los datos del sitio en el navegador y restaurar una copia.
/// </remarks>
public sealed class PinLockService(ISettingsStore settings)
{
    public const string SettingsKey = "security.pin";
    public const int MinLength = 4;
    public const int MaxLength = 8;

    private const int Iterations = 50_000;
    private const int SaltSize = 16;
    private const int HashSize = 32;

    /// <summary>Entre <see cref="MinLength"/> y <see cref="MaxLength"/> cifras.</summary>
    public static bool IsValidFormat(string? pin) =>
        pin is { Length: >= MinLength and <= MaxLength } && pin.All(char.IsAsciiDigit);

    /// <summary>Longitud del PIN guardado, o null si no hay PIN. Permite comprobarlo al teclear la última cifra.</summary>
    public async Task<int?> GetLengthAsync() =>
        Parse(await settings.GetAsync(SettingsKey)) is { } stored ? stored.Length : null;

    public async Task SetAsync(string pin)
    {
        if (!IsValidFormat(pin))
            throw new ArgumentException($"El PIN debe tener entre {MinLength} y {MaxLength} cifras.", nameof(pin));

        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Derive(pin, salt, Iterations);
        await settings.SetAsync(SettingsKey,
            string.Join(':', "v1", Iterations.ToString(CultureInfo.InvariantCulture), pin.Length.ToString(CultureInfo.InvariantCulture),
                Convert.ToBase64String(salt), Convert.ToBase64String(hash)));
    }

    /// <summary>Quita el PIN (el almacén no borra claves: se deja vacía).</summary>
    public Task DisableAsync() => settings.SetAsync(SettingsKey, string.Empty);

    /// <summary>True si <paramref name="pin"/> es el guardado o si no hay PIN.</summary>
    public async Task<bool> VerifyAsync(string pin)
    {
        if (Parse(await settings.GetAsync(SettingsKey)) is not { } stored)
            return true;
        if (pin.Length != stored.Length)
            return false;
        return CryptographicOperations.FixedTimeEquals(Derive(pin, stored.Salt, stored.Iterations), stored.Hash);
    }

    private static byte[] Derive(string pin, byte[] salt, int iterations) =>
        Rfc2898DeriveBytes.Pbkdf2(pin, salt, iterations, HashAlgorithmName.SHA256, HashSize);

    private sealed record StoredPin(int Iterations, int Length, byte[] Salt, byte[] Hash);

    /// <summary>Lee "v1:iteraciones:longitud:sal:hash"; null si no hay PIN o el valor no se entiende.</summary>
    private static StoredPin? Parse(string? value)
    {
        var parts = value?.Split(':');
        if (parts is not ["v1", var iterations, var length, var salt, var hash])
            return null;
        try
        {
            return new StoredPin(int.Parse(iterations, CultureInfo.InvariantCulture), int.Parse(length, CultureInfo.InvariantCulture),
                Convert.FromBase64String(salt), Convert.FromBase64String(hash));
        }
        catch (FormatException)
        {
            return null;
        }
    }
}
