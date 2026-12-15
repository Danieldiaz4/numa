using Microsoft.JSInterop;

namespace Numa.Web.Storage;

/// <summary>
/// Puente con el módulo JS <c>js/numaFiles.js</c> para descargar archivos generados en la app.
/// </summary>
public sealed class BrowserFiles(IJSRuntime js) : IAsyncDisposable
{
    private Task<IJSObjectReference>? _module;

    private Task<IJSObjectReference> Module =>
        _module ??= js.InvokeAsync<IJSObjectReference>("import", "./js/numaFiles.js").AsTask();

    /// <summary>Descarga <paramref name="content"/> como un archivo de texto UTF-8.</summary>
    public async Task DownloadTextAsync(string fileName, string content, string mimeType) =>
        await (await Module).InvokeVoidAsync("downloadText", fileName, content, mimeType);

    public async ValueTask DisposeAsync()
    {
        if (_module is { IsCompletedSuccessfully: true })
            await _module.Result.DisposeAsync();
    }
}
