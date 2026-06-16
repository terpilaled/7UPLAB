using Xunit;
using ZodiacQuiz.Core;

namespace ZodiacQuiz.Tests;

public sealed class ZodiacXmlRepositoryTests
{
    [Fact]
    public void SaveThenLoad_PreservesZodiacSigns()
    {
        string xmlPath = CreateTempXmlPath();
        ZodiacXmlRepository repository = new(xmlPath);

        repository.Save(CreateCatalog());
        ZodiacCatalog loaded = repository.Load();

        Assert.Equal(4, loaded.Signs.Count);
        ZodiacSign aries = Assert.Single(loaded.Signs, sign => sign.Id == "aries");
        Assert.Equal("Овен", aries.Name);
        Assert.Equal("03-21", aries.Start);
        Assert.Equal("aries.png", aries.ImageFile);
        Assert.Contains("действует", aries.QuizHint);
    }

    [Fact]
    public void AddOrUpdateAndDelete_RewritesXmlFile()
    {
        string xmlPath = CreateTempXmlPath();
        ZodiacXmlRepository repository = new(xmlPath);
        repository.Save(CreateCatalog());

        repository.AddOrUpdate(new ZodiacSign
        {
            Id = "aries",
            Name = "Овен обновленный",
            Start = "03-21",
            End = "04-20",
            ImageFile = "new-aries.png",
            Description = "Новое описание",
            QuizHint = "Новая подсказка"
        });
        repository.Delete("taurus");

        ZodiacCatalog loaded = repository.Load();
        Assert.Equal(3, loaded.Signs.Count);
        Assert.DoesNotContain(loaded.Signs, sign => sign.Id == "taurus");
        Assert.Equal("Овен обновленный", loaded.Signs.Single(sign => sign.Id == "aries").Name);
    }

    [Fact]
    public void DetermineSign_SupportsCrossYearDateRange()
    {
        ZodiacCatalog catalog = CreateCatalog();

        ZodiacSign capricornInDecember = ZodiacCalculator.DetermineSign(new DateTime(2000, 12, 28), catalog.Signs);
        ZodiacSign capricornInJanuary = ZodiacCalculator.DetermineSign(new DateTime(2000, 1, 10), catalog.Signs);
        int age = ZodiacCalculator.CalculateAge(new DateTime(2000, 6, 1), new DateTime(2026, 5, 31));

        Assert.Equal("capricorn", capricornInDecember.Id);
        Assert.Equal("capricorn", capricornInJanuary.Id);
        Assert.Equal(25, age);
    }

    [Fact]
    public void NextQuestion_ContainsFourOptionsAndSingleCorrectAnswer()
    {
        QuizSession session = new(CreateCatalog().Signs, new Random(7));

        QuizQuestion question = session.NextQuestion();

        Assert.False(string.IsNullOrWhiteSpace(question.Prompt));
        Assert.Equal(4, question.Options.Count);
        AnswerOption answer = Assert.Single(question.Options, option => option.IsCorrect);
        Assert.Equal(question.CorrectSign.Id, answer.SignId);

        bool accepted = session.SubmitAnswer(question, answer.SignId);
        Assert.True(accepted);
        Assert.Equal(1, session.Score);
    }

    private static string CreateTempXmlPath()
    {
        string directory = Path.Combine(Path.GetTempPath(), "zodiac-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        return Path.Combine(directory, "zodiac.xml");
    }

    private static ZodiacCatalog CreateCatalog() => new()
    {
        Signs =
        [
            new ZodiacSign
            {
                Id = "aries",
                Name = "Овен",
                Start = "03-21",
                End = "04-20",
                ImageFile = "aries.png",
                Description = "Овен энергичен.",
                QuizHint = "Этот знак действует быстро."
            },
            new ZodiacSign
            {
                Id = "taurus",
                Name = "Телец",
                Start = "04-21",
                End = "05-20",
                ImageFile = "taurus.png",
                Description = "Телец практичен.",
                QuizHint = "Этот знак ценит стабильность."
            },
            new ZodiacSign
            {
                Id = "gemini",
                Name = "Близнецы",
                Start = "05-21",
                End = "06-21",
                ImageFile = "gemini.png",
                Description = "Близнецы общительны.",
                QuizHint = "Этот знак легко знакомится."
            },
            new ZodiacSign
            {
                Id = "capricorn",
                Name = "Козерог",
                Start = "12-22",
                End = "01-20",
                ImageFile = "capricorn.png",
                Description = "Козерог целеустремлен.",
                QuizHint = "Этот знак идет к цели."
            }
        ]
    };
}
