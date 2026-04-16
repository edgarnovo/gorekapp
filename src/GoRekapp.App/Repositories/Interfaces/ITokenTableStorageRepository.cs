using GoRekapp.Models.Domain;

namespace GoRekapp.Repositories.Interfaces;

public interface ITokenTableStorageRepository : ITableStorageRepository<TokenTableEntity, (string PartitionKey, string RowKey)>
{
}
