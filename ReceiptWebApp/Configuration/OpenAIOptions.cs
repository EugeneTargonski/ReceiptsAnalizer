namespace ReceiptWebApp.Configuration;

public class OpenAIOptions
{
    public const string SectionName = "OpenAI";

    public string Endpoint { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = "gpt-4o";
    public string[]? ReceiptAnalysisPromptLines { get; set; }
    public string[]? CategoryPromptLines { get; set; }
    
    public string ReceiptAnalysisPrompt => ReceiptAnalysisPromptLines != null 
        ? string.Join("\n", ReceiptAnalysisPromptLines)
        : GetDefaultPrompt();

    public string CategoryPrompt => CategoryPromptLines != null
        ? string.Join("\n", CategoryPromptLines)
        : GetDefaultCategoryPrompt();

    private static string GetDefaultPrompt()
    {
        return "Analyze the receipt and extract the following information:\n\n" +
               "1. Extract the store/retailer name from the receipt.\n\n" +
               "2. For EACH product on the receipt, extract:\n" +
               "   - Product name\n" +
               "   - Category (classify into: Food, Beverages, Snacks and Sweets, Toys, Household Chemicals, Personal Care and Beauty, Health and Wellness, " +
               "Clothing, Accessories, Home Electronics, Kitchen Electronics, Tools, Furniture, Bedding, Home Decor, Kitchenware, Stationery and Office Supplies, " +
               "Pet Supplies, Automotive, Sports and Outdoor, Books Magazines and Media, Gardening Supplies, Other)\n" +
               "   - Price per unit\n" +
               "   - Quantity (if shown, otherwise assume 1)\n" +
               "   - Total price for that product\n\n" +
               "3. Get the transaction datetime from the receipt.\n\n" +
               "Output as JSON with this structure:\n" +
               "{\n" +
               "  \"StoreName\": \"...\",\n" +
               "  \"Products\": [\n" +
               "    {\n" +
               "      \"ProductName\": \"...\",\n" +
               "      \"Category\": \"...\",\n" +
               "      \"Price\": ...,\n" +
               "      \"Quantity\": ...,\n" +
               "      \"TotalPrice\": ...\n" +
               "    }\n" +
               "  ],\n" +
               "  \"DateTime\": \"yyyy-MM-ddTHH:mm:ss\"\n" +
               "}";
    }

    private static string GetDefaultCategoryPrompt()
    {
        return "Classify the following product into one of these categories: " +
               "Food, Beverages, Snacks and Sweets, Toys, Household Chemicals, Personal Care and Beauty, Health and Wellness, " +
               "Clothing, Accessories, Home Electronics, Kitchen Electronics, Tools, Furniture, Bedding, Home Decor, Kitchenware, " +
               "Stationery and Office Supplies, Pet Supplies, Automotive, Sports and Outdoor, Books Magazines and Media, " +
               "Gardening Supplies, Other. " +
               "Respond with ONLY the category name, nothing else.";
    }
}