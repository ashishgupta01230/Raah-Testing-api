using System.Text.Json;
using Binsera.Core.Members.Models.Raah;

namespace Binsera.MemberProfileApi.Tests;

/// <summary>
/// AC-10.1 / BR-10.6 / plan section 14: the public projection is a hard allow-list and must
/// never carry private member data. This guards against someone adding a field to the DTO later.
/// </summary>
public class PublicMemberProfilePrivacyTests
{
    private static readonly string[] ForbiddenPropertyNames =
    {
        "email", "mobile", "phone", "ip", "device",
        "loginHistory", "reports", "adminNotes", "blocked"
    };

    [Fact]
    public void Public_profile_dto_has_no_private_property_names()
    {
        var propertyNames = typeof(PublicMemberProfileDto)
            .GetProperties()
            .Select(x => x.Name)
            .ToList();

        foreach (var forbidden in ForbiddenPropertyNames)
        {
            Assert.DoesNotContain(propertyNames,
                name => string.Equals(name, forbidden, StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public void Public_profile_serialization_contains_no_private_keys()
    {
        var dto = new PublicMemberProfileDto
        {
            MemberId = 42,
            FullName = "Ashish Kumar",
            Gender = "Male",
            JourneyRole = "Saathi",
            EmailVerifiedBadge = true,
            MemberSince = new DateTime(2026, 10, 1)
        };

        var json = JsonSerializer.Serialize(dto);

        using var document = JsonDocument.Parse(json);
        var keys = document.RootElement.EnumerateObject().Select(x => x.Name).ToList();

        foreach (var forbidden in ForbiddenPropertyNames)
        {
            Assert.DoesNotContain(keys,
                key => string.Equals(key, forbidden, StringComparison.OrdinalIgnoreCase));
        }
    }
}
