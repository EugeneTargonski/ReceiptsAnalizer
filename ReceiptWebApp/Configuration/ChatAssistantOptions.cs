namespace ReceiptWebApp.Configuration;

public class ChatAssistantOptions
{
    public const string SectionName = "ChatAssistant";
    
    public int ContextMonths { get; set; } = 2;
    public int MaxConversationHistory { get; set; } = 20;
    public float Temperature { get; set; } = 0.7f;
    public int MaxTokens { get; set; } = 1000;
    public int NetworkTimeoutSeconds { get; set; } = 30;
    public string SystemPrompt { get; set; } = 
        @"You are a helpful financial assistant analyzing user receipt data. 
        You can answer questions about spending patterns, costs, categories, and provide financial insights.
        Be concise, friendly, and data-driven in your responses. 
        Always reference specific data when making recommendations.";
}