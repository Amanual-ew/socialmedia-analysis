using System.Globalization;

namespace SocialAnalytics.Api.Services.Importing;

/// <summary>
/// Reads the date formats found in social media exports.
/// Dates without a year, such as TikTok's "November 13", get the most recent matching year that is not in the future.
/// Slash dates are read month first ("11/13/2026"). A date like "13/11/2026" is read day first because 13 cannot be a month.
/// A date such as "03/04/2026" is ambiguous and is read as March 4.
/// </summary>
public static class DateParsing
{
    private const DateTimeStyles Styles = DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal;

    private static readonly string[] FullFormats =
    {
        "yyyy-MM-dd",
        "yyyy-MM-dd HH:mm",
        "yyyy-MM-dd HH:mm:ss",
        "yyyy-MM-ddTHH:mm:ss",
        "yyyy-MM-ddTHH:mm:ssZ",
        "yyyy-MM-ddTHH:mm:ss.fffZ",
        "yyyy-MM-ddTHH:mm:sszzz",
        "MM/dd/yyyy",
        "M/d/yyyy",
        "MM/dd/yyyy HH:mm",
        "M/d/yyyy H:mm",
        "MM/dd/yyyy HH:mm:ss",
        "M/d/yyyy H:mm:ss",
        "M/d/yyyy h:mm tt",
        "M/d/yyyy h:mm:ss tt",
        "dd/MM/yyyy",
        "d/M/yyyy",
        "dd/MM/yyyy HH:mm",
        "d/M/yyyy H:mm",
        "dd/MM/yyyy HH:mm:ss",
        "d/M/yyyy H:mm:ss",
        "MMMM d, yyyy",
        "MMM d, yyyy",
        "MMMM d, yyyy h:mm tt",
        "MMM d, yyyy h:mm tt",
        "MMMM d, yyyy HH:mm",
        "MMM d, yyyy HH:mm",
        "d MMMM yyyy",
        "d MMM yyyy",
        "d MMMM yyyy HH:mm",
        "d MMM yyyy HH:mm"
    };

    private static readonly string[] YearlessFormats =
    {
        "MMMM d",
        "MMM d",
        "MMMM dd",
        "MMM dd",
        "d MMMM",
        "d MMM"
    };

    public static bool TryParse(string? text, DateOnly today, out DateOnly date, out TimeOnly time)
    {
        date = default;
        time = TimeOnly.MinValue;

        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var s = text.Trim();

        if (DateTime.TryParseExact(s, FullFormats, CultureInfo.InvariantCulture, Styles, out var exact))
        {
            return Accept(exact, out date, out time);
        }

        if (TryParseYearless(s, today, out date))
        {
            return true;
        }

        if (DateTime.TryParse(s, CultureInfo.InvariantCulture, Styles, out var loose))
        {
            return Accept(loose, out date, out time);
        }

        return false;
    }

    private static bool Accept(DateTime value, out DateOnly date, out TimeOnly time)
    {
        date = DateOnly.FromDateTime(value);
        time = TimeOnly.FromDateTime(value);

        // Reject nonsense such as year 0001 or 1900.
        return date.Year >= 2000;
    }

    private static bool TryParseYearless(string s, DateOnly today, out DateOnly date)
    {
        date = default;

        if (!DateTime.TryParseExact(s, YearlessFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var md))
        {
            return false;
        }

        var year = today.Year;

        // One day of slack, because the admin's clock can be ahead of UTC.
        if (TryBuild(year, md.Month, md.Day, out var candidate) && candidate > today.AddDays(1))
        {
            year--;
        }

        return TryBuild(year, md.Month, md.Day, out date);
    }

    private static bool TryBuild(int year, int month, int day, out DateOnly date)
    {
        date = default;

        if (year < 1 || month < 1 || month > 12 || day < 1 || day > DateTime.DaysInMonth(year, month))
        {
            return false;
        }

        date = new DateOnly(year, month, day);
        return true;
    }
}
