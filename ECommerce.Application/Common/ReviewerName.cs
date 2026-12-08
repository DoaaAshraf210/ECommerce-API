namespace ECommerce.Application.Common;

public static class ReviewerName
{
    /// "Doaa Ashraf Hassan" <- "Doaa H."
    public static string Mask(string? fullName)
    {
        var parts = (fullName ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length == 0) return "Customer";
        if (parts.Length == 1) return parts[0];

        return $"{parts[0]} {char.ToUpperInvariant(parts[^1][0])}.";
    }
}