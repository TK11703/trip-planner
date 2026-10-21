using TripPlanner.Contracts.TripUpdates;
using TripPlanner.Contracts.Validation;

namespace TripPlanner.Api.Features.TripUpdates;

public sealed class TripUpdateNoteValidator
{
    public ValidationResult Validate(CreateTripNoteRequest? request)
    {
        if (request is null)
        {
            return ValidationResult.Fail("A note request is required.");
        }
        if (request.ClientRequestId == Guid.Empty)
        {
            return ValidationResult.Fail("A request id is required.", nameof(request.ClientRequestId));
        }

        var normalized = TripUpdateText.NormalizePlainText(request.Message);
        if (string.IsNullOrEmpty(normalized))
        {
            return ValidationResult.Fail("Enter a note before saving.", nameof(request.Message));
        }
        if (normalized.Length > TripUpdateLimits.MaximumMessageLength)
        {
            return ValidationResult.Fail(
                $"A note must be {TripUpdateLimits.MaximumMessageLength} characters or fewer.",
                nameof(request.Message));
        }

        return new ValidationResult(true, null);
    }
}
