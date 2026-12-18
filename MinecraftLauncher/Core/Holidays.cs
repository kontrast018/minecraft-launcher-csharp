namespace MinecraftLauncher.Core;

public enum HolidayTheme
{
    None,
    NewYear,
    Valentine,
    Easter,
    Halloween,
}

/// <summary>Праздничное оформление по дате компьютера.</summary>
public static class HolidayCalendar
{
    public const int DaysBefore = 10;
    public const int DaysAfter = 5;

    /// <summary>
    /// Новый год — с 15 декабря по 15 января включительно.
    /// Остальные праздники — за 10 дней до даты и 5 дней после неё.
    /// </summary>
    public static HolidayTheme ForDate(DateTime date)
    {
        date = date.Date;

        if ((date.Month == 12 && date.Day >= 15) || (date.Month == 1 && date.Day <= 15))
            return HolidayTheme.NewYear;

        int year = date.Year;

        if (InWindow(date, new DateTime(year, 2, 14)))
            return HolidayTheme.Valentine;

        if (InWindow(date, OrthodoxEaster(year)))
            return HolidayTheme.Easter;

        if (InWindow(date, new DateTime(year, 10, 31)))
            return HolidayTheme.Halloween;

        return HolidayTheme.None;
    }

    public static bool InWindow(DateTime date, DateTime holiday) =>
        date.Date >= holiday.Date.AddDays(-DaysBefore) &&
        date.Date <= holiday.Date.AddDays(DaysAfter);

    /// <summary>Православная Пасха (юлианская Пасхалия в григорианском календаре).</summary>
    public static DateTime OrthodoxEaster(int year)
    {
        int a = year % 4;
        int b = year % 7;
        int c = year % 19;
        int d = (19 * c + 15) % 30;
        int e = (2 * a + 4 * b - d + 34) % 7;
        int month = (d + e + 114) / 31;
        int day = ((d + e + 114) % 31) + 1;

        var julian = new DateTime(year, month, day);
        int offset = year >= 2100 ? 14 : year >= 1900 ? 13 : 12;
        return julian.AddDays(offset);
    }

    public static string Key(HolidayTheme holiday) => holiday switch
    {
        HolidayTheme.NewYear => "newyear",
        HolidayTheme.Valentine => "valentine",
        HolidayTheme.Easter => "easter",
        HolidayTheme.Halloween => "halloween",
        _ => "",
    };
}
