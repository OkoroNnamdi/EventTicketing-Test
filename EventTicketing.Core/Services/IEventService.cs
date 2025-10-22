using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using EventTicketing.Core.Models;
using System;
using System.Threading.Tasks;
using EventTicketing.Core.Models.DTOs;

namespace EventTicketing.Core.Services
{
	public interface IEventService
	{
		Task<InitializeEventResponse> InitializeAsync(InitializeEventRequest req);
		Task<BookResponse> BookAsync(BookRequest req);
		Task<BookResponse> CancelAsync(CancelRequest req);
		Task<StatusResponse?> GetStatusAsync(Guid eventId);
		Task RebuildRuntimeStateAsync();
		// ✅ New methods:
		Task<int> GetAvailableTicketsAsync(Guid eventId);
		Task<IEnumerable<WaitingUserDto>> GetWaitingListAsync(Guid eventId);
	}
}
