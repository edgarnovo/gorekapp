using Azure;
using Azure.Data.Tables;

namespace GoRekapp.Models.Domain;

public class ActivityTableEntity : ITableEntity
{
    public string PartitionKey { get; set; }
    public string RowKey { get; set; }
    public DateTimeOffset? Timestamp { get; set; }
    public ETag ETag { get; set; }
    public string Activity { get; set; }

    public ActivityTableEntity() { }
}
