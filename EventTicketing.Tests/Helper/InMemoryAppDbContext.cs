using EventTicketing.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore;

public class InMemoryAppDbContext : ApplicationDbContext
{
	public InMemoryAppDbContext(DbContextOptions<ApplicationDbContext> options)
		: base(options) { }

	public override Task<IDbContextTransaction> BeginTransactionAsync()
	{
		return Task.FromResult<IDbContextTransaction>(new FakeDbContextTransaction());
	}
}
