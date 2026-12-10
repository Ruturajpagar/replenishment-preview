using Replenishment.Domain.Preview;

namespace Replenishment.Application.Preview;

/// <summary>Either the validation errors (the API answers 400) or the calculated preview (200).</summary>
public class PreviewOutcome
{
    public List<PreviewValidationError> Errors { get; init; } = [];

    public PreviewResult? Result { get; init; }

    public bool IsValid => Errors.Count == 0;
}
