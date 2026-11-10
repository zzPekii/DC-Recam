using Microsoft.AspNetCore.Identity;

namespace CampSingle.Models.Entities;

public class ApplicationUser : IdentityUser
{
    public bool IsDeleted { get; set; } = false;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public Agent? Agent { get; set; }

    public PhotographyCompany? PhotographyCompany { get; set; }

    public ICollection<ListingCase> ListingCases { get; set; } = new List<ListingCase>();

    public ICollection<MediaAsset> MediaAssets { get; set; } = new List<MediaAsset>();
}
