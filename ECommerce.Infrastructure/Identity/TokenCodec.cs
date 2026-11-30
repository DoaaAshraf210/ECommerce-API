using System.Buffers.Text;
using System.Runtime.CompilerServices;
using System.Text;

[assembly: InternalsVisibleTo("ECommerce.Tests")]

namespace ECommerce.Infrastructure.Identity;

internal static class TokenCodec
{
    public static string Encode(string token)
        => Base64Url.EncodeToString(Encoding.UTF8.GetBytes(token));

    public static bool TryDecode(string encoded, out string token)
    {
        try
        {
            token = Encoding.UTF8.GetString(Base64Url.DecodeFromChars(encoded));
            return true;
        }
        catch (FormatException)
        {
            token = "";
            return false;
        }
    }
}