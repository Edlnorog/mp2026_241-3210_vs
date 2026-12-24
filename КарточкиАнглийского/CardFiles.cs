using System.Text.Json;

// Работа с диском. Словарь можно менять вручную, а отметки сохраняются отдельно.
partial class FlashcardWindow
{
    readonly string wordsFile = FindDictionary();
    readonly string progressFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "КарточкиАнглийского", "progress.json");

    // При запуске из проекта читаем исходный словарь. У отдельной сборки он рядом с exe.
    static string FindDictionary()
    {
        string folder = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", ".."));
        if (!File.Exists(Path.Combine(folder, "КарточкиАнглийского.csproj")))
            folder = AppContext.BaseDirectory;
        return Path.Combine(folder, "words.txt");
    }

    // Все операции с файлами сообщают об ошибках одинаково. Action — это переданное действие.
    static bool TryFile(string error, Action action)
    {
        try
        {
            action();
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            MessageBox.Show($"{error}\n{ex.Message}");
            return false;
        }
    }

    // В строке «яблоко = apple | Еда» сначала отделяем тему, затем разделяем слова.
    void LoadCards()
    {
        if (!File.Exists(wordsFile)) return;
        TryFile("Не удалось прочитать словарь.", () =>
        {
            foreach (string line in File.ReadLines(wordsFile))
            {
                string[] parts = line.Split('|', 2, StringSplitOptions.TrimEntries);
                string[] words = parts[0].Split('=', 2, StringSplitOptions.TrimEntries);
                // Пропускаем строки без слова или перевода, чтобы не создавать пустые карточки.
                if (words.Length != 2 || words[0] == "" || words[1] == "") continue;

                string category = parts.Length == 2 ? parts[1] : "";
                // Если тема не указана, слово попадёт в группу «Без категории».
                if (category == "" || category == All) category = Unsorted;
                cards.Add(new WordCard(words[0], words[1], category));
            }
        });
    }

    // Проверяем разделители до записи, чтобы при следующем запуске строка читалась правильно.
    bool AppendCard(WordCard card)
    {
        string error = "";
        if (card.Russian == "" || card.English == "")
            error = "Введи оба слова.";
        else if (card.Russian.Contains('|') || card.English.Contains('|') || card.Category.Contains('|') || card.Category == All)
            error = "Убери знак | из полей и выбери название темы, отличное от «Все категории».";
        else if (card.Russian.Contains('='))
            error = "Убери знак = из русского слова. Он разделяет слово и перевод.";

        if (error != "")
        {
            MessageBox.Show(error);
            return false;
        }

        return TryFile("Не удалось сохранить карточку.", () =>
        {
            // После ручного редактирования последняя строка может не заканчиваться переносом.
            string text = File.Exists(wordsFile) ? File.ReadAllText(wordsFile) : "";
            string separator = text.Length > 0 && !text.EndsWith('\n') ? Environment.NewLine : "";
            File.AppendAllText(wordsFile, separator + card.Key + Environment.NewLine);
        });
    }

    // Ищем отметку по содержимому карточки. После перемешивания номера слов меняются.
    void LoadProgress()
    {
        if (!File.Exists(progressFile)) return;
        TryFile("Не удалось прочитать прогресс.", () =>
        {
            var progress = JsonSerializer.Deserialize<Dictionary<string, WordStatus>>(File.ReadAllText(progressFile));
            if (progress == null) return;
            foreach (var card in cards)
                if (progress.TryGetValue(card.Key, out var status) && Enum.IsDefined(status))
                    card.Status = status;
        });
    }

    // Записываем только оценённые слова. Сначала готовим файл целиком, затем заменяем старый.
    void SaveProgress()
    {
        TryFile("Отметка действует до закрытия программы. Не удалось сохранить прогресс.", () =>
        {
            var progress = new Dictionary<string, WordStatus>();
            foreach (var card in cards)
                if (card.Status != WordStatus.New) progress[card.Key] = card.Status;
            Directory.CreateDirectory(Path.GetDirectoryName(progressFile)!);
            File.WriteAllText(progressFile + ".tmp", JsonSerializer.Serialize(progress));
            File.Move(progressFile + ".tmp", progressFile, true);
        });
    }
}
