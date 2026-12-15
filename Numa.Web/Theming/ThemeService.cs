using Microsoft.JSInterop;

namespace Numa.Web.Theming;

public enum ThemeMode
{
    System,
    Light,
    Dark
}

/// <summary>
/// Preferencia de tema (sistema / claro / oscuro), guardada en localStorage de este dispositivo.
/// </summary>
public sealed class ThemeService(IJSRuntime js)
{
    private const string StorageKey = "numa.theme";

    private bool _systemIsDark;

    public ThemeMode Mode { get; private set; } = ThemeMode.System;

    public bool IsDarkMode => Mode switch
    {
        ThemeMode.Dark => true,
        ThemeMode.Light => false,
        _ => _systemIsDark,
    };

    public event Action? Changed;

    public async Task InitializeAsync(bool systemIsDark)
    {
        _systemIsDark = systemIsDark;
        try
        {
            var stored = await js.InvokeAsync<string?>("localStorage.getItem", StorageKey);
            if (Enum.TryParse<ThemeMode>(stored, out var mode))
                Mode = mode;
        }
        catch (JSException)
        {
            // localStorage no disponible (modo privado estricto): se usa el tema del sistema.
        }
        Changed?.Invoke();
    }

    public void SetSystemDarkMode(bool isDark)
    {
        _systemIsDark = isDark;
        if (Mode == ThemeMode.System)
            Changed?.Invoke();
    }

    public async Task SetModeAsync(ThemeMode mode)
    {
        Mode = mode;
        Changed?.Invoke();
        try
        {
            await js.InvokeVoidAsync("localStorage.setItem", StorageKey, mode.ToString());
        }
        catch (JSException)
        {
        }
    }

    /// <summary>Alterna entre claro y oscuro de forma explícita (botón de la barra superior).</summary>
    public Task ToggleAsync() => SetModeAsync(IsDarkMode ? ThemeMode.Light : ThemeMode.Dark);
}
