
using Azure;
using Azure.Data.Tables;

namespace GoRekapp.Repositories.Interfaces;

public interface ITableStorageRepository<T, TId> where T : class, ITableEntity
{
    Task AddAsync(T item);
    Task DeleteAsync(TId id);
    Task<bool> ExistsAsync(TId id);
    Task<IEnumerable<T>> GetAllAsync();
    Task<T?> GetByIdAsync(TId id);
    Task UpdateAsync(T item);
    Task<IEnumerable<T>> QueryAsync(string filter);
    Task EditAsync(T item, ETag etag);
}
