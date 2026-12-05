using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Identity
{
    public sealed class ApplicationUser : IdentityUser
    {
        public Guid DomainUserId { get; set; }

        // SHA-256 digest of the refresh token, never the raw value.
        public string? RefreshToken { get; set; }
        public DateTime ?RefreshTokenExpiryTime { get; set; }
    }
}
