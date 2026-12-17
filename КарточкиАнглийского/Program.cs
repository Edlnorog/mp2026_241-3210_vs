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
    readonly List<WordCard> cards = new()
    {
        new("яблоко", "apple"), new("дом", "house"), new("вода", "water"),
        new("книга", "book"), new("солнце", "sun"), new("кошка", "cat"),
        new("собака", "dog"), new("друг", "friend"), new("школа", "school"),
        new("дерево", "tree"), new("еда", "food"), new("время", "time"),
        new("город", "city"), new("работа", "work"), new("семья", "family"),
        new("воздух", "air"), new("молоко", "milk"), new("хлеб", "bread"),
        new("кофе", "coffee"), new("чай", "tea"), new("день", "day"),
        new("ночь", "night"), new("утро", "morning"), new("вечер", "evening"),
        new("человек", "person"), new("ребёнок", "child"), new("мать", "mother"),
        new("отец", "father"), new("комната", "room"), new("машина", "car"),
        new("улица", "street"), new("магазин", "shop"), new("деньги", "money"),
        new("музыка", "music"), new("игра", "game"), new("вопрос", "question"),
        new("ответ", "answer"), new("большой", "big"), new("маленький", "small"),
        new("хороший", "good"), new("плохой", "bad"), new("новый", "new"),
        new("старый", "old"), new("быстрый", "fast"), new("медленный", "slow"),
        new("говорить", "speak"), new("читать", "read"), new("писать", "write"),
        new("смотреть", "look"), new("понимать", "understand")        ,new("дверь", "door"), new("окно", "window"), new("стол", "table"),
        new("стул", "chair"), new("кровать", "bed"), new("кухня", "kitchen"),
        new("ванная", "bathroom"), new("сад", "garden"), new("пол", "floor"),
        new("стена", "wall"), new("голова", "head"), new("рука", "hand"),
        new("нога", "leg"), new("глаз", "eye"), new("ухо", "ear"),
        new("рот", "mouth"), new("лицо", "face"), new("сердце", "heart"),
        new("волосы", "hair"), new("тело", "body"), new("мясо", "meat"),
        new("рыба", "fish"), new("рис", "rice"), new("яйцо", "egg"),
        new("сыр", "cheese"), new("фрукт", "fruit"), new("овощ", "vegetable"),
        new("банан", "banana"), new("апельсин", "orange"), new("сахар", "sugar"),
        new("река", "river"), new("море", "sea"), new("гора", "mountain"),
        new("лес", "forest"), new("цветок", "flower"), new("небо", "sky"),
        new("облако", "cloud"), new("дождь", "rain"), new("снег", "snow"),
        new("ветер", "wind"), new("неделя", "week"), new("месяц", "month"),
        new("год", "year"), new("час", "hour"), new("минута", "minute"),
        new("сегодня", "today"), new("завтра", "tomorrow"), new("вчера", "yesterday"),
        new("рано", "early"), new("поздно", "late"), new("мужчина", "man"),
        new("женщина", "woman"), new("мальчик", "boy"), new("девочка", "girl"),
        new("имя", "name"), new("учитель", "teacher"), new("ученик", "student"),
        new("врач", "doctor"), new("медсестра", "nurse"), new("водитель", "driver"),
        new("идти", "go"), new("приходить", "come"), new("делать", "do"),
        new("создавать", "make"), new("видеть", "see"), new("знать", "know"),
        new("хотеть", "want"), new("нуждаться", "need"), new("любить", "like"),
        new("обожать", "love"), new("есть", "eat"), new("пить", "drink"),
        new("спать", "sleep"), new("открывать", "open"), new("закрывать", "close"),
        new("помогать", "help"), new("учиться", "learn"), new("обучать", "teach"),
        new("играть", "play"), new("покупать", "buy"), new("жить", "live"),
        new("думать", "think"), new("находить", "find"), new("давать", "give"),
        new("брать", "take"), new("звонить", "call"), new("спрашивать", "ask"),
        new("слушать", "listen"), new("слышать", "hear"), new("бегать", "run"),
        new("горячий", "hot"), new("холодный", "cold"), new("тёплый", "warm"),
        new("прохладный", "cool"), new("длинный", "long"), new("короткий", "short"),
        new("красивый", "beautiful"), new("счастливый", "happy"), new("грустный", "sad"),
        new("лёгкий", "easy"), new("трудный", "difficult"), new("чистый", "clean"),
        new("грязный", "dirty"), new("молодой", "young"), new("добрый", "kind"),
        new("важный", "important"), new("безопасный", "safe"), new("сильный", "strong"),
        new("птица", "bird"), new("лошадь", "horse"), new("корова", "cow"),
        new("свинья", "pig"), new("овца", "sheep"), new("мышь", "mouse"),
        new("заяц", "rabbit"), new("утка", "duck"), new("лев", "lion"),
        new("медведь", "bear"), new("рубашка", "shirt"), new("брюки", "trousers"),
        new("платье", "dress"), new("обувь", "shoes"), new("пальто", "coat"),
        new("шапка", "hat"), new("носок", "sock"), new("юбка", "skirt"),
        new("куртка", "jacket"), new("карман", "pocket"), new("ручка", "pen"),
        new("карандаш", "pencil"), new("бумага", "paper"), new("телефон", "phone"),
        new("компьютер", "computer"), new("ключ", "key"), new("сумка", "bag"),
        new("коробка", "box"), new("часы", "clock"), new("картина", "picture"),
        new("слева", "left"), new("справа", "right"), new("вверх", "up"),
        new("вниз", "down"), new("рядом", "near"), new("далеко", "far"),
        new("внутри", "inside"), new("снаружи", "outside"), new("здесь", "here"),
        new("там", "there"), new("красный", "red"), new("синий", "blue"),
        new("зелёный", "green"), new("жёлтый", "yellow"), new("чёрный", "black"),
        new("белый", "white"), new("серый", "grey"), new("розовый", "pink"),
        new("фиолетовый", "purple"), new("один", "one"), new("два", "two"),
        new("три", "three"), new("четыре", "four"), new("пять", "five"),
        new("шесть", "six"), new("семь", "seven"), new("восемь", "eight"),
        new("девять", "nine"), new("десять", "ten")
    };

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

        cards.Add(new WordCard(russian, english));
        russianInput.Clear();
        englishInput.Clear();
        currentIndex = GetVisibleCards().Count - 1;
        showingEnglish = false;
        ShowCard();
    }
}


