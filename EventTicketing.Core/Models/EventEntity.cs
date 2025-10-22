using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EventTicketing.Core.Models
{
	public class EventEntity
	{
		public Guid Id { get; set; }
		public string Name { get; set; } = null!;
		public int TotalTickets { get; set; }
		public int TicketsSold { get; set; }
		// For EF: navigate orders
		public ICollection<Order> Orders { get; set; } = new List<Order>();
	}
}

