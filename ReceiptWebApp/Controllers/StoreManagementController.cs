using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReceiptWebApp.Services;

namespace ReceiptWebApp.Controllers
{
    [Authorize(Policy = "AuthorizedUser")]
    public class StoreManagementController : BaseController
    {
        private readonly IStoreNameNormalizationService _storeNameNormalizationService;
        private readonly ILogger<StoreManagementController> _logger;

        public StoreManagementController(
            IStoreNameNormalizationService storeNameNormalizationService,
            ILogger<StoreManagementController> logger)
        {
            _storeNameNormalizationService = storeNameNormalizationService;
            _logger = logger;
        }

        public async Task<IActionResult> Normalize()
        {
            var userEmail = GetUserEmail();

            if (string.IsNullOrEmpty(userEmail))
            {
                TempData["Error"] = "Unable to retrieve your email address. Please try logging in again.";
                return RedirectToReceipts();
            }

            try
            {
                _logger.LogInformation("Finding chain stores for user: {UserEmail}", userEmail);
                var mappings = await _storeNameNormalizationService.FindAndNormalizeChainStoresAsync(userEmail);

                if (!mappings.Any())
                {
                    TempData["Info"] = "No chain stores found to normalize.";
                    return RedirectToReceipts();
                }

                ViewBag.Mappings = mappings;
                return View(mappings);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error finding chain stores for user {UserEmail}", userEmail);
                TempData["Error"] = "An error occurred while analyzing store names.";
                return RedirectToReceipts();
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApplyNormalization([FromForm] Dictionary<string, string> mappings)
        {
            var userEmail = GetUserEmail();

            if (string.IsNullOrEmpty(userEmail))
            {
                TempData["Error"] = "Unable to retrieve your email address. Please try logging in again.";
                return RedirectToReceipts();
            }

            try
            {
                _logger.LogInformation("Applying store name normalization for user: {UserEmail}", userEmail);
                int updatedCount = await _storeNameNormalizationService.RenameChainStoresAsync(userEmail, mappings);

                TempData["Success"] = $"Successfully normalized {updatedCount} receipt(s).";
                return RedirectToReceipts();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error applying store normalization for user {UserEmail}", userEmail);
                TempData["Error"] = "An error occurred while normalizing store names.";
                return RedirectToReceipts();
            }
        }
    }
}