using System.Globalization;
using System.Text.RegularExpressions;

namespace GiveAid.Web.Services;

/// <summary>Validation helpers for the dummy card payment (Luhn, brand, expiry, CVV).</summary>
public static class CardValidator
{
    /// <summary>Removes spaces and dashes from a card number.</summary>
    public static string Normalize(string? number) =>
        new string((number ?? "").Where(char.IsDigit).ToArray());

    /// <summary>Luhn checksum validation.</summary>
    public static bool IsValidLuhn(string digits)
    {
        if (digits.Length < 13 || digits.Length > 19 || !digits.All(char.IsDigit)) return false;
        int sum = 0; bool alt = false;
        for (int i = digits.Length - 1; i >= 0; i--)
        {
            int n = digits[i] - '0';
            if (alt) { n *= 2; if (n > 9) n -= 9; }
            sum += n; alt = !alt;
        }
        return sum % 10 == 0;
    }

    /// <summary>Detects the card network from the leading digits.</summary>
    public static string DetectBrand(string digits)
    {
        if (Regex.IsMatch(digits, @"^4")) return "Visa";
        if (Regex.IsMatch(digits, @"^(5[1-5]|2[2-7])")) return "MasterCard";
        if (Regex.IsMatch(digits, @"^3[47]")) return "American Express";
        if (Regex.IsMatch(digits, @"^(6011|65|64[4-9])")) return "Discover";
        return "Card";
    }

    /// <summary>Parses MM/YY and checks that the card has not expired.</summary>
    public static bool IsValidExpiry(string? expiry)
    {
        if (string.IsNullOrWhiteSpace(expiry)) return false;
        var m = Regex.Match(expiry.Trim(), @"^(0[1-9]|1[0-2])\s*/\s*(\d{2})$");
        if (!m.Success) return false;
        int month = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
        int year = 2000 + int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
        var lastDay = new DateTime(year, month, DateTime.DaysInMonth(year, month), 23, 59, 59);
        return lastDay >= DateTime.Now && year <= DateTime.Now.Year + 20;
    }

    /// <summary>CVV is 4 digits for American Express and 3 digits for everything else.</summary>
    public static bool IsValidCvv(string? cvv, string brand)
    {
        if (string.IsNullOrEmpty(cvv) || !cvv.All(char.IsDigit)) return false;
        return brand == "American Express" ? cvv.Length == 4 : cvv.Length == 3;
    }
}
