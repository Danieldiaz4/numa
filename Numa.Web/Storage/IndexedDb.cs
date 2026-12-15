using Microsoft.JSInterop;

namespace Numa.Web.Storage;

/// <summary>
/// Puente con el módulo JS <c>js/numaDb.js</c>. El módulo se importa una sola vez, en el primer uso.
/// </summary>
public sealed class IndexedDb(IJSRuntime js) : IAsyncDisposable
{
    private Task<IJSObjectReference>? _module;

    private Task<IJSObjectReference> Module =>
        _module ??= js.InvokeAsync<IJSObjectReference>("import", "./js/numaDb.js").AsTask();

    public async Task<T> InvokeAsync<T>(string identifier, params object?[] args) =>
        await (await Module).InvokeAsync<T>(identifier, args);

    public async Task InvokeVoidAsync(string identifier, params object?[] args) =>
        await (await Module).InvokeVoidAsync(identifier, args);

    public async ValueTask DisposeAsync()
    {
        if (_module is { IsCompletedSuccessfully: true })
            await _module.Result.DisposeAsync();
    }
}
