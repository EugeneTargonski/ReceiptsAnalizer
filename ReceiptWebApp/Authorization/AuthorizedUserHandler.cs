using Microsoft.AspNetCore.Authorization;
using ReceiptWebApp.Data.Repositories;
using System.Security.Claims;

namespace ReceiptWebApp.Authorization;

public class AuthorizedUserHandler : AuthorizationHandler<AuthorizedUserRequirement>
{
    private readonly IUserRepository _userRepository;
    private readonly ILogger<AuthorizedUserHandler> _logger;

    public AuthorizedUserHandler(IUserRepository userRepository, ILogger<AuthorizedUserHandler> logger)
    {
        _userRepository = userRepository;
        _logger = logger;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        AuthorizedUserRequirement requirement)
    {
        var emailClaim = context.User.FindFirst(ClaimTypes.Email) 
                      ?? context.User.FindFirst("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress")
                      ?? context.User.FindFirst("email");

        if (emailClaim == null)
        {
            _logger.LogWarning("No email claim found for user");
            return;
        }

        var isAuthorized = await _userRepository.IsAuthorizedUserAsync(emailClaim.Value);

        if (isAuthorized)
        {
            _logger.LogInformation("User {Email} is authorized", emailClaim.Value);
            context.Succeed(requirement);
        }
        else
        {
            _logger.LogWarning("User {Email} is not authorized (not in Users container or inactive)", emailClaim.Value);
        }
    }
}