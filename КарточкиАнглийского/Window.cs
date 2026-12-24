// Основное окно. У всех трёх вкладок общие словарь, категория и фильтр.
partial class FlashcardWindow
{
    readonly PaperButton cardsTab = new() { Text = "Карточки", Tab = true, BackColor = Color.White };
    readonly PaperButton spellingTab = new() { Text = "Правописание", Tab = true, BackColor = Color.White };
    readonly PaperButton listTab = new() { Text = "Список слов", Tab = true, BackColor = Color.White };
    readonly PaperButton add = new() { Text = "Добавить слово", Symbol = "\uE710", Primary = true, BackColor = Color.White };
    readonly PaperButton category = new() { MenuArrow = true };
    readonly PaperButton direction = new() { MenuArrow = true };
    readonly PaperButton groupButton = new() { MenuArrow = true };
    readonly PaperButton shuffle = new() { Symbol = "\uE8B1", AccessibleName = "Перемешать" };
    readonly PaperButton previous = new() { Symbol = "\uE72B", Round = true, AccessibleName = "Назад" };
    readonly PaperButton next = new() { Symbol = "\uE72A", Round = true, AccessibleName = "Дальше" };
    readonly PaperButton repeat = new() { Text = "Повторить", Symbol = "\uE72C" };
    readonly PaperButton know = new() { Text = "Знаю", Symbol = "\uE73E", Primary = true };
    readonly WordFace face = new();
    readonly TextBox answer = new() { BorderStyle = BorderStyle.None, Font = new Font("Segoe UI", 13),
        BackColor = Color.White, ForeColor = Paper.Ink, AccessibleName = "Ваш перевод" };
    readonly PaperButton check = new() { Text = "Проверить", Primary = true };
    readonly Label feedback = new() { AutoEllipsis = true, TextAlign = ContentAlignment.MiddleCenter,
        Font = new Font("Segoe UI", 11), UseMnemonic = false };
    readonly ToolTip hints = new();
    readonly string[] directions = { "Русский → Английский", "Английский → Русский" };

    // Создаём окно и связываем кнопки с действиями на каждой вкладке.
    void BuildWindow()
    {
        Text = "Английский язык";
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Paper.Background;
        DoubleBuffered = true;
        ResizeRedraw = true;
        float scale = DeviceDpi / 96f;
        MinimumSize = new Size((int)(776 * scale), (int)(592 * scale));
        ClientSize = new Size((int)(940 * scale), (int)(720 * scale));

        // Каждая команда добавляется в окно сразу со своим действием.
        AddButton(cardsTab, () => SelectPage(StudyPage.Cards));
        AddButton(spellingTab, () => SelectPage(StudyPage.Spelling));
        AddButton(listTab, () => SelectPage(StudyPage.Vocabulary));
        AddButton(add, NewCardDialog);
        AddButton(category, ChooseTopic);
        AddButton(direction, ChooseDirection);
        AddButton(groupButton, ChooseGroup);
        AddButton(shuffle, ShuffleCards);
        AddButton(previous, () => MoveCard(-1));
        AddButton(face, () => { if (page == StudyPage.Spelling) answer.Focus(); else FlipCard(); });
        AddButton(next, () => MoveCard(1));
        AddButton(repeat, () => RateCard(WordStatus.Review));
        AddButton(know, () => RateCard(WordStatus.Learned));
        Controls.Add(answer);
        AddButton(check, CheckAnswer);
        Controls.Add(feedback);
        BuildList();
        answer.Enter += (_, _) => Invalidate();
        answer.Leave += (_, _) => Invalidate();
        hints.SetToolTip(shuffle, "Перемешать карточки");
        hints.SetToolTip(previous, "Предыдущая карточка");
        hints.SetToolTip(next, "Следующая карточка");
        Resize += (_, _) => Arrange();
        Arrange();
        ActiveControl = face;
    }

    // Action хранит метод, который должен выполниться при нажатии.
    void AddButton(Button button, Action action)
    {
        Controls.Add(button);
        button.Click += (_, _) => action();
    }

    // При смене вкладки сохраняем выбранную тему и возвращаем карточку на лицевую сторону.
    void SelectPage(StudyPage selected)
    {
        if (page == selected) return;
        page = selected;
        Arrange();
        ShowFront();
        if (page == StudyPage.Vocabulary) search.Focus();
        if (page == StudyPage.Cards) face.Focus();
    }

    // Размеры в макете заданы для масштаба Windows 100 %.
    int PageWidth => Math.Min(940, ClientSize.Width * 96 / DeviceDpi - 64);
    int PageHeight => Math.Min(850, ClientSize.Height * 96 / DeviceDpi);
    int LeftEdge => (ClientSize.Width * 96 / DeviceDpi - PageWidth) / 2;
    int TopEdge => (ClientSize.Height * 96 / DeviceDpi - PageHeight) / 2;
    const int Side = 74;

