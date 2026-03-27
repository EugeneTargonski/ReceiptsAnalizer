using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using ReceiptWebApp.Configuration;
using ReceiptWebApp.Services;

namespace ReceiptWebApp.Controllers
{
    [Authorize(Policy = "AuthorizedUser")]
    public class ReportsController : BaseController
    {
        private readonly ICategoryReportService _categoryReportService;
        private readonly ReportOptions _reportOptions;
        private readonly ILogger<ReportsController> _logger;

        public ReportsController(
            ICategoryReportService categoryReportService,
            IOptions<ReportOptions> reportOptions,
            ILogger<ReportsController> logger)
        {
            _categoryReportService = categoryReportService;
            _reportOptions = reportOptions.Value;
            _logger = logger;
        }

        public async Task<IActionResult> Category(DateTime? startDate, DateTime? endDate)
        {
            var userEmail = GetUserEmail();

            if (string.IsNullOrEmpty(userEmail))
            {
                TempData["Error"] = "Unable to retrieve your email address. Please try logging in again.";
                return RedirectToHome();
            }

            var report = await _categoryReportService.GenerateReportAsync(userEmail, startDate, endDate);

            // Pass the default period to the view
            ViewBag.DefaultPeriodDays = _reportOptions.DefaultPeriodDays;

            return View(report);
        }
    }
}