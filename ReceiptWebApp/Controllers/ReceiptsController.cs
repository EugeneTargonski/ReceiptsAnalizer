using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using ReceiptWebApp.Configuration;
using ReceiptWebApp.Data.Entities;
using ReceiptWebApp.Data.Repositories;
using ReceiptWebApp.Models;

namespace ReceiptWebApp.Controllers
{
    [Authorize(Policy = "AuthorizedUser")]
    public class ReceiptsController : BaseController
    {
        private readonly IReceiptRepository _receiptRepository;
        private readonly IUserRepository _userRepository;
        private readonly CurrencyOptions _currencyOptions;
        private readonly ILogger<ReceiptsController> _logger;

        public ReceiptsController(
            IReceiptRepository receiptRepository,
            IUserRepository userRepository,
            IOptions<CurrencyOptions> currencyOptions,
            ILogger<ReceiptsController> logger)
        {
            _receiptRepository = receiptRepository;
            _userRepository = userRepository;
            _currencyOptions = currencyOptions.Value;
            _logger = logger;
        }

        public async Task<IActionResult> Index(
            string? storeName, 
            DateTime? startDate, 
            DateTime? endDate, 
            double? minSum, 
            double? maxSum,
            string sortBy = "TransactionDate",
            bool sortDescending = true)
        {
            var userEmail = GetUserEmail();

            if (string.IsNullOrEmpty(userEmail))
            {
                TempData["Error"] = "Unable to retrieve your email address. Please try logging in again.";
                return RedirectToHome();
            }

            var receipts = await _receiptRepository.GetByUserEmailAsync(userEmail);

            // Apply filters
            var filteredReceipts = receipts.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(storeName))
            {
                filteredReceipts = filteredReceipts.Where(r =>
                    r.StoreName.Contains(storeName, StringComparison.OrdinalIgnoreCase));
            }

            if (startDate.HasValue)
            {
                filteredReceipts = filteredReceipts.Where(r => r.TransactionDateTime >= startDate.Value);
            }

            if (endDate.HasValue)
            {
                var endDateTime = endDate.Value.Date.AddDays(1).AddTicks(-1);
                filteredReceipts = filteredReceipts.Where(r => r.TransactionDateTime <= endDateTime);
            }

            if (minSum.HasValue)
            {
                filteredReceipts = filteredReceipts.Where(r => r.Sum >= minSum.Value);
            }

            if (maxSum.HasValue)
            {
                filteredReceipts = filteredReceipts.Where(r => r.Sum <= maxSum.Value);
            }

            // Apply sorting
            var sortedReceipts = sortBy switch
            {
                "StoreName" => sortDescending 
                    ? filteredReceipts.OrderByDescending(r => r.StoreName).ThenByDescending(r => r.TransactionDateTime)
                    : filteredReceipts.OrderBy(r => r.StoreName).ThenBy(r => r.TransactionDateTime),
                "UploadDate" => sortDescending 
                    ? filteredReceipts.OrderByDescending(r => r.UploadedAt)
                    : filteredReceipts.OrderBy(r => r.UploadedAt),
                "Sum" => sortDescending 
                    ? filteredReceipts.OrderByDescending(r => r.Sum)
                    : filteredReceipts.OrderBy(r => r.Sum),
                "TransactionDate" or _ => sortDescending 
                    ? filteredReceipts.OrderByDescending(r => r.TransactionDateTime)
                    : filteredReceipts.OrderBy(r => r.TransactionDateTime)
            };

            var viewModel = new ReceiptListViewModel
            {
                Receipts = sortedReceipts.Select(r => new ReceiptDetailDto
                {
                    Id = r.Id,
                    StoreName = r.StoreName,
                    Sum = r.Sum,
                    Currency = r.Currency,
                    TransactionDateTime = r.TransactionDateTime,
                    UploadedAt = r.UploadedAt,
                    Products = r.Products.Select(p => new ReceiptProductDto
                    {
                        ProductName = p.ProductName,
                        Category = p.Category,
                        Price = p.Price,
                        Quantity = p.Quantity,
                        TotalPrice = p.TotalPrice
                    }).ToList()
                }).ToList(),

                Filter = new ReceiptFilterDto
                {
                    StoreName = storeName,
                    StartDate = startDate,
                    EndDate = endDate,
                    MinSum = minSum,
                    MaxSum = maxSum
                },

                SortBy = sortBy,
                SortDescending = sortDescending,

                AvailableStores = receipts
                    .Select(r => r.StoreName)
                    .Distinct()
                    .OrderBy(s => s)
                    .ToList()
            };

            return View(viewModel);
        }

