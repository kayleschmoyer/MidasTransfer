using System.Security.Cryptography;
using System.Text;

namespace MidasTransfer.Services;

public static class PasswordProtector
{
    public static string Protect(string plainText)
    {
        if (string.IsNullOrEmpty(plainText)) return string.Empty;
        var bytes = Encoding.UTF8.GetBytes(plainText);
        return Convert.ToBase64String(ProtectedData.Protect(bytes, null, DataProtectionScope.CurrentUser));
    }

    public static string Unprotect(string protectedText)
    {
        if (string.IsNullOrWhiteSpace(protectedText)) return string.Empty;
        try
        {
            var bytes = Convert.FromBase64String(protectedText);
            return Encoding.UTF8.GetString(ProtectedData.Unprotect(bytes, null, DataProtectionScope.CurrentUser));
        }
        catch
        {
            return string.Empty;
        }
    }
}
