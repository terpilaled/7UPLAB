namespace ZodiacQuiz.Core;

public sealed class AppSettings
{
    public ThemeKind Theme { get; set; } = ThemeKind.Light;

    public string FontFamily { get; set; } = "Segoe UI";

    public UiFontSize FontSize { get; set; } = UiFontSize.Medium;

    public float FontSizeInPoints => FontSize switch
    {
        UiFontSize.Small => 9f,
        UiFontSize.Large => 14f,
        _ => 11f
    };
}

public enum ThemeKind
{
    Light,
    Night,
    Violet
}

public enum UiFontSize
{
    Small,
    Medium,
    Large
}
