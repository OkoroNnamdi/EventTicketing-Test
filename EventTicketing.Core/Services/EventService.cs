
//using EventTicketing.Core.Models;
//using Microsoft.EntityFrameworkCore;
//using System;
//using System.Collections.Concurrent;
//using System.Collections.Generic;
//using System.Linq;
//using System.Threading;
//using System.Threading.Tasks;

//namespace EventTicketing.Core.Services
//{
//	public class EventService : IEventService
//	{
//		private readonly IApplicationDbContext _db;
//		// runtime in-memory store for availability and waiting lists
//		private readonly ConcurrentDictionary<Guid, Queue<WaitingListEntry>> _waitingLists = new();
//		private readonly ConcurrentDictionary<Guid, SemaphoreSlim> _locks = new();
//		private readonly ConcurrentDictionary<Guid, int> _runtimeTicketsSold = new();

//		public EventService(IApplicationDbContext db)
//		{
//			_db = db;
//		}

//		private SemaphoreSlim GetLock(Guid eventId)
//		{
//			return _locks.GetOrAdd(eventId, _ => new SemaphoreSlim(1, 1));
//		}

//		public async Task<InitializeEventResponse> InitializeAsync(InitializeEventRequest req)
//		{
//			var ev = new EventEntity
//			{
//				Id = Guid.NewGuid(),
//				Name = req.Name,
//				TotalTickets = req.TotalTickets,
//				TicketsSold = 0
//			};

//			_db.Events.Add(ev);
//			await _db.SaveChangesAsync();

//			// initialize runtime trackers
//			_runtimeTicketsSold[ev.Id] = 0;
//			_waitingLists[ev.Id] = new Queue<WaitingListEntry>();
//			_locks.GetOrAdd(ev.Id, _ => new SemaphoreSlim(1, 1));

//			return new InitializeEventResponse(ev.Id, ev.Name, ev.TotalTickets);
//		}
//		public async Task<BookResponse> BookAsync(BookRequest req)
//		{
//			var ev = await _db.Events.FindAsync(req.EventId);
//			if (ev == null)
//				return new BookResponse(false, "Event not found", null);

//			var sem = GetLock(req.EventId);
//			await sem.WaitAsync();
//			try
//			{
//				_runtimeTicketsSold.TryGetValue(req.EventId, out int runtimeSold);
//				int available = ev.TotalTickets - runtimeSold;
//				if (available <= 0)
//				{
//					var queue = _waitingLists.GetOrAdd(req.EventId, _ => new Queue<WaitingListEntry>());
//					if (queue.Any(x => x.UserId == req.UserId))
//						return new BookResponse(false, "Already on waiting list", null);

//					var entry = new WaitingListEntry { UserId = req.UserId };
//					queue.Enqueue(entry);
//					return new BookResponse(false, "Sold out; added to waiting list", null);
//				}

//				using var trx = await _db.BeginTransactionAsync();
//				try
//				{
//					var order = new Order
//					{
//						Id = Guid.NewGuid(),
//						EventId = req.EventId,
//						UserId = req.UserId,
//						CreatedAt = DateTime.UtcNow,
//						Cancelled = false
//					};

//					_db.Orders.Add(order);

//					ev.TicketsSold += 1;
//					_db.Events.Update(ev);

//					await _db.SaveChangesAsync();
//					await trx.CommitAsync();

//					_runtimeTicketsSold.AddOrUpdate(req.EventId, 1, (_, prev) => prev + 1);

//					return new BookResponse(true, "Ticket booked", order.Id);
//				}
//				catch
//				{
//					await trx.RollbackAsync();
//					throw;
//				}
//			}
//			finally
//			{
//				sem.Release();
//			}
//		}


//		public async Task<BookResponse> CancelAsync(CancelRequest req)
//		{
//			var ev = await _db.Events.FindAsync(req.EventId);
//			if (ev == null)
//				return new BookResponse(false, "Event not found", null);