    // Переводим координаты макета в пиксели с учётом масштаба Windows.
    void Place(Control control, int x, int y, int width, int height)
    {
        float scale = DeviceDpi / 96f;
        control.SetBounds((int)((LeftEdge + x) * scale), (int)((TopEdge + y) * scale),
            (int)(width * scale), (int)(height * scale));
    }

    void Arrange()
    {
        ArrangeHeader(PageWidth);
        cardsTab.Active = page == StudyPage.Cards;
        spellingTab.Active = page == StudyPage.Spelling;
        listTab.Active = page == StudyPage.Vocabulary;

        // Список слов занимает место карточки. Категория видна на всех вкладках.
        direction.Visible = groupButton.Visible = shuffle.Visible = !listTab.Active;
        previous.Visible = next.Visible = face.Visible = !listTab.Active;
        repeat.Visible = know.Visible = cardsTab.Active;
        answer.Visible = check.Visible = feedback.Visible = spellingTab.Active;
        face.TabStop = cardsTab.Active;
        face.Cursor = cardsTab.Active ? Cursors.Hand : Cursors.Default;
        ArrangeList(listTab.Active);
        if (!listTab.Active) ArrangeStudy(PageWidth, PageHeight);
    }

    // В узком окне сокращаем надпись на кнопке добавления слова.
    void ArrangeHeader(int w)
    {
        bool compact = w < 780;
        int center = w / 2 + (compact ? 12 : 0);
        Place(cardsTab, center - 191, 0, 105, 75);
        Place(spellingTab, center - 83, 0, 142, 75);
        Place(listTab, center + 62, 0, 122, 75);
        int addWidth = compact ? 132 : 178;
        add.Text = compact ? "Добавить" : "Добавить слово";
        Place(add, w - addWidth, 17, addWidth, 41);
        Place(category, 0, 99, 208, 43);
    }

    // Стрелки располагаем по бокам карточки, а кнопки оценки или поле ответа — под ней.
    void ArrangeStudy(int w, int h)
    {
        Place(direction, 220, 99, 225, 43);
        Place(groupButton, w - 225, 99, 170, 43);
        Place(shuffle, w - 44, 99, 44, 43);
        int cardHeight = h - 346;
        Place(face, Side, 211, w - 2 * Side, cardHeight);
        Place(previous, 0, 211 + cardHeight / 2 - 26, 48, 48);
        Place(next, w - 48, 211 + cardHeight / 2 - 26, 48, 48);
        int half = w / 2 - Side - 8;
        Place(repeat, Side, h - 116, half, 54);
        Place(know, w - Side - half, h - 116, half, 54);
        Place(answer, Side + 15, h - 103, w - 2 * Side - 201, 28);
        Place(check, w - Side - 158, h - 116, 158, 54);
        Place(feedback, Side, h - 53, w - 2 * Side, 34);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        Paper.Prepare(g, DeviceDpi / 96f);
        g.TranslateTransform(LeftEdge, TopEdge);
        int w = PageWidth, h = PageHeight;
        DrawHeader(g, w);
        if (page == StudyPage.Vocabulary)
        {
            Paper.Box(g, new RectangleF(220, 100, w - 221, 41), 8, Color.White, search.Focused ? Paper.Blue : Paper.Line);
            Paper.Icon(g, "\uE721", 242, 120, 16, Paper.Muted);
            return;
        }

        DrawProgress(g, w);
        if (page == StudyPage.Spelling)
        {
            Paper.Box(g, new RectangleF(Side + 1, h - 115, w - 2 * Side - 172, 52), 9,
                Color.White, answer.Focused ? Paper.Blue : Paper.Line, 1.5f);
        }
        else
            Paper.Write(g, "←  →   Листать                 Пробел   Перевернуть", new RectangleF(0, h - 50, w, 30), 14, Paper.Muted);
    }

    void DrawHeader(Graphics g, int w)
    {
        using var line = new Pen(Paper.Line);
        g.FillRectangle(Brushes.White, -LeftEdge, -TopEdge, w + 2 * LeftEdge + 1, 74 + TopEdge);
        g.DrawLine(line, -LeftEdge, 74, w + LeftEdge, 74);
        Paper.Box(g, new RectangleF(0, 21, 33, 33), 9, Paper.Blue);
        Paper.Write(g, "Aa", new RectangleF(0, 19, 33, 35), 16, Color.White, true);
        Paper.Write(g, "Английский", new RectangleF(41, 12, 125, 48), 19, Paper.Ink, true, StringAlignment.Near);
    }

