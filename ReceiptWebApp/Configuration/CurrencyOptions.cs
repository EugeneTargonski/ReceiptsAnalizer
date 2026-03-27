namespace ReceiptWebApp.Configuration;

public class CurrencyOptions
{
    public const string SectionName = "Currency";
    
    public List<CurrencyInfo> SupportedCurrencies { get; set; } = new()
    {
        new CurrencyInfo { Code = "USD", Symbol = "$", Name = "US Dollar" },
        new CurrencyInfo { Code = "EUR", Symbol = "€", Name = "Euro" },
        new CurrencyInfo { Code = "GBP", Symbol = "£", Name = "British Pound" },
        new CurrencyInfo { Code = "JPY", Symbol = "¥", Name = "Japanese Yen" },
        new CurrencyInfo { Code = "CNY", Symbol = "¥", Name = "Chinese Yuan" },
        new CurrencyInfo { Code = "RUB", Symbol = "₽", Name = "Russian Ruble" },
        new CurrencyInfo { Code = "UAH", Symbol = "₴", Name = "Ukrainian Hryvnia" },
        new CurrencyInfo { Code = "BYN", Symbol = "Br", Name = "Belarusian Ruble" },
        new CurrencyInfo { Code = "PLN", Symbol = "zł", Name = "Polish Zloty" },
        new CurrencyInfo { Code = "CAD", Symbol = "$", Name = "Canadian Dollar" },
        new CurrencyInfo { Code = "AUD", Symbol = "$", Name = "Australian Dollar" }
    };

    public string DefaultCurrency { get; set; } = "USD";
}

public class CurrencyInfo
{
    public string Code { get; set; } = string.Empty;
    public string Symbol { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}