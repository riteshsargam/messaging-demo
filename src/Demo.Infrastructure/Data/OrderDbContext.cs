using Demo.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Demo.Infrastructure.Data;

public class OrderDbContext(
    DbContextOptions<OrderDbContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasKey(order => order.Id);

            entity.Property(order => order.Customer)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(order => order.Amount)
                .HasColumnType("decimal(18,2)");

            entity.Property(order => order.CreatedAt)
                .IsRequired();
        });

        modelBuilder.Entity<OutboxMessage>(entity =>
        {
            entity.HasKey(message => message.Id);

            entity.Property(message => message.Destination)
                .IsRequired()
                .HasMaxLength(50);

            entity.Property(message => message.MessageType)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(message => message.Payload)
                .IsRequired();

            entity.Property(message => message.CreatedAt)
                .IsRequired();

            entity.Property(message => message.Error)
                .HasMaxLength(4000);

            entity.HasIndex(message => message.PublishedAt);
        });
    }
}