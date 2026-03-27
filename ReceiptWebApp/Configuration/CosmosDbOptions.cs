namespace ReceiptWebApp.Configuration;

public class CosmosDbOptions
{
    public const string SectionName = "CosmosDb";

    public string EndpointUri { get; set; } = string.Empty;
    public string PrimaryKey { get; set; } = string.Empty;
    public string DatabaseName { get; set; } = "ReceiptDatabase";
    public string ContainerName { get; set; } = "Receipts";
}