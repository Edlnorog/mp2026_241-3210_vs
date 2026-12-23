using System.Drawing;
using System.Windows.Forms;

// Точка входа. Настраиваем Windows Forms и открываем окно с карточками.
ApplicationConfiguration.Initialize();
Application.Run(new FlashcardWindow());

// Класс WordCard описывает одну карточку. Для каждой строки словаря создаём отдельный объект.
// У каждой пары слов есть тема и общая для обоих направлений отметка «Знаю».
class WordCard
{
    public string Russian;
    public string English;
    public string Category;
    public bool Learned;

    // Конструктор получает оба слова и категорию. Новая карточка по умолчанию ещё не выучена.
    public WordCard(string russian, string english, string category)
    {
        Russian = russian;
        English = english;
        Category = category;
    }
}

// FlashcardWindow — главное окно программы. От класса Form оно получает обычные возможности окна.
// Здесь храним колоду, обрабатываем нажатия и показываем выбранную сторону карточки.
class FlashcardWindow : Form
{
    // Список карточек и путь к словарю на диске.
    readonly List<WordCard> cards = new();
    readonly string wordsFile;

    readonly Random random = new();
    readonly Label cardLabel = new();
    readonly Label faceLabel = new();
    readonly Label progressLabel = new();
    readonly Panel cardArea = new();
    readonly Panel cardSurface = new();
    readonly System.Windows.Forms.Timer flipTimer = new() { Interval = 15 };
    readonly Button answerButton = new();
    readonly Button learnedButton = new();
    readonly Button repeatButton = new();
    readonly Button filterButton = new();
    readonly TextBox russianInput = new();
    readonly TextBox englishInput = new();
    const string All = "Все категории", Unsorted = "Без категории";
    // Первые два списка задают режим занятия, а третий — тему добавляемого слова.
    readonly ComboBox direction = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 205 };
    readonly ComboBox category = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 190 };
    readonly ComboBox newCategory = new() { Width = 170 };

    // Запоминаем текущую позицию, сторону карточки, шаг анимации и фильтр.
    int currentIndex;
    int animationStep;
    bool showingEnglish;
    bool targetEnglish;
    bool onlyNew;

    // Конструктор окна загружает словарь, создаёт элементы управления и показывает первую карточку.
    public FlashcardWindow()
    {
        // При запуске из проекта читаем исходный словарь. У отдельной сборки он рядом с exe.
        string folder = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", ".."));
        if (!File.Exists(Path.Combine(folder, "КарточкиАнглийского.csproj")))
            folder = AppContext.BaseDirectory;
        wordsFile = Path.Combine(folder, "words.txt");
        LoadCards();

        Text = "Карточки для изучения английского";
        ClientSize = new Size(830, 620);
        MinimumSize = new Size(790, 560);
        BackColor = Color.FromArgb(245, 247, 251);

        // Верхняя строка задаёт направление перевода и тему занятия.
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 5, ColumnCount = 1, Padding = new Padding(12) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        Controls.Add(layout);

        var settings = new FlowLayoutPanel { Dock = DockStyle.Fill };
        direction.Items.AddRange(new[] { "Русский → Английский", "Английский → Русский" });
        direction.SelectedIndex = 0;
        category.Items.Add(All);
        category.SelectedIndex = 0;
        newCategory.Items.Add(Unsorted);
        newCategory.Text = Unsorted;
        // Из словаря берём названия тем, убираем повторы и сортируем по алфавиту.
        foreach (var topic in cards.Select(c => c.Category).Distinct().OrderBy(t => t))
            AddCategory(topic);
        settings.Controls.Add(new Label { Text = "Перевод", AutoSize = true, Padding = new Padding(0, 4, 0, 0) });
        settings.Controls.Add(direction);
        settings.Controls.Add(new Label { Text = "Категория", AutoSize = true, Padding = new Padding(16, 4, 0, 0) });
        settings.Controls.Add(category);
        layout.Controls.Add(settings, 0, 0);
        // При смене языка остаёмся на том же слове, а новую тему начинаем с первой карточки.
        direction.SelectedIndexChanged += (_, _) => ShowFront();
        category.SelectedIndexChanged += (_, _) =>
        {
            currentIndex = 0;
            newCategory.Text = category.SelectedIndex == 0 ? Unsorted : category.Text;
            ShowFront();
        };

        progressLabel.Dock = DockStyle.Fill;
        progressLabel.TextAlign = ContentAlignment.MiddleCenter;
        progressLabel.Font = new Font("Segoe UI", 11, FontStyle.Bold);
        progressLabel.ForeColor = Color.FromArgb(63, 76, 97);
        layout.Controls.Add(progressLabel, 0, 1);

        // Фон вокруг карточки и сама белая карточка.
        cardArea.Dock = DockStyle.Fill;
        cardArea.BackColor = Color.FromArgb(232, 238, 247);
        layout.Controls.Add(cardArea, 0, 2);

        cardSurface.BorderStyle = BorderStyle.FixedSingle;
        cardSurface.BackColor = Color.White;
        cardArea.Controls.Add(cardSurface);
        faceLabel.Dock = DockStyle.Top;
        faceLabel.Height = 36;
        faceLabel.TextAlign = ContentAlignment.MiddleCenter;
        faceLabel.BackColor = Color.Transparent;
        faceLabel.Font = new Font("Segoe UI", 10, FontStyle.Bold);
        faceLabel.ForeColor = Color.FromArgb(112, 128, 150);
        cardSurface.Controls.Add(faceLabel);

        cardLabel.Dock = DockStyle.Fill;
        cardLabel.Font = new Font("Segoe UI", 34, FontStyle.Bold);
        cardLabel.ForeColor = Color.FromArgb(39, 55, 78);
        cardLabel.BackColor = Color.Transparent;
        cardLabel.TextAlign = ContentAlignment.MiddleCenter;
        // Щелчок запускает переворот, а таймер управляет подсветкой.
        cardLabel.Click += (_, _) => FlipCard();
        cardSurface.Controls.Add(cardLabel);
        cardArea.Resize += (_, _) => CenterCard();
        flipTimer.Tick += (_, _) => AnimateFlip();

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Padding = new Padding(0, 8, 0, 0) };
        var previousButton = MakeButton("← Назад");
        answerButton.Text = "Показать перевод";
        answerButton.AutoSize = true;
        learnedButton.Text = "Знаю";
        learnedButton.AutoSize = true;
        repeatButton.Text = "Повторить";
        repeatButton.AutoSize = true;
        var nextButton = MakeButton("Дальше →");
        var shuffleButton = MakeButton("Перемешать");
        filterButton.AutoSize = true;

        // Назначаем каждой кнопке действие при нажатии.
        previousButton.Click += (_, _) => MoveCard(-1);
        answerButton.Click += (_, _) => FlipCard();
        learnedButton.Click += (_, _) => MarkLearned();
        repeatButton.Click += (_, _) => MarkForRepeat();
        nextButton.Click += (_, _) => MoveCard(1);
        shuffleButton.Click += (_, _) => ShuffleCards();
        filterButton.Click += (_, _) => ToggleFilter();

        buttons.Controls.Add(previousButton);
        buttons.Controls.Add(answerButton);
        buttons.Controls.Add(learnedButton);
        buttons.Controls.Add(repeatButton);
        buttons.Controls.Add(nextButton);
        buttons.Controls.Add(shuffleButton);
        buttons.Controls.Add(filterButton);
        layout.Controls.Add(buttons, 0, 3);

        // Поля для ввода новой пары слов.
        var addPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0) };
        russianInput.Width = 170;
        russianInput.PlaceholderText = "Слово по-русски";
        englishInput.Width = 170;
        englishInput.PlaceholderText = "Word in English";
        var addButton = MakeButton("Добавить карточку");
        addButton.Click += (_, _) => AddCard();
        addPanel.Controls.Add(russianInput);
        addPanel.Controls.Add(englishInput);
        addPanel.Controls.Add(newCategory);
        addPanel.Controls.Add(addButton);
        layout.Controls.Add(addPanel, 0, 4);

        CenterCard();
        ShowFront();
    }

    // В нижнем списке можно выбрать готовую тему или напечатать новую.
    void AddCategory(string topic)
    {
        if (!category.Items.Contains(topic)) category.Items.Add(topic);
        if (!newCategory.Items.Contains(topic)) newCategory.Items.Add(topic);
    }

    // Читаем словарь, пропуская пустые строки и неполные пары.
    void LoadCards()
    {
        try
        {
            if (!File.Exists(wordsFile)) return;
            foreach (string line in File.ReadLines(wordsFile))
            {
                // Формат «яблоко = apple | Еда». Строки без темы тоже подходят.
                string[] parts = line.Split('|', 2, StringSplitOptions.TrimEntries);
                string topic = parts.Length == 2 && parts[1] != "" && parts[1] != All ? parts[1] : Unsorted;
                string[] words = parts[0].Split('=', 2, StringSplitOptions.TrimEntries);
                if (words.Length == 2 && words[0] != "" && words[1] != "")
                    cards.Add(new WordCard(words[0], words[1], topic));
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show($"Не удалось прочитать словарь.\n{ex.Message}");
        }
    }

    // Задаём общий вид кнопок «Назад», «Дальше», «Перемешать» и «Добавить карточку».
    Button MakeButton(string text)
    {
        return new Button
        {
            Text = text,
            AutoSize = true,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.White,
            ForeColor = Color.FromArgb(49, 65, 87),
            Margin = new Padding(3)
        };
    }

    // Подбираем размер карточки и размещаем её по центру.
    void CenterCard()
    {
        int width = Math.Min(560, Math.Max(220, cardArea.ClientSize.Width - 48));
        int height = Math.Min(260, Math.Max(150, cardArea.ClientSize.Height - 36));
        cardSurface.Size = new Size(width, height);
        cardSurface.Location = new Point((cardArea.ClientSize.Width - width) / 2, (cardArea.ClientSize.Height - height) / 2);
    }

    // Для подсчёта прогресса учитываем и выученные слова выбранной темы.
    List<WordCard> GetVisibleCards(bool includeLearned = false)
    {
        string topic = category.Text;
        // Обе проверки должны пройти одновременно. Сначала проверяем тему, затем отметку «Знаю».
        return cards.FindAll(card => (topic == All || card.Category == topic)
            && (includeLearned || !onlyNew || !card.Learned));
    }

    // Останавливаем старую анимацию и показываем слово на выбранном языке.
    void ShowFront()
    {
        flipTimer.Stop();
        cardSurface.BackColor = Color.White;
        showingEnglish = direction.SelectedIndex == 1;
        ShowCard();
    }

    // Обновляем слово, подпись языка, счётчик прогресса и кнопки.
    void ShowCard()
    {
        var visibleCards = GetVisibleCards();
        var topicCards = GetVisibleCards(includeLearned: true);
        int learnedCount = topicCards.Count(card => card.Learned);
        progressLabel.Text = $"Выучено: {learnedCount} из {topicCards.Count}";
        filterButton.Text = onlyNew ? "Показать все" : "Только новые";

        if (visibleCards.Count == 0)
        {
            faceLabel.Text = "ГОТОВО";
            cardLabel.Text = topicCards.Count == 0 ? "Добавь первую карточку" : "Все слова выучены!";
            answerButton.Enabled = learnedButton.Enabled = repeatButton.Enabled = false;
            return;
        }

        // После фильтрации карточек может стать меньше. Ограничиваем индекс размером нового списка.
        currentIndex = Math.Clamp(currentIndex, 0, visibleCards.Count - 1);
        var card = visibleCards[currentIndex];
        cardLabel.Text = showingEnglish ? card.English : card.Russian;
        string language = showingEnglish ? "ENGLISH" : "РУССКОЕ СЛОВО";
        faceLabel.Text = $"{language}   ·   {card.Category}";
        progressLabel.Text += $"     Карточка {currentIndex + 1} из {visibleCards.Count}";
        answerButton.Text = showingEnglish == (direction.SelectedIndex == 1) ? "Показать перевод" : "Вернуть слово";
        answerButton.Enabled = learnedButton.Enabled = repeatButton.Enabled = true;
    }

    // Запускаем смену стороны, если предыдущая анимация завершилась.
    void FlipCard()
    {
        if (GetVisibleCards().Count == 0 || flipTimer.Enabled) return;
        targetEnglish = !showingEnglish;
        animationStep = 0;
        flipTimer.Start();
    }

    // На каждом шаге таймера усиливаем или ослабляем подсветку.
    void AnimateFlip()
    {
        animationStep++;
        int half = 6;
        int strength = animationStep <= half ? animationStep : half * 2 - animationStep;
        cardSurface.BackColor = Color.FromArgb(255 - strength * 5, 255 - strength * 2, 255);

        // В середине лёгкой подсветки меняем сторону карточки; слово не меняет размер.
        if (animationStep == half)
        {
            showingEnglish = targetEnglish;
            ShowCard();
        }
        if (animationStep >= half * 2)
        {
            flipTimer.Stop();
            cardSurface.BackColor = Color.White;
        }
    }

    // Листаем карточки по кругу внутри текущей категории.
    void MoveCard(int step)
    {
        int count = GetVisibleCards().Count;
        if (count == 0) return;
        // Остаток от деления (%) позволяет перейти с последней карточки на первую и обратно.
        currentIndex = (currentIndex + step + count) % count;
        ShowFront();
    }

    // В режиме «Только новые» выученная карточка сама исчезает из списка.
    void MarkLearned()
    {
        var visibleCards = GetVisibleCards();
        if (visibleCards.Count == 0) return;
        visibleCards[currentIndex].Learned = true;
        if (!onlyNew) currentIndex = (currentIndex + 1) % visibleCards.Count;
        ShowFront();
    }

    // Снимаем отметку «Знаю» и переходим к следующему слову.
    void MarkForRepeat()
    {
        var visibleCards = GetVisibleCards();
        if (visibleCards.Count == 0) return;
        visibleCards[currentIndex].Learned = false;
        MoveCard(1);
    }

    // Переключаем фильтр и показываем первую подходящую карточку.
    void ToggleFilter()
    {
        onlyNew = !onlyNew;
        currentIndex = 0;
        ShowFront();
    }

    // Перемешиваем колоду, по очереди заполняя позиции с конца списка.
    void ShuffleCards()
    {
        for (int i = cards.Count - 1; i > 0; i--)
        {
            int other = random.Next(i + 1);
            (cards[i], cards[other]) = (cards[other], cards[i]);
        }
        currentIndex = 0;
        ShowFront();
    }

    // Проверяем оба слова и добавляем пару в колоду после записи в файл.
    void AddCard()
    {
        string russian = russianInput.Text.Trim();
        string english = englishInput.Text.Trim();
        string topic = newCategory.Text.Trim();
        if (topic == "") topic = Unsorted;
        if (russian == "" || english == "")
        {
            MessageBox.Show("Введи оба слова.");
            return;
        }

        if (russian.Contains('|') || english.Contains('|') || topic.Contains('|') || topic == All)
        {
            MessageBox.Show("Убери знак | из полей и выбери название темы, отличное от «Все категории».");
            return;
        }
        if (russian.Contains('='))
        {
            MessageBox.Show("Убери знак = из русского слова. Он разделяет слово и перевод.");
            return;
        }

        try
        {
            // Если последняя строка была дописана вручную, у неё может не быть переноса.
            string text = File.Exists(wordsFile) ? File.ReadAllText(wordsFile) : "";
            string separator = text.Length > 0 && !text.EndsWith('\n') ? Environment.NewLine : "";
            File.AppendAllText(wordsFile, $"{separator}{russian} = {english} | {topic}{Environment.NewLine}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show($"Не удалось сохранить карточку.\n{ex.Message}");
            return;
        }

        // После успешной записи сразу показываем новое слово в подходящей категории.
        cards.Add(new WordCard(russian, english, topic));
        AddCategory(topic);
        if (category.SelectedIndex != 0) category.SelectedItem = topic;
        russianInput.Clear();
        englishInput.Clear();
        currentIndex = GetVisibleCards().Count - 1;
        ShowFront();
    }
}


