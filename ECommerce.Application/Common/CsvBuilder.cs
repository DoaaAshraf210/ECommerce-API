namespace ECommerce.Application.Common;

public static class CsvBuilder
{
    private static readonly char[] SpecialChars = { ',', '"', '\r', '\n' };

    public static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "";

        // // CSV/Formula Injection: Excel executes anything that begins with =, +, -, or @
        if (value[0] is '=' or '+' or '-' or '@' or '\t' or '\r' && !IsPhoneLike(value))
            value = "'" + value;

        return value.IndexOfAny(SpecialChars) >= 0
            ? "\"" + value.Replace("\"", "\"\"") + "\""
            : value;
    }

    // "+201012345678" is not dangerous, whereas "+1+1" or "+cmd" are dangerous.
    private static bool IsPhoneLike(string value)
        => value.Length > 1 && value[0] == '+' && value.Skip(1).All(char.IsDigit);
}