using Xunit;
using Moq;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using EventTicketing.Core.Models;
using EventTicketing.Core.Services;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using EventTicketing.Infrastructure;

namespace EventTicketing.Tests.Services
{
	public class EventServiceTests
	{
		private readonly DbContextOptions<ApplicationDbContext> _dbOptions;

		public EventServiceTests()
		{
			_dbOptions = new DbContextOptionsBuilder<ApplicationDbContext>()
				.UseInMemoryDatabase(Guid.NewGuid().ToString()) // unique DB per test
				.Options;
		}

		private EventService CreateService(ApplicationDbContext db)
		{
			var logger = new LoggerFactory().CreateLogger<EventService>();
			return new EventService(db, logger);
		}

		[Fact]
		public async Task InitializeAsync_Should_Create_Event()
		{
			using var db = new ApplicationDbContext(_dbOptions);
			var service = CreateService(db);

			var req = new InitializeEventRequest("Test Event", 100);
			var result = await service.InitializeAsync(req);

			Assert.NotEqual(Guid.Empty, result.EventId);
			Assert.Equal("Test Event", result.Name);
			Assert.Equal(100, result.TotalTickets);

			var ev = await db.Events.FindAsync(result.EventId);
			Assert.NotNull(ev);
			Assert.Equal(0, ev.TicketsSold);
		}

		[Fact]
		public async Task BookAsync_Should_Create_Order_When_Tickets_Available()
		{
			using var db = new ApplicationDbContext(_dbOptions);
			var service = CreateService(db);

			// Arrange
			var ev = new EventEntity { Id = Guid.NewGuid(), Name = "Concert", TotalTickets = 5, TicketsSold = 0 };
			db.Events.Add(ev);
			await db.SaveChangesAsync();

			var req = new BookRequest(ev.Id, "user123");

			// Act
			var result = await service.BookAsync(req);

			// Assert
			Assert.True(result.Success);
			Assert.Equal("Ticket booked", result.Message);

			var order = await db.Orders.FindAsync(result.OrderId);
			Assert.NotNull(order);
			Assert.Equal(ev.Id, order.EventId);
			Assert.Equal("user123", order.UserId);
		}

		[Fact]
		public async Task BookAsync_Should_Add_To_WaitingList_When_SoldOut()
		{
			using var db = new ApplicationDbContext(_dbOptions);
			var service = CreateService(db);

			var ev = new EventEntity { Id = Guid.NewGuid(), Name = "Limited Show", TotalTickets = 0, TicketsSold = 0 };
			db.Events.Add(ev);
			await db.SaveChangesAsync();

			var req = new BookRequest(ev.Id, "waiting_user");

			var result = await service.BookAsync(req);

			Assert.False(result.Success);
			Assert.Equal("Sold out; added to waiting list", result.Message);

			var entry = await db.WaitingListEntries.FirstOrDefaultAsync(w => w.UserId == "waiting_user");
			Assert.NotNull(entry);
			Assert.Equal(ev.Id, entry.EventId);
		}

		[Fact]
		public async Task CancelAsync_Should_Cancel_Order_And_Free_Ticket()
		{
			using var db = new ApplicationDbContext(_dbOptions);
			var service = CreateService(db);

			var ev = new EventEntity { Id = Guid.NewGuid(), Name = "TechConf", TotalTickets = 10, TicketsSold = 1 };
			var order = new Order
			{
				Id = Guid.NewGuid(),
				EventId = ev.Id,
				UserId = "userA",
				Cancelled = false,
				Status = "Booked",
				CreatedAt = DateTime.UtcNow
			};

			db.Events.Add(ev);
			db.Orders.Add(order);
			await db.SaveChangesAsync();

			var req = new CancelRequest(ev.Id, "userA");
			var result = await service.CancelAsync(req);

			Assert.True(result.Success);
			Assert.Equal("Booking cancelled", result.Message);

			var updated = await db.Orders.FindAsync(order.Id);
			Assert.True(updated.Cancelled);
		}

		[Fact]
		public async Task CancelAsync_Should_Reassign_Ticket_To_Waiting_User()
		{
			using var db = new ApplicationDbContext(_dbOptions);
			var service = CreateService(db);

			var ev = new EventEntity { Id = Guid.NewGuid(), Name = "Play", TotalTickets = 1, TicketsSold = 1 };
			var activeOrder = new Order
			{
				Id = Guid.NewGuid(),
				EventId = ev.Id,
				UserId = "userA",
				Cancelled = false,
				Status = "Booked",
				CreatedAt = DateTime.UtcNow
			};

			var waiting = new WaitingListEntry
			{
				EventId = ev.Id,
				UserId = "userB",
				EnqueuedAt = DateTime.UtcNow.AddMinutes(-5)
			};

			db.Events.Add(ev);
			db.Orders.Add(activeOrder);
			db.WaitingListEntries.Add(waiting);
			await db.SaveChangesAsync();

			var result = await service.CancelAsync(new CancelRequest(ev.Id, "userA"));

			Assert.True(result.Success);
			Assert.Contains("re-assigned", result.Message);

			var newOrder = await db.Orders.FirstOrDefaultAsync(o => o.UserId == "userB" && !o.Cancelled);
			Assert.NotNull(newOrder);
		}

		
		[Fact]
		public async Task GetAvailableTicketsAsync_Should_Return_Remaining_Count()
		{
			using var db = new ApplicationDbContext(_dbOptions);
			var service = CreateService(db);

			var ev = new EventEntity { Id = Guid.NewGuid(), Name = "Show", TotalTickets = 3, TicketsSold = 0 };
			db.Events.Add(ev);

			db.Orders.Add(new Order
			{
				Id = Guid.NewGuid(),
				EventId = ev.Id,
				UserId = "U1",
				Status = "Booked",
				CreatedAt = DateTime.UtcNow
			});
			await db.SaveChangesAsync();

			var available = await service.GetAvailableTicketsAsync(ev.Id);

			Assert.Equal(2, available);
		}

		[Fact]
		public async Task GetWaitingListAsync_Should_Return_Waiting_Users()
		{
			using var db = new ApplicationDbContext(_dbOptions);
			var service = CreateService(db);

			var ev = new EventEntity { Id = Guid.NewGuid(), Name = "TestEvent", TotalTickets = 1 };
			db.Events.Add(ev);

			db.Orders.Add(new Order
			{
				Id = Guid.NewGuid(),
				EventId = ev.Id,
				UserId = "waitingUser",
				Status = "Waiting",
				CreatedAt = DateTime.UtcNow
			});
			await db.SaveChangesAsync();

			var result = await service.GetWaitingListAsync(ev.Id);

			var user = Assert.Single(result);
			Assert.Equal("waitingUser", user.UserId);
		}
	}
}
