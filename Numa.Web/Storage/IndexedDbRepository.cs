using Numa.Core.Data;
using Numa.Core.Models;

namespace Numa.Web.Storage;

public sealed class IndexedDbRepository<T>(IndexedDb db, string storeName) : IRepository<T>
    where T : class, IEntity
{
    public async Task<IReadOnlyList<T>> GetAllAsync() =>
        await db.InvokeAsync<T[]>("getAll", storeName);

    public Task<T?> GetByIdAsync(Guid id) =>
        db.InvokeAsync<T?>("get", storeName, id);

    public Task<int> CountAsync() =>
        db.InvokeAsync<int>("count", storeName);

    public Task SaveAsync(T entity) =>
        db.InvokeVoidAsync("put", storeName, entity);

    public Task SaveManyAsync(IEnumerable<T> entities) =>
        db.InvokeVoidAsync("putMany", storeName, entities.ToArray());

    public Task DeleteAsync(Guid id) =>
        db.InvokeVoidAsync("remove", storeName, id);
}
