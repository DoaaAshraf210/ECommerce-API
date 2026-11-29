using ECommerce.API.Models;

namespace ECommerce.API.Extensions;

public static class ApiResponseWriter
{
    public static Task WriteAsync(
        HttpContext http, int status, string message,
        Dictionary<string, string[]>? errors = null, CancellationToken ct = default)
    {
        http.Response.StatusCode = status;
        return http.Response.WriteAsJsonAsync(
            ApiResponse<object>.Fail(message, errors, http.TraceIdentifier), ct);
    }

    /// "Price" ← "price" ، "ShippingAddress.City" ← "shippingAddress.city" ، "$.price" ← "price"
    public static string NormalizeKey(string? key)
    {
        if (string.IsNullOrWhiteSpace(key) || key == "$") return "general";
        if (key.StartsWith("$.", StringComparison.Ordinal)) key = key[2..];

        return string.Join('.', key.Split('.').Select(segment =>
            segment.Length == 0 ? segment : char.ToLowerInvariant(segment[0]) + segment[1..]));
    }

    public static Dictionary<string, string[]> BuildErrors(IEnumerable<(string Key, string Message)> items)
        => items
            .GroupBy(i => NormalizeKey(i.Key))
            .ToDictionary(g => g.Key, g => g.Select(i => i.Message).Distinct().ToArray());
}