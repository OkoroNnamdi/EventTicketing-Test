using EventTicketing.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System.Threading;
using System.Threading.Tasks;

namespace EventTicketing.Core.Services
{
	public interface IApplicationDbContext
	{
		DbSet<EventEntity> Events { get; set; }
		DbSet<Order> Orders { get; set; }
		DbSet<WaitingListEntry> WaitingListEntries { get; set; } // <- new

		Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
		Task<IDbContextTransaction> BeginTransactionAsync();
	}
}
