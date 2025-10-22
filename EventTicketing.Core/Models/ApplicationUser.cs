using Microsoft.AspNetCore.Identity;

namespace EventBooking.API.Models
{
	public class ApplicationUser : IdentityUser
	{
		// You can add extra fields like:
		public string FullName { get; set; }
	}
}
