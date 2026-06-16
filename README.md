# ZodiacQuiz

Учебный многомодульный C#-проект по обработке XML-файлов: приложение
«Знаки Зодиака» с главным меню, настройками интерфейса, расчетом знака по
дате рождения, викториной, слайд-шоу и панелью администратора.

## Структура

- `src/ZodiacQuiz.Core` - доменная модель, расчет возраста и знака Зодиака,
  XML-репозиторий, генератор вопросов викторины.
- `src/ZodiacQuiz.WinForms` - оконное приложение Windows Forms.
- `tests/ZodiacQuiz.Tests` - unit-тесты чтения/записи XML и формирования
  вопросов.
- `resources/zodiac.xml` - исходный XML-каталог знаков Зодиака.
- `docs/report.md` - отчетные материалы: диаграммы, макеты, план и протокол
  тестирования.

## Запуск

Проект ориентирован на .NET 8 SDK и Windows Forms:

```bash
dotnet restore ZodiacQuiz.sln
dotnet test ZodiacQuiz.sln
dotnet run --project src/ZodiacQuiz.WinForms/ZodiacQuiz.WinForms.csproj
```

На Linux можно собирать и тестировать модуль `ZodiacQuiz.Core`; запуск
WinForms-интерфейса выполняется в Windows-среде.
