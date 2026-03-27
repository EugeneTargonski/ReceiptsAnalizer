using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ReceiptWebApp.Pages.Account;

public class LoginModel : PageModel
{
    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }
    
    [BindProperty(SupportsGet = true)]
    public string? Error { get; set; }

    public void OnGet()
    {
        // Just display the page
    }

    public IActionResult OnPostGoogleLogin()
    {
        var returnUrl = ReturnUrl ?? Url.Content("~/");
        
        var properties = new AuthenticationProperties
        {
            RedirectUri = returnUrl
        };
        
        return Challenge(properties, GoogleDefaults.AuthenticationScheme);
    }
}