        public async Task<IActionResult> Create()
        {
            var userEmail = GetUserEmail();
            var currency = "USD";

            if (!string.IsNullOrEmpty(userEmail))
            {
                var user = await _userRepository.GetByEmailAsync(userEmail);
                currency = user?.DefaultCurrency ?? "USD";
            }

            var viewModel = new CreateReceiptViewModel
            {
                TransactionDateTime = DateTime.Now,
                Currency = currency
            };

            ViewBag.SupportedCurrencies = _currencyOptions.SupportedCurrencies;

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateReceiptViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.SupportedCurrencies = _currencyOptions.SupportedCurrencies;
                return View(model);
            }

            var userEmail = GetUserEmail();

            if (string.IsNullOrEmpty(userEmail))
            {
                TempData["Error"] = "Unable to retrieve your email address. Please try logging in again.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                var receipt = new Receipt
                {
                    UserEmail = userEmail,
                    StoreName = model.StoreName,
                    Currency = model.Currency,
                    TransactionDateTime = model.TransactionDateTime,
                    UploadedAt = DateTime.UtcNow,
                    Products = model.Products.Select(p => new ReceiptProduct
                    {
                        ProductName = p.ProductName,
                        Category = p.Category,
                        Price = p.Price,
                        Quantity = p.Quantity,
                        TotalPrice = p.TotalPrice
                    }).ToList()
                };

                receipt.Sum = receipt.Products.Sum(p => p.TotalPrice);

                await _receiptRepository.CreateAsync(receipt);

                TempData["Success"] = "Receipt created successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating manual receipt for user {UserEmail}", userEmail);
                TempData["Error"] = "An error occurred while creating the receipt.";
                ViewBag.SupportedCurrencies = _currencyOptions.SupportedCurrencies;
                return View(model);
            }
        }

        public async Task<IActionResult> Edit(string id)
        {
            var userEmail = GetUserEmail();

            if (string.IsNullOrEmpty(userEmail))
            {
                TempData["Error"] = "Unable to retrieve your email address. Please try logging in again.";
                return RedirectToAction(nameof(Index));
            }

            var receipt = await _receiptRepository.GetByIdAsync(id, userEmail);

            if (receipt == null)
            {
                TempData["Error"] = "Receipt not found.";
                return RedirectToAction(nameof(Index));
            }

            var viewModel = new EditReceiptViewModel
            {
                Id = receipt.Id,
                StoreName = receipt.StoreName,
                Currency = receipt.Currency,
                TransactionDateTime = receipt.TransactionDateTime,
                Sum = receipt.Sum,
                Products = receipt.Products.Select(p => new EditReceiptProductViewModel
                {
                    ProductName = p.ProductName,
                    Category = p.Category,
                    Price = p.Price,
                    Quantity = p.Quantity,
                    TotalPrice = p.TotalPrice
                }).ToList()
            };

            ViewBag.SupportedCurrencies = _currencyOptions.SupportedCurrencies;

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EditReceiptViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.SupportedCurrencies = _currencyOptions.SupportedCurrencies;
                return View(model);
            }

            var userEmail = GetUserEmail();

            if (string.IsNullOrEmpty(userEmail))
            {
                TempData["Error"] = "Unable to retrieve your email address. Please try logging in again.";
                return RedirectToAction(nameof(Index));
            }

            var receipt = await _receiptRepository.GetByIdAsync(model.Id, userEmail);

            if (receipt == null)
            {
                TempData["Error"] = "Receipt not found.";
                return RedirectToAction(nameof(Index));
            }

            // Update receipt properties
            receipt.StoreName = model.StoreName;
            receipt.Currency = model.Currency;
            receipt.TransactionDateTime = model.TransactionDateTime;
            receipt.Sum = model.Sum;
            receipt.Products = model.Products.Select(p => new ReceiptProduct
            {
                ProductName = p.ProductName,
                Category = p.Category,
                Price = p.Price,
                Quantity = p.Quantity,
                TotalPrice = p.TotalPrice
            }).ToList();

            try
            {
                await _receiptRepository.UpdateAsync(receipt);
                TempData["Success"] = "Receipt updated successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating receipt {ReceiptId}", model.Id);
                TempData["Error"] = "An error occurred while updating the receipt.";
                ViewBag.SupportedCurrencies = _currencyOptions.SupportedCurrencies;
                return View(model);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            var userEmail = GetUserEmail();

            if (string.IsNullOrEmpty(userEmail))
            {
                TempData["Error"] = "Unable to retrieve your email address. Please try logging in again.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                var deleted = await _receiptRepository.DeleteAsync(id, userEmail);

                if (deleted)
                {
                    TempData["Success"] = "Receipt deleted successfully.";
                }
                else
                {
                    TempData["Error"] = "Receipt not found.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting receipt {ReceiptId}", id);
                TempData["Error"] = "An error occurred while deleting the receipt.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}