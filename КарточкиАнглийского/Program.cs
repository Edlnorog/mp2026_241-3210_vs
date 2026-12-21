using System.Drawing;
using System.Windows.Forms;

ApplicationConfiguration.Initialize();
Application.Run(new FlashcardWindow());

class WordCard
{
    public string Russian;
    public string English;
    public bool Learned;

    public WordCard(string russian, string english)
    {
        Russian = russian;
        English = english;
    }
}

class FlashcardWindow : Form
{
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
    int currentIndex;
    int animationStep;
    bool showingEnglish;
    bool targetEnglish;
    bool onlyNew;

    public FlashcardWindow()
    {
        // При запуске из проекта читаем исходный словарь. У отдельной сборки он рядом с exe.
        string folder = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", ".."));
        if (!File.Exists(Path.Combine(folder, "КарточкиАнглийского.csproj")))
            folder = AppContext.BaseDirectory;
        wordsFile = Path.Combine(folder, "words.txt");
        LoadCards();

        Text = "Карточки для изучения английского";
        ClientSize = new Size(800, 590);
        MinimumSize = new Size(700, 540);
        BackColor = Color.FromArgb(245, 247, 251);

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 4, ColumnCount = 1, Padding = new Padding(12) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        Controls.Add(layout);

        progressLabel.Dock = DockStyle.Fill;
        progressLabel.TextAlign = ContentAlignment.MiddleCenter;
        progressLabel.Font = new Font("Segoe UI", 11, FontStyle.Bold);
        progressLabel.ForeColor = Color.FromArgb(63, 76, 97);
        layout.Controls.Add(progressLabel, 0, 0);

        // Фон вокруг карточки и сама белая карточка.
        cardArea.Dock = DockStyle.Fill;
        cardArea.BackColor = Color.FromArgb(232, 238, 247);
        layout.Controls.Add(cardArea, 0, 1);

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
        layout.Controls.Add(buttons, 0, 2);

        var addPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0) };
        russianInput.Width = 170;
        russianInput.PlaceholderText = "Слово по-русски";
        englishInput.Width = 170;
        englishInput.PlaceholderText = "Word in English";
        var addButton = MakeButton("Добавить карточку");
        addButton.Click += (_, _) => AddCard();
        addPanel.Controls.Add(russianInput);
        addPanel.Controls.Add(englishInput);
        addPanel.Controls.Add(addButton);
        layout.Controls.Add(addPanel, 0, 3);

        CenterCard();
        ShowCard();
    }

    void LoadCards()
    {
        try
        {
            if (!File.Exists(wordsFile)) return;
            foreach (string line in File.ReadLines(wordsFile))
            {
                // Каждая строка — одна пара, например «яблоко = apple».
                string[] words = line.Split('=', 2, StringSplitOptions.TrimEntries);
                if (words.Length == 2 && words[0] != "" && words[1] != "")
                    cards.Add(new WordCard(words[0], words[1]));
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show($"Не удалось прочитать словарь.\n{ex.Message}");
        }
    }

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

    void CenterCard()
    {
        int width = Math.Min(560, Math.Max(220, cardArea.ClientSize.Width - 48));
        int height = Math.Min(260, Math.Max(150, cardArea.ClientSize.Height - 36));
        cardSurface.Size = new Size(width, height);
        cardSurface.Location = new Point((cardArea.ClientSize.Width - width) / 2, (cardArea.ClientSize.Height - height) / 2);
    }

    List<WordCard> GetVisibleCards()
    {
        return cards.FindAll(card => !onlyNew || !card.Learned);
    }

    void ShowCard()
    {
        var visibleCards = GetVisibleCards();
        int learnedCount = cards.FindAll(card => card.Learned).Count;
        progressLabel.Text = $"Выучено: {learnedCount} из {cards.Count}";
        filterButton.Text = onlyNew ? "Показать все" : "Только новые";

        if (visibleCards.Count == 0)
        {
            faceLabel.Text = "ГОТОВО";
            cardLabel.Text = "Новых карточек нет!\nДобавь слова или покажи все карточки.";
            answerButton.Enabled = learnedButton.Enabled = repeatButton.Enabled = false;
            return;
        }

        currentIndex = Math.Clamp(currentIndex, 0, visibleCards.Count - 1);
        var card = visibleCards[currentIndex];
        cardLabel.Text = showingEnglish ? card.English : card.Russian;
        faceLabel.Text = showingEnglish ? "ENGLISH" : "РУССКОЕ СЛОВО";
        progressLabel.Text += $"     Карточка {currentIndex + 1} из {visibleCards.Count}";
        answerButton.Text = showingEnglish ? "Показать русское слово" : "Показать перевод";
        answerButton.Enabled = learnedButton.Enabled = repeatButton.Enabled = true;
    }

    void FlipCard()
    {
        if (GetVisibleCards().Count == 0 || flipTimer.Enabled) return;
        targetEnglish = !showingEnglish;
        animationStep = 0;
        flipTimer.Start();
    }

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

    void MoveCard(int direction)
    {
        int count = GetVisibleCards().Count;
        if (count == 0) return;
        currentIndex = (currentIndex + direction + count) % count;
        showingEnglish = false;
        ShowCard();
    }

    void MarkLearned()
    {
        var visibleCards = GetVisibleCards();
        if (visibleCards.Count == 0) return;
        visibleCards[currentIndex].Learned = true;
        if (!onlyNew) currentIndex++;
        showingEnglish = false;
        ShowCard();
    }

    void MarkForRepeat()
    {
        var visibleCards = GetVisibleCards();
        if (visibleCards.Count == 0) return;
        visibleCards[currentIndex].Learned = false;
        MoveCard(1);
    }

    void ToggleFilter()
    {
        onlyNew = !onlyNew;
        currentIndex = 0;
        showingEnglish = false;
        ShowCard();
    }

    void ShuffleCards()
    {
        for (int i = cards.Count - 1; i > 0; i--)
        {
            int other = random.Next(i + 1);
            (cards[i], cards[other]) = (cards[other], cards[i]);
        }
        currentIndex = 0;
        showingEnglish = false;
        ShowCard();
    }

    void AddCard()
    {
        string russian = russianInput.Text.Trim();
        string english = englishInput.Text.Trim();
        if (russian == "" || english == "")
        {
            MessageBox.Show("Введи оба слова.");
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
            File.AppendAllText(wordsFile, $"{separator}{russian} = {english}{Environment.NewLine}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show($"Не удалось сохранить карточку.\n{ex.Message}");
            return;
        }

        cards.Add(new WordCard(russian, english));
        russianInput.Clear();
        englishInput.Clear();
        currentIndex = GetVisibleCards().Count - 1;
        showingEnglish = false;
        ShowCard();
    }
}


