namespace ReceiptWebApp.Data.Repositories;

public interface IUserRepository
{
    Task<bool> IsAuthorizedUserAsync(string email);
    Task<Entities.User?> GetUserByEmailAsync(string email);
    Task<Entities.User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task UpdateAsync(Entities.User user, CancellationToken cancellationToken = default);
}