//			var sem = GetLock(req.EventId);
//			await sem.WaitAsync();
//			try
//			{
//				// find active order for user
//				var order = await _db.Orders
//					.Where(o => o.EventId == req.EventId && o.UserId == req.UserId && !o.Cancelled)
//					.OrderBy(o => o.CreatedAt)
//					.FirstOrDefaultAsync();

//				if (order == null)
//					return new BookResponse(false, "No active booking found for user", null);

//				using var trx = await _db.BeginTransactionAsync();

//				try
//				{
//					order.Cancelled = true;
//					_db.Orders.Update(order);

//					ev.TicketsSold = Math.Max(0, ev.TicketsSold - 1);
//					_db.Events.Update(ev);

//					await _db.SaveChangesAsync();
//					await trx.CommitAsync();

//					// update runtime counters
//					_runtimeTicketsSold.AddOrUpdate(req.EventId, 0, (_, prev) => Math.Max(0, prev - 1));

//					// assign to waiting list if present
//					var queue = _waitingLists.GetOrAdd(req.EventId, _ => new Queue<WaitingListEntry>());
//					if (queue.Count > 0)
//					{
//						var next = queue.Dequeue();
//						// create order for next
//						var newOrder = new Order
//						{
//							Id = Guid.NewGuid(),
//							EventId = req.EventId,
//							UserId = next.UserId,
//							CreatedAt = DateTime.UtcNow,
//							Cancelled = false
//						};

//						using var trx2 = await _db.BeginTransactionAsync();
//						try
//						{
//							_db.Orders.Add(newOrder);

//							ev.TicketsSold += 1;
//							_db.Events.Update(ev);

//							await _db.SaveChangesAsync();
//							await trx2.CommitAsync();

//							_runtimeTicketsSold.AddOrUpdate(req.EventId, 1, (_, prev) => prev + 1);
//							return new BookResponse(true, $"Cancelled and re-assigned to waiting user {next.UserId}", newOrder.Id);
//						}
//						catch
//						{
//							await trx2.RollbackAsync();
//							// re-enqueue on failure at the front
//							var newQueue = new Queue<WaitingListEntry>();
//							newQueue.Enqueue(next);
//							foreach (var item in queue) newQueue.Enqueue(item);
//							_waitingLists[req.EventId] = newQueue;
//							throw;
//						}
//					}

//					return new BookResponse(true, "Booking cancelled", null);
//				}
//				catch
//				{
//					await trx.RollbackAsync();
//					throw;
//				}
//			}
//			finally
//			{
//				sem.Release();
//			}
//		}

//		public async Task<StatusResponse?> GetStatusAsync(Guid eventId)
//		{
//			var ev = await _db.Events.FindAsync(eventId);
//			if (ev == null) return null;
//			_runtimeTicketsSold.TryGetValue(eventId, out int runtimeSold);
//			int available = Math.Max(0, ev.TotalTickets - runtimeSold);
//			var queue = _waitingLists.GetOrAdd(eventId, _ => new Queue<WaitingListEntry>());
//			return new StatusResponse(eventId, ev.Name, ev.TotalTickets, available, queue.Count);
//		}
//		public async Task RebuildRuntimeStateAsync()
//		{
//			var events = await _db.Events.ToListAsync();
//			foreach (var ev in events)
//			{
//				var sold = await _db.Orders.CountAsync(o => o.EventId == ev.Id && !o.Cancelled);
//				_runtimeTicketsSold[ev.Id] = sold;
//				// load waiting list from table if you persist it; otherwise ensure empty queue
//				_waitingLists[ev.Id] = new Queue<WaitingListEntry>();
//			}
//		}

