using System.Drawing.Drawing2D;
using System.Globalization;
using ZodiacQuiz.Core;

namespace ZodiacQuiz.WinForms;

public sealed class MainForm : Form
{
    private readonly string dataPath;
    private readonly string imageDirectory;
    private readonly AppSettings settings = new();

    private ZodiacXmlRepository repository;
    private ZodiacCatalog catalog = new();
    private QuizSession? quizSession;
    private QuizQuestion? currentQuestion;
    private int slideIndex;

    public MainForm()
    {
        dataPath = ResolveDataPath();
        imageDirectory = Path.Combine(Path.GetDirectoryName(dataPath) ?? AppContext.BaseDirectory, "images");
        Directory.CreateDirectory(imageDirectory);
        repository = new ZodiacXmlRepository(dataPath);

        Text = "Знаки Зодиака";
        MinimumSize = new Size(920, 640);
        StartPosition = FormStartPosition.CenterScreen;

        LoadCatalog();
        ShowMainMenu();
    }

    private static string ResolveDataPath()
    {
        string outputPath = Path.Combine(AppContext.BaseDirectory, "resources", "zodiac.xml");
        if (File.Exists(outputPath))
        {
            return outputPath;
        }

        string sourcePath = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..",
            "resources",
            "zodiac.xml"));

        return File.Exists(sourcePath) ? sourcePath : outputPath;
    }

    private void LoadCatalog()
    {
        try
        {
            catalog = repository.Load();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не удалось прочитать XML-файл: {ex.Message}",
                "Ошибка XML",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            catalog = new ZodiacCatalog();
        }
    }

    private void ShowMainMenu()
    {
        Controls.Clear();
        Panel content = CreatePage("Главное меню игры");

        AddMenuButton(content, "Определить знак по дате рождения", ShowBirthDateMode);
        AddMenuButton(content, "Режим викторины", ShowQuizMode);
        AddMenuButton(content, "Слайд-шоу знаков Зодиака", ShowSlideshowMode);
        AddMenuButton(content, "Настройки", ShowSettingsMode);
        AddMenuButton(content, "Панель администратора", ShowAdminMode);
        AddMenuButton(content, "Выход", Close);

        ApplyTheme();
    }

    private void ShowBirthDateMode()
    {
        Controls.Clear();
        Panel content = CreatePage("Определение знака Зодиака");

        Label instruction = CreateLabel("Введите дату рождения в формате ДД.ММ.ГГГГ:", 500, 34);
        MaskedTextBox dateBox = new()
        {
            Mask = @"00\.00\.0000",
            Width = 180,
            Font = BuildFont(FontStyle.Regular),
            PromptChar = '_',
            TextAlign = HorizontalAlignment.Center
        };

        Button calculateButton = CreateButton("Рассчитать", 180, 44);
        Label result = CreateLabel(string.Empty, 780, 110);
        PictureBox image = CreateImageBox();

        calculateButton.Click += (_, _) =>
        {
            string enteredDate = dateBox.Text.Replace(',', '.');
            if (!dateBox.MaskCompleted ||
                !DateTime.TryParseExact(
                    enteredDate,
                    "dd.MM.yyyy",
                    CultureInfo.GetCultureInfo("ru-RU"),
                    DateTimeStyles.None,
                    out DateTime birthDate))
            {
                MessageBox.Show("Введите корректную дату рождения.", "Проверка ввода");
                return;
            }

            try
            {
                ZodiacSign sign = ZodiacCalculator.DetermineSign(birthDate, catalog.Signs);
                int age = ZodiacCalculator.CalculateAge(birthDate);
                result.Text = $"Возраст: {age}\nЗнак: {sign.Name}\n\n{sign.Description}";
                RenderImage(image, sign);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка расчета");
            }
        };

        content.Controls.Add(CreateBackButton());
        content.Controls.Add(instruction);
        content.Controls.Add(dateBox);
        content.Controls.Add(calculateButton);
        content.Controls.Add(image);
        content.Controls.Add(result);

        ApplyTheme();
    }

    private void ShowSettingsMode()
    {
        Controls.Clear();
        Panel content = CreatePage("Настройки интерфейса");

        ComboBox themeBox = CreateComboBox(Enum.GetNames<ThemeKind>());
        themeBox.SelectedItem = settings.Theme.ToString();

        ComboBox fontBox = CreateComboBox(new[] { "Segoe UI", "Arial", "Tahoma", "Verdana" });
        fontBox.SelectedItem = settings.FontFamily;

        ComboBox sizeBox = CreateComboBox(Enum.GetNames<UiFontSize>());
        sizeBox.SelectedItem = settings.FontSize.ToString();

        Button applyButton = CreateButton("Применить настройки", 260, 44);
        applyButton.Click += (_, _) =>
        {
            settings.Theme = Enum.Parse<ThemeKind>(themeBox.SelectedItem?.ToString() ?? nameof(ThemeKind.Light));
            settings.FontFamily = fontBox.SelectedItem?.ToString() ?? "Segoe UI";
            settings.FontSize = Enum.Parse<UiFontSize>(sizeBox.SelectedItem?.ToString() ?? nameof(UiFontSize.Medium));
            ShowSettingsMode();
        };

        content.Controls.Add(CreateBackButton());
        content.Controls.Add(CreateLabel("Цветовая тема:", 300, 32));
        content.Controls.Add(themeBox);
        content.Controls.Add(CreateLabel("Гарнитура шрифта:", 300, 32));
        content.Controls.Add(fontBox);
        content.Controls.Add(CreateLabel("Размер шрифта:", 300, 32));
        content.Controls.Add(sizeBox);
        content.Controls.Add(applyButton);

        ApplyTheme();
    }

    private void ShowSlideshowMode()
    {
        if (catalog.Signs.Count == 0)
        {
            MessageBox.Show("В XML-файле нет данных для слайд-шоу.", "Нет данных");
            ShowMainMenu();
            return;
        }

        Controls.Clear();
        Panel content = CreatePage("Слайд-шоу");
        PictureBox image = CreateImageBox();
        Label title = CreateLabel(string.Empty, 780, 40);
        Label description = CreateLabel(string.Empty, 780, 170);

        Button previousButton = CreateButton("Назад", 140, 42);
        Button nextButton = CreateButton("Вперед", 140, 42);
        FlowLayoutPanel navigation = new()
        {
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight
        };
        navigation.Controls.Add(previousButton);
        navigation.Controls.Add(nextButton);
        navigation.Controls.Add(CreateBackButton());

        void RenderSlide()
        {
            ZodiacSign sign = catalog.Signs[slideIndex];
            title.Text = $"{sign.Name} ({sign.Start} - {sign.End})";
            description.Text = sign.Description;
            RenderImage(image, sign);
        }

        previousButton.Click += (_, _) =>
        {
            slideIndex = (slideIndex - 1 + catalog.Signs.Count) % catalog.Signs.Count;
            RenderSlide();
        };
        nextButton.Click += (_, _) =>
        {
            slideIndex = (slideIndex + 1) % catalog.Signs.Count;
            RenderSlide();
        };

        content.Controls.Add(navigation);
        content.Controls.Add(image);
        content.Controls.Add(title);
        content.Controls.Add(description);
        RenderSlide();
        ApplyTheme();
    }

    private void ShowQuizMode()
    {
        if (catalog.Signs.Count < 4)
        {
            MessageBox.Show("Для викторины нужно минимум четыре знака в XML-файле.", "Нет данных");
            ShowMainMenu();
            return;
        }

        Controls.Clear();
        Panel content = CreatePage("Викторина: угадай знак по описанию");
        quizSession = new QuizSession(catalog.Signs);

        Label score = CreateLabel("Счет: 0", 780, 32);
        Label prompt = CreateLabel(string.Empty, 780, 150);
        FlowLayoutPanel answers = new()
        {
            FlowDirection = FlowDirection.TopDown,
            AutoSize = true,
            WrapContents = false
        };
        Button answerButton = CreateButton("Ответить", 180, 44);
        Button nextButton = CreateButton("Следующий вопрос", 220, 44);
        nextButton.Enabled = false;

        void BuildQuestion()
        {
            answers.Controls.Clear();
            currentQuestion = quizSession.NextQuestion();
            prompt.Text = $"Вопрос {quizSession.QuestionNumber}: {currentQuestion.Prompt}";

            foreach (AnswerOption option in currentQuestion.Options)
            {
                RadioButton radioButton = new()
                {
                    Text = option.Text,
                    Tag = option.SignId,
                    AutoSize = true,
                    Font = BuildFont(FontStyle.Regular),
                    Margin = new Padding(0, 6, 0, 6)
                };
                answers.Controls.Add(radioButton);
            }

            answerButton.Enabled = true;
            nextButton.Enabled = false;
            ApplyTheme();
        }

        answerButton.Click += (_, _) =>
        {
            RadioButton? selected = answers.Controls.OfType<RadioButton>().FirstOrDefault(button => button.Checked);
            if (selected?.Tag is not string selectedSignId || currentQuestion is null || quizSession is null)
            {
                MessageBox.Show("Выберите вариант ответа.", "Викторина");
                return;
            }

            bool isCorrect = quizSession.SubmitAnswer(currentQuestion, selectedSignId);
            score.Text = $"Счет: {quizSession.Score}";
            MessageBox.Show(
                isCorrect ? "Верно!" : $"Неверно. Правильный ответ: {currentQuestion.CorrectSign.Name}.",
                "Результат ответа");
            answerButton.Enabled = false;
            nextButton.Enabled = true;
        };
        nextButton.Click += (_, _) => BuildQuestion();

        content.Controls.Add(CreateBackButton());
        content.Controls.Add(score);
        content.Controls.Add(prompt);
        content.Controls.Add(answers);
        content.Controls.Add(answerButton);
        content.Controls.Add(nextButton);
        BuildQuestion();
    }

    private void ShowAdminMode()
    {
        Controls.Clear();
        Panel page = CreateFillPage("Панель администратора");
        TableLayoutPanel layout = new()
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68));

        ListBox signList = new()
        {
            Dock = DockStyle.Fill,
            DisplayMember = nameof(ZodiacSign.Name),
            Font = BuildFont(FontStyle.Regular)
        };
        foreach (ZodiacSign sign in catalog.Signs)
        {
            signList.Items.Add(sign);
        }

        TextBox idBox = CreateTextBox();
        TextBox nameBox = CreateTextBox();
        TextBox startBox = CreateTextBox();
        TextBox endBox = CreateTextBox();
        TextBox imageBox = CreateTextBox();
        TextBox hintBox = CreateTextBox(multiline: true);
        TextBox descriptionBox = CreateTextBox(multiline: true);

        FlowLayoutPanel editor = new()
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            AutoScroll = true,
            WrapContents = false,
            Padding = new Padding(18)
        };

        editor.Controls.Add(CreateLabel("Идентификатор:", 520, 28));
        editor.Controls.Add(idBox);
        editor.Controls.Add(CreateLabel("Название:", 520, 28));
        editor.Controls.Add(nameBox);
        editor.Controls.Add(CreateLabel("Начало периода (MM-DD):", 520, 28));
        editor.Controls.Add(startBox);
        editor.Controls.Add(CreateLabel("Конец периода (MM-DD):", 520, 28));
        editor.Controls.Add(endBox);
        editor.Controls.Add(CreateLabel("Файл изображения:", 520, 28));
        editor.Controls.Add(imageBox);
        editor.Controls.Add(CreateLabel("Подсказка для викторины:", 520, 28));
        editor.Controls.Add(hintBox);
        editor.Controls.Add(CreateLabel("Описание:", 520, 28));
        editor.Controls.Add(descriptionBox);

        Button newButton = CreateButton("Новая тема", 160, 42);
        Button chooseImageButton = CreateButton("Выбрать изображение", 220, 42);
        Button saveButton = CreateButton("Сохранить в XML", 190, 42);
        Button deleteButton = CreateButton("Удалить", 140, 42);
        Button backButton = CreateBackButton();

        FlowLayoutPanel buttons = new()
        {
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight
        };
        buttons.Controls.Add(newButton);
        buttons.Controls.Add(chooseImageButton);
        buttons.Controls.Add(saveButton);
        buttons.Controls.Add(deleteButton);
        buttons.Controls.Add(backButton);
        editor.Controls.Add(buttons);

        void FillEditor(ZodiacSign? sign)
        {
            idBox.Text = sign?.Id ?? string.Empty;
            nameBox.Text = sign?.Name ?? string.Empty;
            startBox.Text = sign?.Start ?? "01-01";
            endBox.Text = sign?.End ?? "01-01";
            imageBox.Text = sign?.ImageFile ?? string.Empty;
            hintBox.Text = sign?.QuizHint ?? string.Empty;
            descriptionBox.Text = sign?.Description ?? string.Empty;
        }

        ZodiacSign ReadEditor() => new()
        {
            Id = idBox.Text.Trim(),
            Name = nameBox.Text.Trim(),
            Start = startBox.Text.Trim(),
            End = endBox.Text.Trim(),
            ImageFile = imageBox.Text.Trim(),
            QuizHint = hintBox.Text.Trim(),
            Description = descriptionBox.Text.Trim()
        };

        signList.SelectedIndexChanged += (_, _) => FillEditor(signList.SelectedItem as ZodiacSign);
        newButton.Click += (_, _) =>
        {
            signList.ClearSelected();
            FillEditor(null);
        };
        chooseImageButton.Click += (_, _) =>
        {
            using OpenFileDialog dialog = new()
            {
                Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp;*.gif|All files|*.*",
                Title = "Выберите изображение знака"
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            string fileName = Path.GetFileName(dialog.FileName);
            string targetPath = Path.Combine(imageDirectory, fileName);
            File.Copy(dialog.FileName, targetPath, overwrite: true);
            imageBox.Text = fileName;
        };
        saveButton.Click += (_, _) =>
        {
            try
            {
                ZodiacSign sign = ReadEditor();
                _ = sign.StartDate;
                _ = sign.EndDate;
                repository.AddOrUpdate(sign);
                LoadCatalog();
                MessageBox.Show("Данные сохранены в XML-файл.", "Администратор");
                ShowAdminMode();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка сохранения");
            }
        };
        deleteButton.Click += (_, _) =>
        {
            if (signList.SelectedItem is not ZodiacSign selected)
            {
                MessageBox.Show("Выберите запись для удаления.", "Администратор");
                return;
            }

            if (MessageBox.Show($"Удалить знак '{selected.Name}'?", "Подтверждение", MessageBoxButtons.YesNo) != DialogResult.Yes)
            {
                return;
            }

            repository.Delete(selected.Id);
            LoadCatalog();
            DeleteImageIfUnused(selected.ImageFile);
            ShowAdminMode();
        };

        layout.Controls.Add(signList, 0, 0);
        layout.Controls.Add(editor, 1, 0);
        page.Controls.Add(layout);
        if (signList.Items.Count > 0)
        {
            signList.SelectedIndex = 0;
        }

        ApplyTheme();
    }

    private Panel CreatePage(string title)
    {
        Panel page = new()
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(28)
        };
        Controls.Add(page);

        Label header = new()
        {
            Text = title,
            Dock = DockStyle.Top,
            Height = 64,
            Font = BuildFont(FontStyle.Bold, 8),
            TextAlign = ContentAlignment.MiddleCenter
        };
        page.Controls.Add(header);

        FlowLayoutPanel content = new()
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(32, 24, 32, 24)
        };
        page.Controls.Add(content);
        content.BringToFront();
        return content;
    }

    private Panel CreateFillPage(string title)
    {
        Panel page = new()
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(28)
        };
        Controls.Add(page);

        Label header = new()
        {
            Text = title,
            Dock = DockStyle.Top,
            Height = 64,
            Font = BuildFont(FontStyle.Bold, 8),
            TextAlign = ContentAlignment.MiddleCenter
        };
        page.Controls.Add(header);

        Panel content = new()
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(16)
        };
        page.Controls.Add(content);
        content.BringToFront();
        return content;
    }

    private void AddMenuButton(Control parent, string text, Action action)
    {
        Button button = CreateButton(text, 360, 48);
        button.Click += (_, _) => action();
        parent.Controls.Add(button);
    }

    private Button CreateBackButton()
    {
        Button button = CreateButton("В главное меню", 180, 42);
        button.Click += (_, _) => ShowMainMenu();
        return button;
    }

    private Button CreateButton(string text, int width, int height) => new()
    {
        Text = text,
        Width = width,
        Height = height,
        Font = BuildFont(FontStyle.Bold),
        Margin = new Padding(0, 8, 0, 8),
        FlatStyle = FlatStyle.Flat
    };

    private Label CreateLabel(string text, int width, int height) => new()
    {
        Text = text,
        Width = width,
        Height = height,
        Font = BuildFont(FontStyle.Regular),
        Margin = new Padding(0, 8, 0, 4)
    };

    private ComboBox CreateComboBox(IEnumerable<string> values)
    {
        ComboBox comboBox = new()
        {
            Width = 260,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = BuildFont(FontStyle.Regular)
        };
        comboBox.Items.AddRange(values.Cast<object>().ToArray());
        return comboBox;
    }

    private TextBox CreateTextBox(bool multiline = false) => new()
    {
        Width = 560,
        Height = multiline ? 90 : 34,
        Multiline = multiline,
        ScrollBars = multiline ? ScrollBars.Vertical : ScrollBars.None,
        Font = BuildFont(FontStyle.Regular),
        Margin = new Padding(0, 0, 0, 8)
    };

    private PictureBox CreateImageBox() => new()
    {
        Width = 360,
        Height = 220,
        SizeMode = PictureBoxSizeMode.Zoom,
        BorderStyle = BorderStyle.FixedSingle,
        Margin = new Padding(0, 8, 0, 8)
    };

    private Font BuildFont(FontStyle style, float extraSize = 0f)
    {
        return new Font(settings.FontFamily, settings.FontSizeInPoints + extraSize, style);
    }

    private void RenderImage(PictureBox imageBox, ZodiacSign sign)
    {
        imageBox.Image?.Dispose();
        string imagePath = Path.Combine(imageDirectory, sign.ImageFile);
        if (!string.IsNullOrWhiteSpace(sign.ImageFile) && File.Exists(imagePath))
        {
            using FileStream stream = File.OpenRead(imagePath);
            using Image loadedImage = Image.FromStream(stream);
            imageBox.Image = new Bitmap(loadedImage);
            return;
        }

        imageBox.Image = CreatePlaceholderImage(sign.Name, imageBox.Width, imageBox.Height);
    }

    private static Image CreatePlaceholderImage(string text, int width, int height)
    {
        Bitmap bitmap = new(width, height);
        using Graphics graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using LinearGradientBrush brush = new(
            new Rectangle(0, 0, width, height),
            Color.MidnightBlue,
            Color.MediumPurple,
            LinearGradientMode.ForwardDiagonal);
        graphics.FillRectangle(brush, 0, 0, width, height);
        using Font font = new("Segoe UI", 28, FontStyle.Bold);
        using Brush textBrush = new SolidBrush(Color.White);
        StringFormat format = new()
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        };
        graphics.DrawString(text, font, textBrush, new RectangleF(0, 0, width, height), format);
        return bitmap;
    }

    private void DeleteImageIfUnused(string imageFile)
    {
        if (string.IsNullOrWhiteSpace(imageFile) ||
            catalog.Signs.Any(sign => sign.ImageFile.Equals(imageFile, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        string path = Path.Combine(imageDirectory, imageFile);
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    private void ApplyTheme()
    {
        ThemePalette palette = ThemePalette.From(settings.Theme);
        BackColor = palette.Background;
        ApplyThemeRecursive(this, palette);
    }

    private void ApplyThemeRecursive(Control control, ThemePalette palette)
    {
        control.BackColor = palette.Background;
        control.ForeColor = palette.Foreground;
        control.Font = BuildFont(control.Font.Style);

        if (control is Button button)
        {
            button.BackColor = palette.Accent;
            button.ForeColor = palette.ButtonText;
            button.FlatAppearance.BorderColor = palette.Foreground;
        }
        else if (control is TextBoxBase or ComboBox or ListBox)
        {
            control.BackColor = palette.InputBackground;
            control.ForeColor = palette.Foreground;
        }

        foreach (Control child in control.Controls)
        {
            ApplyThemeRecursive(child, palette);
        }
    }
}

internal sealed record ThemePalette(
    Color Background,
    Color Foreground,
    Color Accent,
    Color ButtonText,
    Color InputBackground)
{
    public static ThemePalette From(ThemeKind theme) => theme switch
    {
        ThemeKind.Night => new ThemePalette(
            Color.FromArgb(28, 31, 43),
            Color.WhiteSmoke,
            Color.FromArgb(82, 106, 170),
            Color.White,
            Color.FromArgb(43, 47, 63)),
        ThemeKind.Violet => new ThemePalette(
            Color.FromArgb(247, 240, 255),
            Color.FromArgb(47, 35, 73),
            Color.FromArgb(149, 93, 196),
            Color.White,
            Color.White),
        _ => new ThemePalette(
            Color.FromArgb(245, 247, 250),
            Color.FromArgb(35, 39, 47),
            Color.FromArgb(63, 132, 197),
            Color.White,
            Color.White)
    };
}
