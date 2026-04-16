using Azure.Data.Tables;
using Microsoft.Extensions.Azure;
using GoRekapp.Models.Domain;
using GoRekapp.Repositories.Abstract;
using GoRekapp.Repositories.Interfaces;

namespace GoRekapp.Repositories;

public class ActivityTableStorageRepository(IAzureClientFactory<TableServiceClient> clientFactory, ILogger logger, string tableName)
    : TableStorageRepository<ActivityTableEntity>(clientFactory, logger, tableName), IActivityTableStorageRepository
{
}
