using Microsoft.EntityFrameworkCore;

namespace ReceiptWebApp.Data.Repositories;

public class UserRepository : IUserRepository
{
    private readonly ReceiptDbContext _context;
    private readonly ILogger<UserRepository> _logger;

    public UserRepository(ReceiptDbContext context, ILogger<UserRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<bool> IsAuthorizedUserAsync(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return false;
        }

        try
        {
            var user = await _context.Users
                .WithPartitionKey(email)
                .FirstOrDefaultAsync(u => u.UserEmail == email);

            return user != null && user.IsActive;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking authorization for user {Email}", email);
            return false;
        }
    }

    public async Task<Entities.User?> GetUserByEmailAsync(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return null;
        }

        try
        {
            return await _context.Users
                .WithPartitionKey(email)
                .FirstOrDefaultAsync(u => u.UserEmail == email);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving user {Email}", email);
            return null;
        }
    }

    public async Task<Entities.User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return null;
        }

        try
        {
            return await _context.Users
                .WithPartitionKey(email)
                .FirstOrDefaultAsync(u => u.UserEmail == email, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving user {Email}", email);
            return null;
        }
    }

    public async Task UpdateAsync(Entities.User user, CancellationToken cancellationToken = default)
    {
        try
        {
            _context.Users.Update(user);
            await _context.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Updated user {Email}", user.UserEmail);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating user {Email}", user.UserEmail);
            throw;
        }
    }
}