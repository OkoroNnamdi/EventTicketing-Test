using System;

namespace EventTicketing.Core.Models
{
	public class InitializeEventRequest
	{
		public string Name { get; set; }
		public int TotalTickets { get; set; }

		public InitializeEventRequest(string name, int totalTickets)
		{
			Name = name;
			TotalTickets = totalTickets;
		}
	}

	public class InitializeEventResponse
	{
		public Guid EventId { get; set; }
		public string Name { get; set; }
		public int TotalTickets { get; set; }

		public InitializeEventResponse(Guid eventId, string name, int totalTickets)
		{
			EventId = eventId;
			Name = name;
			TotalTickets = totalTickets;
		}
	}

	public class BookRequest
	{
		public Guid EventId { get; set; }
		public string UserId { get; set; }

		public BookRequest(Guid eventId, string userId)
		{
			EventId = eventId;
			UserId = userId;
		}
	}

	public class BookResponse
	{
		public bool Success { get; set; }
		public string Message { get; set; }
		public Guid? OrderId { get; set; }

		public BookResponse(bool success, string message, Guid? orderId)
		{
			Success = success;
			Message = message;
			OrderId = orderId;
		}
	}

	public class CancelRequest
	{
		public Guid EventId { get; set; }
		public string UserId { get; set; }

		public CancelRequest(Guid eventId, string userId)
		{
			EventId = eventId;
			UserId = userId;
		}
	}

	public class StatusResponse
	{
		public Guid EventId { get; set; }
		public string Name { get; set; }
		public int TotalTickets { get; set; }
		public int AvailableTickets { get; set; }
		public int WaitingListCount { get; set; }

		public StatusResponse(Guid eventId, string name, int totalTickets, int availableTickets, int waitingListCount)
		{
			EventId = eventId;
			Name = name;
			TotalTickets = totalTickets;
			AvailableTickets = availableTickets;
			WaitingListCount = waitingListCount;
		}
	}
}
