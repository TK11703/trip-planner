using System.Net.Mail;
using TripPlanner.Api.Features.Timezones;
using TripPlanner.Contracts.Currencies;
using TripPlanner.Contracts.Errors;
using TripPlanner.Contracts.Notifications;
using TripPlanner.Contracts.Profile;
using TripPlanner.Contracts.TripItems;

namespace TripPlanner.Api.Features.UserProfiles;

public sealed class UserProfileValidator
{
    private readonly ITimezoneIdValidator _timezones;

    public UserProfileValidator(ITimezoneIdValidator timezones)
    {
        _timezones = timezones;
    }

    public (bool IsValid, ApiError? Error) Validate(UpdateUserProfileRequest? request)
    {
        if (request is null)
        {
            return (false, ApiError.ValidationFailed("Profile update details are required."));
        }

        var displayName = Normalize(request.DisplayName) ?? BuildDisplayName(request.FirstName, request.LastName);
        if (string.IsNullOrWhiteSpace(displayName))
        {
            return (false, ApiError.ValidationFailed("Enter a display name or first and last name.", nameof(request.DisplayName)));
        }

        var email = Normalize(request.Email);
        if (email is not null && !IsValidEmail(email))
        {
            return (false, ApiError.ValidationFailed("Enter a valid email address.", nameof(request.Email)));
        }

        foreach (var category in request.NotificationPreferences.Categories)
        {
            if (!NotificationCategories.IsKnown(category.Category))
            {
                return (false, ApiError.ValidationFailed($"Unknown notification category '{category.Category}'.", nameof(request.NotificationPreferences)));
            }
        }

        var emailPreferenceEnabled = request.NotificationPreferences.Categories.Any(category => category.EmailEnabled);
        if (emailPreferenceEnabled && email is null)
        {
            return (false, ApiError.ValidationFailed("Email notifications require a valid email address.", nameof(request.NotificationPreferences)));
        }

        if (!_timezones.IsValid(request.TimeZoneId))
        {
            return (false, ApiError.ValidationFailed("Select a valid timezone.", nameof(request.TimeZoneId)));
        }

        if (!CurrencyCatalog.TryGet(request.DefaultCurrencyCode, out _))
        {
            return (false, ApiError.ValidationFailed("Select a supported default currency.", nameof(request.DefaultCurrencyCode)));
        }

        if (request.PersonalizationPreferences?.ItemTypeColors is { } colors)
        {
            var types = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var (type, color) in colors)
            {
                if (!TrackedItemTypes.All.Contains(type) || !TrackedItemColors.IsValid(color) || !types.Add(type))
                {
                    return (false, ApiError.ValidationFailed(
                        "Choose one supported color per known item type.", nameof(PersonalizationPreferences.ItemTypeColors)));
                }
            }
        }

        return (true, null);
    }

    private static string? Normalize(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? BuildDisplayName(string? firstName, string? lastName)
    {
        var parts = new[] { Normalize(firstName), Normalize(lastName) }.Where(part => part is not null);
        var displayName = string.Join(' ', parts);
        return string.IsNullOrWhiteSpace(displayName) ? null : displayName;
    }

    private static bool IsValidEmail(string email)
    {
        try
        {
            _ = new MailAddress(email);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
