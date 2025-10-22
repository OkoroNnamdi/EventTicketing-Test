using EventTicketing.Core.Models;
using EventTicketing.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventTicketing.Api.Controllers
{
	[ApiController]
	[Route("api/[controller]")]
	public class EventController : ControllerBase
	{
		private readonly IEventService _eventService;
		private readonly ILogger<EventController> _logger;

		public EventController(IEventService eventService, ILogger<EventController> logger)
		{
			_eventService = eventService;
			_logger = logger;
		}

		/// <summary>
		/// Initialize a new event with a total number of tickets.
		/// </summary>
		[HttpPost("initialize")]
		//[Authorize(Roles = "Admin")]
		public async Task<IActionResult> Initialize([FromBody] InitializeEventRequest req)
		{
			if (req == null || string.IsNullOrWhiteSpace(req.Name) || req.TotalTickets <= 0)
				return BadRequest("Invalid event data.");

			var result = await _eventService.InitializeAsync(req);
			return Ok(result);
		}

		/// <summary>
		/// Book a ticket for a user.
		/// </summary>
		[HttpPost("book")]
		//[Authorize]
		public async Task<IActionResult> Book([FromBody] BookRequest req)
		{
			if (req == null || req.EventId == Guid.Empty || string.IsNullOrWhiteSpace(req.UserId))
				return BadRequest("Invalid booking request.");

			var result = await _eventService.BookAsync(req);
			return Ok(result);
		}

		/// <summary>
		/// Cancel a booking for a user.
		/// </summary>
		[HttpPost("cancel")]
		//[Authorize]
		public async Task<IActionResult> Cancel([FromBody] CancelRequest req)
		{
			if (req == null || req.EventId == Guid.Empty || string.IsNullOrWhiteSpace(req.UserId))
				return BadRequest("Invalid cancel request.");

			var result = await _eventService.CancelAsync(req);
			return Ok(result);
		}

		/// <summary>
		/// Get the current status of an event.
		/// </summary>
		[HttpGet("status/{eventId:guid}")]
		[AllowAnonymous]
		public async Task<IActionResult> GetStatus(Guid eventId)
		{
			var status = await _eventService.GetStatusAsync(eventId);
			if (status == null)
				return NotFound("Event not found.");

			return Ok(status);
		}

		/// <summary>
		/// Rebuild runtime state (Admin only).
		/// </summary>
		[HttpPost("rebuild-runtime")]
		
		public async Task<IActionResult> RebuildRuntimeState()
		{
			await _eventService.RebuildRuntimeStateAsync();
			_logger.LogInformation("Runtime state rebuilt successfully.");
			return Ok("Runtime state rebuilt successfully.");
		}

		/// <summary>
		/// Get available tickets for an event.
		/// </summary>
		[HttpGet("{eventId:guid}/available")]
		[AllowAnonymous]
		public async Task<IActionResult> GetAvailableTickets(Guid eventId)
		{
			try
			{
				var count = await _eventService.GetAvailableTicketsAsync(eventId);
				return Ok(new { EventId = eventId, AvailableTickets = count });
			}
			catch (KeyNotFoundException ex)
			{
				_logger.LogWarning(ex, "Event not found.");
				return NotFound(ex.Message);
			}
		}

		/// <summary>
		/// Get waiting list for an event (Admin only).
		/// </summary>
		[HttpGet("{eventId:guid}/waiting-list")]
		//[Authorize(Roles = "Admin")]
		public async Task<IActionResult> GetWaitingList(Guid eventId)
		{
			var list = await _eventService.GetWaitingListAsync(eventId);
			return Ok(list);
		}
		

	}
}
