namespace ZodiacQuiz.Core;

public static class ZodiacCalculator
{
    /// <summary>
    /// Calculates full years for the entered birth date.
    /// </summary>
    public static int CalculateAge(DateTime birthDate, DateTime? today = null)
    {
        DateTime currentDate = (today ?? DateTime.Today).Date;
        if (birthDate.Date > currentDate)
        {
            throw new ArgumentOutOfRangeException(nameof(birthDate), "Birth date cannot be in the future.");
        }

        int age = currentDate.Year - birthDate.Year;
        if (birthDate.Date > currentDate.AddYears(-age))
        {
            age--;
        }

        return age;
    }

    /// <summary>
    /// Finds the zodiac sign whose XML-defined date interval contains the date.
    /// </summary>
    public static ZodiacSign DetermineSign(DateTime birthDate, IEnumerable<ZodiacSign> signs)
    {
        MonthDay day = new(birthDate.Month, birthDate.Day);
        ZodiacSign? sign = signs.FirstOrDefault(candidate => day.IsBetween(candidate.StartDate, candidate.EndDate));

        return sign ?? throw new InvalidOperationException("No zodiac sign matches the entered date.");
    }
}
