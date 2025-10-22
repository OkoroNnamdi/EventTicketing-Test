using EventTicketing.Core.Models;
using EventTicketing.Core.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System.Threading.Tasks;

namespace EventTicketing.Infrastructure
{
	public class ApplicationDbContext : IdentityDbContext<IdentityUser, IdentityRole, string>, IApplicationDbContext
	{
		public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
			: base(options) { }

		public DbSet<EventEntity> Events { get; set; } = null!;
		public DbSet<Order> Orders { get; set; } = null!;
		public DbSet<WaitingListEntry> WaitingListEntries { get; set; } = null!; // <- new

		public async Task<IDbContextTransaction> BeginTransactionAsync()
		{
			return await Database.BeginTransactionAsync();
		}

		protected override void OnModelCreating(ModelBuilder modelBuilder)
		{
			base.OnModelCreating(modelBuilder);

			modelBuilder.Entity<EventEntity>(b =>
			{
				b.HasKey(e => e.Id);
				b.Property(e => e.Name).IsRequired().HasMaxLength(200);
			});

			modelBuilder.Entity<Order>(b =>
			{
				b.HasKey(o => o.Id);
				b.Property(o => o.UserId).IsRequired().HasMaxLength(450);
				b.HasOne<EventEntity>()
				 .WithMany()
				 .HasForeignKey(o => o.EventId)
				 .OnDelete(DeleteBehavior.Cascade);
			});

			modelBuilder.Entity<WaitingListEntry>(b =>
			{
				b.HasKey(w => w.Id);
				b.Property(w => w.UserId).IsRequired().HasMaxLength(450);
				b.Property(w => w.EnqueuedAt).IsRequired();
				b.HasOne<EventEntity>()
				 .WithMany()
				 .HasForeignKey(w => w.EventId)
				 .OnDelete(DeleteBehavior.Cascade);
			});
		}
	}
}