//	}
//}
using EventTicketing.Core.Models;
using EventTicketing.Core.Models.DTOs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace EventTicketing.Core.Services
{
	public class EventService : IEventService
	{
		private readonly IApplicationDbContext _db;
		private readonly ILogger<EventService> _logger;

		// runtime in-memory store for availability and waiting lists
		private readonly ConcurrentDictionary<Guid, Queue<WaitingListEntry>> _waitingLists = new();
		private readonly ConcurrentDictionary<Guid, SemaphoreSlim> _locks = new();
		private readonly ConcurrentDictionary<Guid, int> _runtimeTicketsSold = new();

		public EventService(IApplicationDbContext db, ILogger<EventService> logger)
		{
			_db = db;
			_logger = logger;
		}

		private SemaphoreSlim GetLock(Guid eventId) =>
			_locks.GetOrAdd(eventId, _ => new SemaphoreSlim(1, 1));

		public async Task<InitializeEventResponse> InitializeAsync(InitializeEventRequest req)
		{
			try
			{
				var ev = new EventEntity
				{
					Id = Guid.NewGuid(),
					Name = req.Name,
					TotalTickets = req.TotalTickets,
					TicketsSold = 0
				};

				_db.Events.Add(ev);
				await _db.SaveChangesAsync();

				_runtimeTicketsSold[ev.Id] = 0;
				_waitingLists[ev.Id] = new Queue<WaitingListEntry>();
				_locks.GetOrAdd(ev.Id, _ => new SemaphoreSlim(1, 1));

				_logger.LogInformation(
					"Initialized event {EventId} '{Name}' with {TotalTickets} tickets",
					ev.Id, ev.Name, ev.TotalTickets
				);

				return new InitializeEventResponse(ev.Id, ev.Name, ev.TotalTickets);
			}
			catch (DbUpdateException dbEx)
			{
				_logger.LogError(dbEx, "Database error while initializing event '{Name}'", req.Name);
				throw new InvalidOperationException("A database error occurred while initializing the event.", dbEx);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Unexpected error while initializing event '{Name}'", req.Name);
				throw new InvalidOperationException("An unexpected error occurred while initializing the event.", ex);
			}
		}


		public async Task<BookResponse> BookAsync(BookRequest req)
		{
			_logger.LogInformation("Book request: Event={EventId}, User={UserId}", req.EventId, req.UserId);

			var ev = await _db.Events.FindAsync(req.EventId);
			if (ev == null)
			{
				_logger.LogWarning("Book failed: Event {EventId} not found", req.EventId);
				return new BookResponse(false, "Event not found", null);
			}

			var sem = GetLock(req.EventId);
			await sem.WaitAsync();
			try
			{
				_runtimeTicketsSold.TryGetValue(req.EventId, out int runtimeSold);
				int available = ev.TotalTickets - runtimeSold;
				_logger.LogDebug("Event {EventId}: Total={Total}, RuntimeSold={RuntimeSold}, Available={Available}", ev.Id, ev.TotalTickets, runtimeSold, available);

				if (available <= 0)
				{
					// persisted waiting list
					var existing = await _db.WaitingListEntries
						.Where(w => w.EventId == req.EventId && w.UserId == req.UserId)
						.FirstOrDefaultAsync();

					if (existing != null)
					{
						_logger.LogInformation("User {UserId} already on waiting list for Event {EventId}", req.UserId, req.EventId);
						return new BookResponse(false, "Already on waiting list", null);
					}

					var entry = new WaitingListEntry
					{
						EventId = req.EventId,
						UserId = req.UserId,
						EnqueuedAt = DateTime.UtcNow
					};

					_db.WaitingListEntries.Add(entry);
					await _db.SaveChangesAsync();

					// keep in-memory queue in sync
					var queue = _waitingLists.GetOrAdd(req.EventId, _ => new Queue<WaitingListEntry>());
					queue.Enqueue(entry);

					_logger.LogInformation("User {UserId} added to waiting list for Event {EventId}", req.UserId, req.EventId);
					return new BookResponse(false, "Sold out; added to waiting list", null);
				}

				// allocate ticket (transactional)
				using var trx = await _db.BeginTransactionAsync();
				try
				{
					var order = new Order
					{
						Id = Guid.NewGuid(),
						EventId = req.EventId,
						UserId = req.UserId,
						CreatedAt = DateTime.UtcNow,
						Cancelled = false,
						Status = "pending"
					};

					_db.Orders.Add(order);
					ev.TicketsSold += 1;
					_db.Events.Update(ev);

					await _db.SaveChangesAsync();
					await trx.CommitAsync();

					_runtimeTicketsSold.AddOrUpdate(req.EventId, 1, (_, prev) => prev + 1);

					_logger.LogInformation("Ticket booked: Order {OrderId} for Event {EventId} User {UserId}", order.Id, req.EventId, req.UserId);
					return new BookResponse(true, "Ticket booked", order.Id);
				}
				catch (Exception ex)
				{
					await trx.RollbackAsync();
					_logger.LogError(ex, "Booking transaction failed for Event {EventId} User {UserId}", req.EventId, req.UserId);
					throw;
				}
			}
			finally
			{
				sem.Release();
			}
		}

		public async Task<BookResponse> CancelAsync(CancelRequest req)
		{
			_logger.LogInformation("Cancel request: Event={EventId}, User={UserId}", req.EventId, req.UserId);

			var ev = await _db.Events.FindAsync(req.EventId);
			if (ev == null)
			{
				_logger.LogWarning("Cancel failed: Event {EventId} not found", req.EventId);
				return new BookResponse(false, "Event not found", null);
			}

			var sem = GetLock(req.EventId);
			await sem.WaitAsync();
			try
			{
				var order = await _db.Orders
					.Where(o => o.EventId == req.EventId && o.UserId == req.UserId && !o.Cancelled)
					.OrderBy(o => o.CreatedAt)
					.FirstOrDefaultAsync();

				if (order == null)
				{
					_logger.LogInformation("Cancel: No active booking found for User {UserId} on Event {EventId}", req.UserId, req.EventId);
					return new BookResponse(false, "No active booking found for user", null);
				}

				// Start a single transaction to cancel and (optionally) reassign atomically
				using var trx = await _db.BeginTransactionAsync();
				try
				{
					// cancel the order
					order.Cancelled = true;
					_db.Orders.Update(order);

					// decrement persistent tickets sold (never negative)
					ev.TicketsSold = Math.Max(0, ev.TicketsSold - 1);
					_db.Events.Update(ev);

					// find earliest waiting list entry (persisted)
					var nextEntry = await _db.WaitingListEntries
						.Where(w => w.EventId == req.EventId)
						.OrderBy(w => w.EnqueuedAt)
						.FirstOrDefaultAsync();

					Guid? newOrderId = null;
					string reassignedTo = null;

					if (nextEntry != null)
					{
						// remove waiting list entry from DB
						_db.WaitingListEntries.Remove(nextEntry);

						// create order for next
						var newOrder = new Order
						{
							Id = Guid.NewGuid(),
							EventId = req.EventId,
							UserId = nextEntry.UserId,
							CreatedAt = DateTime.UtcNow,
							Cancelled = false,
							 Status = "Booked" // ✅ add this
						};

						_db.Orders.Add(newOrder);

						// increment tickets sold (net effect cancels then assigns -> no change, but keep for consistency)
						ev.TicketsSold += 1;
						_db.Events.Update(ev);

						await _db.SaveChangesAsync();
						newOrderId = newOrder.Id;
						reassignedTo = nextEntry.UserId;
					}
					else
					{
						// no waiting user: just commit cancellation (ticket returned to pool)
						await _db.SaveChangesAsync();
					}

					await trx.CommitAsync();

					// update runtime counters
					_runtimeTicketsSold.AddOrUpdate(req.EventId, 0, (_, prev) => Math.Max(0, prev - 1));

					// update in-memory queue to reflect persisted waiting list removal
					if (reassignedTo != null)
					{
						// reload queue from DB to keep consistent (simple and safe)
						await RefreshInMemoryWaitingQueue(req.EventId);
						_logger.LogInformation("Booking cancelled and re-assigned Event={EventId} to User={UserId}", req.EventId, reassignedTo);
						return new BookResponse(true, $"Cancelled and re-assigned to waiting user {reassignedTo}", newOrderId);
					}

					_logger.LogInformation("Booking cancelled for User {UserId} on Event {EventId}", req.UserId, req.EventId);
					return new BookResponse(true, "Booking cancelled", null);
				}
				catch (Exception ex)
				{
					await trx.RollbackAsync();
					_logger.LogError(ex, "Cancellation transaction failed for Event {EventId} User {UserId}", req.EventId, req.UserId);
					throw;
				}
			}
			finally
			{
				sem.Release();
			}
		}

		public async Task<StatusResponse?> GetStatusAsync(Guid eventId)
		{
			var ev = await _db.Events.FindAsync(eventId);
			if (ev == null) return null;

			_runtimeTicketsSold.TryGetValue(eventId, out int runtimeSold);
			int available = Math.Max(0, ev.TotalTickets - runtimeSold);

			// Ensure in-memory waiting queue exists and is synced
			if (!_waitingLists.ContainsKey(eventId))
			{
				await RefreshInMemoryWaitingQueue(eventId);
			}

			var queue = _waitingLists.GetOrAdd(eventId, _ => new Queue<WaitingListEntry>());

			return new StatusResponse(eventId, ev.Name, ev.TotalTickets, available, queue.Count);
		}

		public async Task RebuildRuntimeStateAsync()
		{
			_logger.LogInformation("Rebuilding runtime state from database...");
			var events = await _db.Events.ToListAsync();
			foreach (var ev in events)
			{
				var sold = await _db.Orders.CountAsync(o => o.EventId == ev.Id && !o.Cancelled);
				_runtimeTicketsSold[ev.Id] = sold;

				// load persisted waiting list into in-memory queue ordered by EnqueuedAt
				var persisted = await _db.WaitingListEntries
					.Where(w => w.EventId == ev.Id)
					.OrderBy(w => w.EnqueuedAt)
					.ToListAsync();

				var q = new Queue<WaitingListEntry>(persisted);
				_waitingLists[ev.Id] = q;

				_locks.GetOrAdd(ev.Id, _ => new SemaphoreSlim(1, 1));
				_logger.LogInformation("Event {EventId}: runtime sold={Sold}, waiting-list={WLCount}", ev.Id, sold, q.Count);
			}
		}

		/// <summary>
		/// Helper to refresh the in-memory waiting queue for an event from the persisted store.
		/// </summary>
		private async Task RefreshInMemoryWaitingQueue(Guid eventId)
		{
			var persisted = await _db.WaitingListEntries
				.Where(w => w.EventId == eventId)
				.OrderBy(w => w.EnqueuedAt)
				.ToListAsync();

			_waitingLists[eventId] = new Queue<WaitingListEntry>(persisted);
		}
		/// <summary>
		/// Returns available tickets for an event.
		/// </summary>
		public async Task<int> GetAvailableTicketsAsync(Guid eventId)
		{
			var evt = await _db.Events
				.AsNoTracking()
				.FirstOrDefaultAsync(e => e.Id == eventId);

			if (evt == null)
				throw new KeyNotFoundException("Event not found.");

			var bookedCount = await _db.Orders
				.CountAsync(o => o.EventId == eventId && o.Status == "Booked");

			var available = evt.TotalTickets - bookedCount;
			return available < 0 ? 0 : available;
		}
		/// <summary>
		/// Returns the waiting list for an event (user IDs and when they joined).
		/// </summary>
		public async Task<IEnumerable<WaitingUserDto>> GetWaitingListAsync(Guid eventId)
		{
			var waitingList = await _db.Orders
				.Where(o => o.EventId == eventId && o.Status == "Waiting")
				.OrderBy(o => o.CreatedAt)
				.Select(o => new WaitingUserDto
				{
					UserId = o.UserId,
					JoinedAt = o.CreatedAt
				})
				.ToListAsync();

			return waitingList;
		}
	}
}
