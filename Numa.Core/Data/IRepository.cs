using Numa.Core.Models;

namespace Numa.Core.Data;

/// <summary>
/// Almacenamiento de entidades independiente del motor (IndexedDB hoy, una API en el futuro).
/// </summary>
public interface IRepository<T> where T : class, IEntity
{
    Task<IReadOnlyList<T>> GetAllAsync();
    Task<T?> GetByIdAsync(Guid id);
    Task<int> CountAsync();

    /// <summary>Inserta la entidad o la reemplaza si ya existe una con el mismo Id.</summary>
    Task SaveAsync(T entity);
    Task SaveManyAsync(IEnumerable<T> entities);
    Task DeleteAsync(Guid id);
}
