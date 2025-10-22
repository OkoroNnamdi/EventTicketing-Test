using Microsoft.EntityFrameworkCore.Storage;
using System;
using System.Threading;
using System.Threading.Tasks;

public class FakeDbContextTransaction : IDbContextTransaction
{
	public Guid TransactionId => Guid.NewGuid();
	public void Commit() { }
	public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
	public void Rollback() { }
	public Task RollbackAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
	public void Dispose() { }
	public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
