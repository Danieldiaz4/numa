using Microsoft.JSInterop;

namespace Numa.Web.Storage;

/// <summary>
/// Puente con <c>js/numaPlatform.js</c>: visibilidad de la app y notificaciones del sistema.
/// </summary>
public sealed class BrowserPlatform(IJSRuntime js) : IAsyncDisposable
{
    private Task<IJSObjectReference>? _module;
    private DotNetObjectReference<BrowserPlatform>? _self;

    private Task<IJSObjectReference> Module =>
        _module ??= js.InvokeAsync<IJSObjectReference>("import", "./js/numaPlatform.js").AsTask();

    /// <summary>Se dispara al pasar la app a primer plano (true) o a segundo plano (false).</summary>
    public event Func<bool, Task>? VisibilityChanged;

    /// <summary>Empieza a escuchar los cambios de visibilidad. Solo la primera llamada tiene efecto.</summary>
    public async Task WatchVisibilityAsync()
    {
        if (_self is not null)
            return;
        _self = DotNetObjectReference.Create(this);
        await (await Module).InvokeVoidAsync("watchVisibility", _self);
    }

    [JSInvokable]
    public async Task OnVisibilityChanged(bool visible)
    {
        if (VisibilityChanged is { } handler)
            await handler(visible);
    }

    /// <summary>"unsupported", "default", "granted" o "denied".</summary>
    public async Task<string> GetNotificationPermissionAsync() =>
        await (await Module).InvokeAsync<string>("notificationPermission");

    public async Task<string> RequestNotificationPermissionAsync() =>
        await (await Module).InvokeAsync<string>("requestNotificationPermission");

    /// <summary>Muestra una notificación; false si no hay permiso.</summary>
    public async Task<bool> ShowNotificationAsync(string title, string body, string tag) =>
        await (await Module).InvokeAsync<bool>("showNotification", title, body, tag);

    /// <summary>Activa o desactiva los avisos en segundo plano; true si el navegador los admite y se han activado.</summary>
    public async Task<bool> SetBackgroundRemindersAsync(bool enabled) =>
        await (await Module).InvokeAsync<bool>("setBackgroundReminders", enabled);

    public async ValueTask DisposeAsync()
    {
        _self?.Dispose();
        if (_module is { IsCompletedSuccessfully: true })
            await _module.Result.DisposeAsync();
    }
}
