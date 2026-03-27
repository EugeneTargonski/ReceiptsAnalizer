using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReceiptWebApp.Configuration;
using ReceiptWebApp.Data.Repositories;
using ReceiptWebApp.Models;
using ReceiptWebApp.Services;
using ReceiptWebApp.Services.OCR;

namespace ReceiptWebApp.Controllers
{
    public class HomeController : BaseController
    {
        private readonly IReceiptService _receiptService;
        private readonly IReceiptRepository _receiptRepository;
        private readonly IReceiptDataExtractorFactory _extractorFactory;
        private readonly ILogger<HomeController> _logger;

        public HomeController(
            IReceiptService receiptService,
            IReceiptRepository receiptRepository,
            IReceiptDataExtractorFactory extractorFactory,
            ILogger<HomeController> logger)
        {
            _receiptService = receiptService;
            _receiptRepository = receiptRepository;
            _extractorFactory = extractorFactory;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            // Load last 5 uploaded receipts if authenticated
            if (User.Identity?.IsAuthenticated == true)
            {
                var userEmail = GetUserEmail();

                if (!string.IsNullOrEmpty(userEmail))
                {
                    var receipts = await _receiptRepository.GetByUserEmailAsync(userEmail);
                    var receiptDtos = receipts
                        .OrderByDescending(r => r.UploadedAt)
                        .Take(5)
                        .Select(r => new ReceiptDto
                        {
                            Id = r.Id,
                            StoreName = r.StoreName,
                            ProductCount = r.Products.Count,
                            Sum = r.Sum,
                            Currency = r.Currency,
                            TransactionDateTime = r.TransactionDateTime,
                            UploadedAt = r.UploadedAt
                        }).ToList();

                    ViewBag.Receipts = receiptDtos;
                }
            }

            // Pass current extractor type to view
            ViewBag.CurrentExtractor = _extractorFactory.GetCurrentExtractorType();

            return View();
        }

        [HttpPost]
        [Authorize(Policy = "AuthorizedUser")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadReceipt(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                TempData["Error"] = "Please select a file to upload.";
                return RedirectToAction(nameof(Index));
            }

            var userEmail = GetUserEmail();

            if (string.IsNullOrEmpty(userEmail))
            {
                _logger.LogWarning("UploadReceipt: Unable to retrieve email for authenticated user");
                TempData["Error"] = "Unable to retrieve your email address. Please try logging in again.";
                return RedirectToAction(nameof(Index));
            }

            _logger.LogInformation("User {Email} is uploading file: {FileName}", userEmail, file.FileName);

            // Transfer to business logic layer
            var result = await _receiptService.ProcessReceiptAsync(file, userEmail);

            if (result.Success)
            {
                TempData["Success"] = $"Receipt '{file.FileName}' uploaded and processed successfully!";
            }
            else
            {
                // Provide specific error message based on error type
                TempData["Error"] = result.ErrorMessage ?? "Failed to process the receipt. Please try again.";

                // Log the specific error type for debugging
                _logger.LogWarning("Receipt upload failed for {Email}: ErrorType={ErrorType}, Message={Message}",
                    userEmail, result.ErrorType, result.ErrorMessage);
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [Authorize(Policy = "AuthorizedUser")]
        [ValidateAntiForgeryToken]
        public IActionResult SwitchExtractor([FromForm] string extractorType)
        {
            if (!Enum.TryParse<ExtractorType>(extractorType, out var type))
            {
                TempData["Error"] = "Invalid extractor type.";
                return RedirectToAction(nameof(Index));
            }

            _extractorFactory.SetExtractorType(type);

            var displayName = type == ExtractorType.OpenAI ? "OpenAI" : "Azure Document Intelligence";
            TempData["Success"] = $"Switched to {displayName} extractor.";

            _logger.LogInformation("User switched to {ExtractorType} extractor", type);

            return RedirectToAction(nameof(Index));
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
