using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EventTicketing.Core.Models.DTOs
{
	public class AuthResponse
	{
		public string Token { get; set; } = string.Empty;
		public DateTime Expiration { get; set; }
		public string? Email { get; set; }
		public List<string>? Roles { get; set; }
	}
}

