// Точка входа. Настраиваем Windows Forms и открываем окно с карточками.
static class Program
{
    // Запускаем главный поток в режиме STA для работы с окнами Windows Forms.
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new FlashcardWindow());
    }
}

// У слова одна отметка для обоих направлений перевода.
enum WordStatus { New, Learned, Review }
// Значение page определяет, какая из трёх вкладок открыта.
enum StudyPage { Cards, Spelling, Vocabulary }

// WordCard хранит русское слово, перевод и тему. Во время занятия меняется только отметка.
record WordCard(string Russian, string English, string Category)
{
    public WordStatus Status;
    public string Word(bool english) => english ? English : Russian;

    // Строка словаря служит ключом прогресса даже после перемешивания.
    public string Key => $"{Russian} = {English} | {Category}";
}

// partial позволяет разделить один класс между файлами. Здесь находится логика занятия.
partial class FlashcardWindow : Form
{
    readonly List<WordCard> cards = new();
    readonly System.Windows.Forms.Timer flipTimer = new() { Interval = 15 };
    const string All = "Все категории", Unsorted = "Без категории";
    string topic = All;
    bool englishFirst;
    int currentIndex;
    int animationStep;
    bool showingEnglish;
    StudyPage page;
    // Если фильтр равен null, показываем все слова выбранной темы.
    WordStatus? filter;
    WordCard? current;
    int total, learned, available;

    // При запуске читаем слова, восстанавливаем отметки и показываем первую карточку.
    public FlashcardWindow()
    {
        LoadCards();
        LoadProgress();
        BuildWindow();
        flipTimer.Tick += (_, _) => AnimateFlip();
        ShowFront();
    }

    // Прогресс относится ко всей теме, а в занятие попадают только слова выбранной группы.
    bool InTopic(WordCard card) => topic == All || card.Category == topic;
    bool InGroup(WordCard card) => filter == null || card.Status == filter;
    List<WordCard> GetVisibleCards() => cards.FindAll(c => InTopic(c) && InGroup(c));

    // После смены настроек или слова заново выбираем карточку и обновляем счётчики.
    void ShowFront()
    {
        flipTimer.Stop();
        face.Pulse = 0;
        showingEnglish = englishFirst;

        var visible = GetVisibleCards();
        available = visible.Count;
        // Листаем по кругу. Для пустой группы ElementAtOrDefault вернёт null.
        if (currentIndex < 0) currentIndex = Math.Max(0, available - 1);
        if (currentIndex >= available) currentIndex = 0;
        current = visible.ElementAtOrDefault(currentIndex);

        total = cards.Count(InTopic);
        category.Text = topic;
        direction.Text = directions[englishFirst ? 1 : 0];
        groupButton.Text = GroupName(filter);
        previous.Enabled = next.Enabled = shuffle.Enabled = available > 1;
        know.Enabled = repeat.Enabled = answer.Enabled = check.Enabled = current != null;

        ShowCard();
        if (page == StudyPage.Spelling) ResetAnswer();
        if (page == StudyPage.Vocabulary) UpdateList();
        Invalidate(true);
    }

    // Переворот меняет только сторону текущей карточки.
    void ShowCard()
    {
        learned = cards.Count(c => InTopic(c) && c.Status == WordStatus.Learned);
        face.Card = current;
        face.English = showingEnglish;
        face.Back = showingEnglish != englishFirst;
        face.Spelling = page == StudyPage.Spelling;
        string empty = total == 0 ? "Добавьте первое слово" : "В этой группе нет слов";
        face.Text = current?.Word(showingEnglish) ?? empty;
        face.AccessibleName = face.Text + (current?.Status == WordStatus.Learned ? ", выучено" : "");
        face.Invalidate();
    }

    // Пока идёт переворот, повторный щелчок не запускает второй таймер.
    void FlipCard()
    {
        if (current == null || page != StudyPage.Cards || flipTimer.Enabled) return;
        animationStep = 0;
        flipTimer.Start();
    }

