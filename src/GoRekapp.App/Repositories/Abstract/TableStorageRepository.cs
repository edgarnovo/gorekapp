using Azure;
using Azure.Data.Tables;
using Microsoft.Extensions.Azure;
using GoRekapp.Models.Constants;
using GoRekapp.Repositories.Interfaces;

namespace GoRekapp.Repositories.Abstract;

public abstract class TableStorageRepository<T> : ITableStorageRepository<T, (string PartitionKey, string RowKey)>
    where T : class, ITableEntity
{
    private readonly TableClient _tableClient;
    private readonly ILogger _logger;

    protected TableStorageRepository(IAzureClientFactory<TableServiceClient> clientFactory, ILogger logger, string tableName)
    {
        var tableServiceClient = clientFactory.CreateClient(AppConstants.Clients.TableStorageClient);
        _tableClient = tableServiceClient.GetTableClient(tableName);
        _logger = logger;
    }

    public async Task AddAsync(T item)
    {
        var response = await _tableClient.AddEntityAsync(item);

        if (response.IsError)
        {
            throw new InvalidOperationException("Failed to add entity to table storage.");
        }
    }

    public async Task DeleteAsync((string PartitionKey, string RowKey) id)
    {
        await _tableClient.DeleteEntityAsync(id.PartitionKey, id.RowKey);
    }

    public async Task<bool> ExistsAsync((string PartitionKey, string RowKey) id)
    {
        var response = await _tableClient.GetEntityIfExistsAsync<TableEntity>(id.PartitionKey, id.RowKey);
        return response.HasValue;
    }

    public async Task<IEnumerable<T>> GetAllAsync()
    {
        return await QueryAsync();
    }

    public async Task<T?> GetByIdAsync((string PartitionKey, string RowKey) id)
    {
        var response = await _tableClient.GetEntityIfExistsAsync<T>(id.PartitionKey, id.RowKey);
        return response.HasValue ? response.Value : null;
    }

    public async Task<IEnumerable<T>> QueryAsync(string? filter = null)
    {
        var entities = new List<T>();

        await foreach (var entity in _tableClient.QueryAsync<T>(filter))
        {
            entities.Add(entity);
        }

        return entities;
    }

    public async Task UpdateAsync(T item)
    {
        await _tableClient.UpdateEntityAsync(item, ETag.All);
    }

    public async Task EditAsync(T item, ETag etag)
    {
        var response = await _tableClient.UpdateEntityAsync(item, etag);

        if (response.IsError)
        {
            throw new InvalidOperationException($"Error updating entity to table: {response.ReasonPhrase}");
        }
    }
}
