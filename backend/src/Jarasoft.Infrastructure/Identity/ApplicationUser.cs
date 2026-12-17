using Microsoft.AspNetCore.Identity;

namespace Jarasoft.Infrastructure.Identity;

public class ApplicationUser : IdentityUser
{
    public const int FullNameMaxLength = 100;

    public string FullName { get; set; } = string.Empty;
}