    // Номер задания учитывает фильтр, полоска показывает прогресс во всей категории.
    void DrawProgress(Graphics g, int w)
    {
        string unit = page == StudyPage.Cards ? "Карточка" : "Слово";
        string count = available == 0 ? "Нет слов" : $"{unit} {currentIndex + 1} из {available}";
        Paper.Write(g, count, new RectangleF(0, 153, w / 2, 26), 14, Paper.Muted, align: StringAlignment.Near);
        Paper.Write(g, $"Выучено {learned} из {total}", new RectangleF(w / 2, 153, w / 2, 26), 14, Paper.Muted, align: StringAlignment.Far);
        Paper.Box(g, new RectangleF(0, 185, w, 5), 3, Color.FromArgb(224, 230, 241));
        if (learned > 0) Paper.Box(g, new RectangleF(0, 185, Math.Max(5, w * learned / (float)total), 5), 3, Paper.Blue);
    }

    // Стрелки и пробел в текстовых полях работают как при обычном наборе текста.
    protected override bool ProcessCmdKey(ref Message msg, Keys key)
    {
        if (page == StudyPage.Spelling && key == Keys.Enter && (answer.Focused || check.Focused))
        {
            CheckAnswer();
            return true;
        }
        if (page == StudyPage.Cards)
        {
            if (key == Keys.Left) { MoveCard(-1); return true; }
            if (key == Keys.Right) { MoveCard(1); return true; }
            if (key == Keys.Space) { FlipCard(); return true; }
        }
        return base.ProcessCmdKey(ref msg, key);
    }

    // Берём все темы из словаря без повторов и сортируем по алфавиту.
    IEnumerable<string> Topics() => cards.Select(c => c.Category).Distinct().OrderBy(t => t);

    // Меню возвращает номер пункта. Так не приходится искать статус по тексту кнопки.
    void ShowChoices(Button source, IEnumerable<string> choices, Action<int> select)
    {
        var menu = new ContextMenuStrip { Font = new Font("Segoe UI", 10), AutoSize = true };
        foreach (string text in choices)
        {
            var item = new ToolStripMenuItem(text) { Checked = text == source.Text, Padding = new Padding(6, 5, 6, 5) };
            item.Click += (_, _) => select(menu.Items.IndexOf(item));
            menu.Items.Add(item);
        }
        menu.Closed += (_, _) => BeginInvoke(new Action(menu.Dispose));
        menu.Show(source, 0, source.Height + 3);
    }

    // Новую тему начинаем с первого слова, которое подходит под текущий фильтр.
    void ChooseTopic()
    {
        string[] topics = Topics().Prepend(All).ToArray();
        ShowChoices(category, topics, index =>
        {
            if (topics[index] == topic) return;
            topic = topics[index];
            currentIndex = 0;
            ShowFront();
        });
    }

    // При смене направления оставляем то же слово и меняем язык вопроса.
    void ChooseDirection()
    {
        ShowChoices(direction, directions, index =>
        {
            englishFirst = index == 1;
            ShowFront();
        });
    }

    // Редактируем новую пару отдельно, чтобы поля ввода не занимали место во время занятий.
    void NewCardDialog()
    {
        using var dialog = new Form
        {
            Text = "Новое слово", StartPosition = FormStartPosition.CenterParent,
            Font = new Font("Segoe UI", 11), FormBorderStyle = FormBorderStyle.FixedDialog,
            BackColor = Paper.Background, ForeColor = Paper.Ink, ShowInTaskbar = false,
            MinimizeBox = false, MaximizeBox = false, AutoScaleMode = AutoScaleMode.Dpi,
            AutoScaleDimensions = new SizeF(96, 96), ClientSize = new Size(420, 395)
        };
        var russian = new TextBox { PlaceholderText = "Например, яблоко" };
        var english = new TextBox { PlaceholderText = "Например, apple" };
        var group = new ComboBox();
        group.Items.AddRange(Topics().Prepend(Unsorted).Distinct().ToArray());
        group.Text = topic == All ? Unsorted : topic;

        void Field(string caption, Control input, int y)
        {
            dialog.Controls.Add(new Label { Text = caption, AutoSize = true, Left = 25, Top = y });
            input.SetBounds(28, y + 28, 364, 30);
            dialog.Controls.Add(input);
        }
        dialog.Controls.Add(new Label { Text = "Добавить слово", Font = new Font("Segoe UI", 17, FontStyle.Bold),
            Left = 23, Top = 18, AutoSize = true });
        Field("По-русски", russian, 72);
        Field("По-английски", english, 149);
        Field("Категория · можно ввести свою", group, 226);

        var cancel = new PaperButton { Text = "Отмена", DialogResult = DialogResult.Cancel };
        var save = new PaperButton { Text = "Добавить", Primary = true };
        cancel.SetBounds(28, 323, 150, 44);
        save.SetBounds(190, 322, 202, 48);
        save.Click += (_, _) =>
        {
            if (AddCard(russian.Text.Trim(), english.Text.Trim(), group.Text.Trim()))
                dialog.DialogResult = DialogResult.OK;
        };
        dialog.Controls.AddRange(new Control[] { cancel, save });
        dialog.AcceptButton = save;
        dialog.CancelButton = cancel;
        dialog.ShowDialog(this);
    }
}
