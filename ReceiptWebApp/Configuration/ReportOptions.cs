namespace ReceiptWebApp.Configuration;

public class ReportOptions
{
    public const string SectionName = "Reports";

    public int DefaultPeriodDays { get; set; } = 30;
}