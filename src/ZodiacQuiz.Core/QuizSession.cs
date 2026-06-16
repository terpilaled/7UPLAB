namespace ZodiacQuiz.Core;

public sealed class QuizSession
{
    private readonly IReadOnlyList<ZodiacSign> signs;
    private readonly Random random;

    public QuizSession(IEnumerable<ZodiacSign> signs, Random? random = null)
    {
        this.signs = signs.ToList();
        if (this.signs.Count < 4)
        {
            throw new ArgumentException("At least four zodiac signs are required to build quiz options.", nameof(signs));
        }

        this.random = random ?? new Random();
    }

    public int Score { get; private set; }

    public int QuestionNumber { get; private set; }

    /// <summary>
    /// Forms a question where the player guesses a zodiac sign by character description.
    /// </summary>
    public QuizQuestion NextQuestion()
    {
        ZodiacSign correct = signs[random.Next(signs.Count)];
        List<AnswerOption> options = signs
            .Where(sign => !sign.Id.Equals(correct.Id, StringComparison.OrdinalIgnoreCase))
            .OrderBy(_ => random.Next())
            .Take(3)
            .Select(sign => new AnswerOption
            {
                SignId = sign.Id,
                Text = sign.Name,
                IsCorrect = false
            })
            .ToList();

        options.Add(new AnswerOption
        {
            SignId = correct.Id,
            Text = correct.Name,
            IsCorrect = true
        });

        QuestionNumber++;
        return new QuizQuestion
        {
            Prompt = string.IsNullOrWhiteSpace(correct.QuizHint) ? correct.Description : correct.QuizHint,
            CorrectSign = correct,
            Options = options.OrderBy(_ => random.Next()).ToList()
        };
    }

    public bool SubmitAnswer(QuizQuestion question, string selectedSignId)
    {
        bool isCorrect = question.CorrectSign.Id.Equals(selectedSignId, StringComparison.OrdinalIgnoreCase);
        if (isCorrect)
        {
            Score++;
        }

        return isCorrect;
    }
}
