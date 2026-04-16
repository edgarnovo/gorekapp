using GoRekapp.Models.Domain;

namespace GoRekapp.Repositories.Interfaces;

public interface IActivityTableStorageRepository : ITableStorageRepository<ActivityTableEntity, (string PartitionKey, string RowKey)>
{
}
