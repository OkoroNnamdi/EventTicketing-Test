using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EventTicketing.Core.Models
{
	public class Order
	{
		public Guid Id { get; set; }
		public Guid EventId { get; set; }
		public string UserId { get; set; } = null!;
		public DateTime CreatedAt { get; set; }
		public bool Cancelled { get; set; }
		public string Status {  get; set; }
	}
}

