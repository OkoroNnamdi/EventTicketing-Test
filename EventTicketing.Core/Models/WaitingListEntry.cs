using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System;

namespace EventTicketing.Core.Models
{
	public class WaitingListEntry
	{
		public Guid Id { get; set; } = Guid.NewGuid();
		public Guid EventId { get; set; }
		public string UserId { get; set; } = null!;
		public DateTime EnqueuedAt { get; set; } = DateTime.UtcNow;
	}
}
