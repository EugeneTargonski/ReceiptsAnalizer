using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace ReceiptWebApp.Controllers
{
    public abstract class BaseController : Controller
    {
        protected string? GetUserEmail()
        {
            return User.FindFirstValue(ClaimTypes.Email)
                ?? User.FindFirstValue("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress")
                ?? User.FindFirstValue("email");
        }

        protected IActionResult RedirectToReceipts()
        {
            return RedirectToAction("Index", "Receipts");
        }

        protected IActionResult RedirectToHome()
        {
            return RedirectToAction("Index", "Home");
        }
    }
}