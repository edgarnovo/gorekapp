using Azure.Data.Tables;
using Microsoft.Extensions.Azure;
using GoRekapp.Models.Domain;
using GoRekapp.Repositories.Abstract;
using GoRekapp.Repositories.Interfaces;

namespace GoRekapp.Repositories;

public class TokenTableStorageRepository(IAzureClientFactory<TableServiceClient> clientFactory, ILogger logger, string tableName)
    : TableStorageRepository<TokenTableEntity>(clientFactory, logger, tableName), ITokenTableStorageRepository
{
}