    // Меняем цвет и слово в середине подсветки. Размер букв от анимации не зависит.
    void AnimateFlip()
    {
        const int half = 6;
        animationStep++;
        face.Pulse = half - Math.Abs(half - animationStep);
        if (animationStep == half)
        {
            showingEnglish = !showingEnglish;
            ShowCard();
        }
        if (animationStep >= 2 * half) flipTimer.Stop();
        face.Invalidate();
    }

    void MoveCard(int step)
    {
        if (current == null) return;
        // Если слово вышло из группы, следующее уже заняло его место.
        if (step < 0 || InGroup(current)) currentIndex += step;
        ShowFront();
    }

    // Обе тренировки меняют одну и ту же отметку, в том числе у повторяющихся пар слов.
    void SetStatus(WordStatus status)
    {
        if (current == null) return;
        string key = current.Key;
        foreach (var card in cards)
            if (card.Key == key) card.Status = status;
        SaveProgress();
    }

    // Кнопки «Знаю» и «Повторить» сохраняют отметку и сразу открывают следующее слово.
    void RateCard(WordStatus status)
    {
        SetStatus(status);
        MoveCard(1);
    }

    // Поле доступно для ввода, пока пользователь не проверил ответ.
    void ResetAnswer()
    {
        answer.ReadOnly = false;
        answer.Clear();
        answer.PlaceholderText = englishFirst ? "Перевод на русском" : "Перевод на английском";
        check.Text = "Проверить";
        feedback.ForeColor = Paper.Muted;
        feedback.Text = current == null ? "Выберите другую группу или категорию" : "Enter — проверить ответ";
        if (current != null) answer.Focus();
    }

    // Первое нажатие Enter проверяет перевод, следующее открывает новое задание.
    void CheckAnswer()
    {
        if (current == null || page != StudyPage.Spelling) return;
        if (answer.ReadOnly)
        {
            MoveCard(1);
            return;
        }
        string typed = answer.Text.Trim();
        if (typed.Length == 0)
        {
            feedback.ForeColor = Paper.Muted;
            feedback.Text = "Сначала введите перевод";
            answer.Focus();
            return;
        }

        // Проверяем перевод на другом языке. Регистр букв и пробелы по краям не учитываем.
        string expected = current.Word(!englishFirst);
        bool correct = typed.Equals(expected, StringComparison.OrdinalIgnoreCase);
        SetStatus(correct ? WordStatus.Learned : WordStatus.Review);
        ShowCard();
        feedback.ForeColor = correct ? Paper.Green : Paper.Red;
        feedback.Text = correct ? "Верно! Слово выучено" : $"Правильный ответ — {expected}";
        answer.ReadOnly = true;
        check.Text = "Дальше";
        check.Focus();
        Invalidate(true);
    }

    // Перемешиваем колоду, по очереди заполняя позиции с конца списка.
    void ShuffleCards()
    {
        for (int i = cards.Count - 1; i > 0; i--)
        {
            int other = Random.Shared.Next(i + 1);
            (cards[i], cards[other]) = (cards[other], cards[i]);
        }
        currentIndex = 0;
        ShowFront();
    }

    // Меняем колоду только после успешной записи новой пары в словарь.
    bool AddCard(string russian, string english, string newTopic)
    {
        var card = new WordCard(russian, english, newTopic == "" ? Unsorted : newTopic);
        if (!AppendCard(card)) return false;

        cards.Add(card);
        if (topic != All) topic = card.Category;
        if (filter != WordStatus.New) filter = null;
        search.Clear();
        currentIndex = GetVisibleCards().Count - 1;
        ShowFront();
        return true;
    }

    // При закрытии окна освобождаем таймер анимации и всплывающие подсказки.
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            flipTimer.Dispose();
            hints.Dispose();
        }
        base.Dispose(disposing);
    }
}


