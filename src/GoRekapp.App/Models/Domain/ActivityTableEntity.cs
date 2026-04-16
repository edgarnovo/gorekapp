using Azure;
using Azure.Data.Tables;

namespace GoRekapp.Models.Domain;

public class TokenTableEntity : ITableEntity
{
    public string PartitionKey { get; set; }
    public string RowKey { get; set; }
    public DateTimeOffset? Timestamp { get; set; }
    public ETag ETag { get; set; }
    public string AccessToken { get; set; }
    public string RefreshToken { get; set; }

    public TokenTableEntity() { }
}
