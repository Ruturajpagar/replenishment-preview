namespace Replenishment.Application.Common;

/// <summary>Bounds for paged requests. A page size above the maximum is rejected (400), not silently reduced.</summary>
public static class PagingRules
{
    public const int DefaultPageSize = 10;

    public const int MaxPageSize = 50;
}
