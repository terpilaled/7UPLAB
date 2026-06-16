using System.Xml.Serialization;

namespace ZodiacQuiz.Core;

/// <summary>
/// Describes one zodiac sign loaded from or saved to the XML catalog.
/// </summary>
[Serializable]
public sealed class ZodiacSign
{
    [XmlAttribute("id")]
    public string Id { get; set; } = string.Empty;

    [XmlAttribute("name")]
    public string Name { get; set; } = string.Empty;

    [XmlAttribute("start")]
    public string Start { get; set; } = "01-01";

    [XmlAttribute("end")]
    public string End { get; set; } = "01-01";

    [XmlAttribute("image")]
    public string ImageFile { get; set; } = string.Empty;

    [XmlElement("description")]
    public string Description { get; set; } = string.Empty;

    [XmlElement("quizHint")]
    public string QuizHint { get; set; } = string.Empty;

    [XmlIgnore]
    public MonthDay StartDate => MonthDay.Parse(Start);

    [XmlIgnore]
    public MonthDay EndDate => MonthDay.Parse(End);
}

/// <summary>
/// Serializable root object for the zodiac XML file.
/// </summary>
[Serializable]
[XmlRoot("zodiacCatalog")]
public sealed class ZodiacCatalog
{
    [XmlElement("sign")]
    public List<ZodiacSign> Signs { get; set; } = new();
}

/// <summary>
/// Month-day pair used for zodiac ranges without binding them to a specific year.
/// </summary>
public readonly record struct MonthDay(int Month, int Day)
{
    public static MonthDay Parse(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new FormatException("Date fragment is empty.");
        }

        string[] parts = value.Split('-', StringSplitOptions.TrimEntries);
        if (parts.Length != 2 ||
            !int.TryParse(parts[0], out int month) ||
            !int.TryParse(parts[1], out int day))
        {
            throw new FormatException($"'{value}' must have MM-DD format.");
        }

        _ = new DateTime(2000, month, day);
        return new MonthDay(month, day);
    }

    public bool IsBetween(MonthDay start, MonthDay end)
    {
        int current = Month * 100 + Day;
        int from = start.Month * 100 + start.Day;
        int to = end.Month * 100 + end.Day;

        return from <= to
            ? current >= from && current <= to
            : current >= from || current <= to;
    }

    public override string ToString() => $"{Month:00}-{Day:00}";
}
