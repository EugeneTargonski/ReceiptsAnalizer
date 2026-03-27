using Microsoft.Extensions.Options;
using ReceiptWebApp.Configuration;

namespace ReceiptWebApp.Helpers;

public static class CurrencyHelper
{
    private static readonly Dictionary<string, string> CurrencySymbols = new()
    {
        { "USD", "$" },
        { "EUR", "€" },
        { "GBP", "£" },
        { "JPY", "¥" },
        { "CNY", "¥" },
        { "RUB", "₽" },
        { "UAH", "₴" },
        { "BYN", "Br" },
        { "PLN", "zł" },
        { "CAD", "$" },
        { "AUD", "$" },
        { "INR", "₹" },
        { "CHF", "CHF" },
        { "SEK", "kr" },
        { "NOK", "kr" },
        { "DKK", "kr" }
    };

    public static string GetSymbol(string? currencyCode)
    {
        if (string.IsNullOrEmpty(currencyCode))
        {
            return "$"; // Default to USD symbol for backward compatibility
        }

        return CurrencySymbols.TryGetValue(currencyCode.ToUpperInvariant(), out var symbol) 
            ? symbol 
            : currencyCode;
    }

    public static string Format(double amount, string? currencyCode)
    {
        var symbol = GetSymbol(currencyCode);
        return $"{symbol}{amount:F2}";
    }
}