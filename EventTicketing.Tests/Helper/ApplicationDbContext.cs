using EventTicketing.Core.Models;
using EventTicketing.Core.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using System.Threading.Tasks;

namespace EventTicketing.Infrastructure
{
	public class ApplicationDbContext : DbContext, IApplicationDbContext
	{
		public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
			: base(options) { }

		public DbSet<EventEntity> Events { get; set; }
		public DbSet<Order> Orders { get; set; }
		public DbSet<WaitingListEntry> WaitingListEntries { get; set; }

		// Make this method virtual so it can be overridden in tests
		public virtual Task<IDbContextTransaction> BeginTransactionAsync()
		{
			return Database.BeginTransactionAsync();
		}

		public override Task<int> SaveChangesAsync(System.Threading.CancellationToken cancellationToken = default)
		{
			return base.SaveChangesAsync(cancellationToken);
		}
	}
}
