using Numa.Core.Data;
using Numa.Core.Models;

namespace Numa.Tests.Fakes;

public sealed class InMemoryRepository<T> : IRepository<T> where T : class, IEntity
{
    private readonly Dictionary<Guid, T> _items = [];

    public Task<IReadOnlyList<T>> GetAllAsync() => Task.FromResult<IReadOnlyList<T>>([.. _items.Values]);

    public Task<T?> GetByIdAsync(Guid id) => Task.FromResult(_items.GetValueOrDefault(id));

    public Task<int> CountAsync() => Task.FromResult(_items.Count);

    public Task SaveAsync(T entity)
    {
        _items[entity.Id] = entity;
        return Task.CompletedTask;
    }

    public Task SaveManyAsync(IEnumerable<T> entities)
    {
        foreach (var entity in entities)
            _items[entity.Id] = entity;
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Guid id)
    {
        _items.Remove(id);
        return Task.CompletedTask;
    }
}

public sealed class InMemorySettingsStore : ISettingsStore
{
    private readonly Dictionary<string, string> _values = [];

    public Task<string?> GetAsync(string key) => Task.FromResult(_values.GetValueOrDefault(key));

    public Task SetAsync(string key, string value)
    {
        _values[key] = value;
        return Task.CompletedTask;
    }
}
