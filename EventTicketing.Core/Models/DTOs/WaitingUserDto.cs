using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EventTicketing.Core.Models.DTOs
{
	public class WaitingUserDto
	{
		public string UserId { get; set; } = string.Empty;
		public DateTime JoinedAt { get; set; }
	}
}
