namespace ZodiacQuiz.Core;

public sealed class QuizQuestion
{
    public string Prompt { get; init; } = string.Empty;

    public ZodiacSign CorrectSign { get; init; } = new();

    public IReadOnlyList<AnswerOption> Options { get; init; } = Array.Empty<AnswerOption>();
}

public sealed class AnswerOption
{
    public string SignId { get; init; } = string.Empty;

    public string Text { get; init; } = string.Empty;

    public bool IsCorrect { get; init; }
}
