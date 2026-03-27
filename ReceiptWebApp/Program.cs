using Azure.Identity;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using ReceiptWebApp.Authorization;
using ReceiptWebApp.Configuration;
using ReceiptWebApp.Data;
using ReceiptWebApp.Data.Repositories;
using ReceiptWebApp.Services;
using ReceiptWebApp.Services.Categorization;
using ReceiptWebApp.Services.Chat;
using ReceiptWebApp.Services.OCR;
using ReceiptWebApp.Services.Storage;
using ReceiptWebApp.Services.Validation;

var builder = WebApplication.CreateBuilder(args);

// Configure Azure Key Vault
var keyVaultUri = builder.Configuration["KeyVault:VaultUri"];
if (!string.IsNullOrEmpty(keyVaultUri))
{
    builder.Configuration.AddAzureKeyVault(
        new Uri(keyVaultUri),
        new DefaultAzureCredential());
}

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

// Configure options
builder.Services.Configure<OpenAIOptions>(builder.Configuration.GetSection(OpenAIOptions.SectionName));
builder.Services.Configure<DocumentIntelligenceOptions>(builder.Configuration.GetSection(DocumentIntelligenceOptions.SectionName));
builder.Services.Configure<CosmosDbOptions>(builder.Configuration.GetSection(CosmosDbOptions.SectionName));
builder.Services.Configure<FileUploadOptions>(builder.Configuration.GetSection(FileUploadOptions.SectionName));
builder.Services.Configure<OcrOptions>(builder.Configuration.GetSection(OcrOptions.SectionName));
builder.Services.Configure<ChatAssistantOptions>(builder.Configuration.GetSection(ChatAssistantOptions.SectionName));
builder.Services.Configure<CurrencyOptions>(builder.Configuration.GetSection(CurrencyOptions.SectionName)); // ← ДОБАВИТЬ ТОЛЬКО ЭТУ СТРОКУ

// Register validation services
builder.Services.AddScoped<IFileValidator, FileValidator>();

// Register OCR extractors
builder.Services.AddScoped<OpenAIReceiptDataExtractor>();
builder.Services.AddScoped<DocumentIntelligenceReceiptDataExtractor>();
builder.Services.AddSingleton<IReceiptDataExtractorFactory, ReceiptDataExtractorFactory>();

// Register categorizers
builder.Services.AddScoped<OpenAIProductCategorizer>();
builder.Services.AddScoped<KeywordProductCategorizer>();
builder.Services.AddScoped<IProductCategorizer, CompositeProductCategorizer>();

// Register services
builder.Services.AddScoped<IReceiptService, ReceiptService>();
//builder.Services.AddScoped<IFileStorageService, LocalFileStorageService>();
builder.Services.AddScoped<IFileStorageService, DummyFileStorageService>();
builder.Services.AddScoped<IStoreNameNormalizationService, StoreNameNormalizationService>();
builder.Services.AddScoped<ICategoryReportService, CategoryReportService>();
builder.Services.AddScoped<IChatAssistantService, ChatAssistantService>();

// Register repositories
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IReceiptRepository, ReceiptRepository>();

// Register DbContext with Cosmos DB
var cosmosDbOptions = builder.Configuration.GetSection("CosmosDb").Get<CosmosDbOptions>();
builder.Services.AddDbContext<ReceiptDbContext>(options =>
{
    options.UseCosmos(
        cosmosDbOptions.EndpointUri,
        cosmosDbOptions.PrimaryKey,
        cosmosDbOptions.DatabaseName);
});

// Configure authentication
builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = GoogleDefaults.AuthenticationScheme;
})
.AddCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
})
.AddGoogle(options =>
{
    options.ClientId = builder.Configuration["Authentication:Google:ClientId"];
    options.ClientSecret = builder.Configuration["Authentication:Google:ClientSecret"];
    options.CallbackPath = "/signin-google";
});

// Configure authorization
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AuthorizedUser", policy =>
        policy.Requirements.Add(new AuthorizedUserRequirement()));
});

builder.Services.AddScoped<IAuthorizationHandler, AuthorizedUserHandler>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapRazorPages();

app.Run();