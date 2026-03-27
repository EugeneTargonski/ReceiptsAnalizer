using Microsoft.EntityFrameworkCore;
using ReceiptWebApp.Data.Entities;

namespace ReceiptWebApp.Data;

public class ReceiptDbContext : DbContext
{
    public ReceiptDbContext(DbContextOptions<ReceiptDbContext> options) 
        : base(options)
    {
    }

    public DbSet<Receipt> Receipts => Set<Receipt>();
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Receipt>(entity =>
        {
            // Set container name
            entity.ToContainer("Receipts");

            // Set partition key
            entity.HasPartitionKey(r => r.UserEmail);

            // Set primary key
            entity.HasKey(r => r.Id);

            // Configure properties
            entity.Property(r => r.Id)
                .ToJsonProperty("id");

            entity.Property(r => r.UserEmail)
                .IsRequired()
                .HasMaxLength(256);

            entity.Property(r => r.StoreName)
                .HasMaxLength(256);

            entity.Property(r => r.Sum)
                .IsRequired();

            entity.Property(r => r.TransactionDateTime)
                .IsRequired();

            entity.Property(r => r.UploadedAt)
                .IsRequired();

            // Configure Products as owned collection
            entity.OwnsMany(r => r.Products, product =>
            {
                product.Property(p => p.ProductName).HasMaxLength(256);
                product.Property(p => p.Category).HasMaxLength(100);
                product.Property(p => p.Price);
                product.Property(p => p.Quantity);
                product.Property(p => p.TotalPrice);
            });

            // Ignore PartitionKey as it's computed from UserEmail
            entity.Ignore(r => r.PartitionKey);
        });

        modelBuilder.Entity<User>(entity =>
        {
            // Set container name
            entity.ToContainer("Users");

            // Set partition key
            entity.HasPartitionKey(u => u.UserEmail);

            // Set primary key
            entity.HasKey(u => u.Id);

            // Configure discriminator
            entity.HasDiscriminator<string>("Discriminator")
                .HasValue<User>(nameof(User));

            // Configure properties
            entity.Property(u => u.Id)
                .ToJsonProperty("id");

            entity.Property(u => u.UserEmail)
                .IsRequired()
                .HasMaxLength(256);

            entity.Property(u => u.IsActive)
                .IsRequired();

            entity.Property(u => u.CreatedAt)
                .IsRequired();

            entity.Property(u => u.Discriminator)
                .IsRequired()
                .HasMaxLength(50);

            // Ignore PartitionKey as it's computed from UserEmail
            entity.Ignore(u => u.PartitionKey);
        });
    }
}