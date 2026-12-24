// Фильтр общий для списка и тренировки. Например, можно выбрать «На повтор» и перейти к правописанию.
partial class FlashcardWindow
{
    readonly WordStatus?[] groups = { null, WordStatus.Learned, WordStatus.New, WordStatus.Review };
    readonly PaperButton[] groupTabs = { new(), new(), new(), new() };
    readonly TextBox search = new()
    {
        PlaceholderText = "Поиск по слову или переводу", BorderStyle = BorderStyle.None,
        Font = new Font("Segoe UI", 11), ForeColor = Paper.Ink, AccessibleName = "Поиск по словарю"
    };
    readonly DataGridView table = new();
    readonly Label emptyList = new() { Text = "Нет подходящих слов", ForeColor = Paper.Muted,
        Font = new Font("Segoe UI", 12), TextAlign = ContentAlignment.MiddleCenter };

    static string GroupName(WordStatus? status) => status switch
    {
        WordStatus.Learned => "Выучены",
        WordStatus.New => "Не выучены",
        WordStatus.Review => "На повтор",
        _ => "Все слова"
    };

    // После смены группы начинаем с первого подходящего слова.
    void SelectGroup(WordStatus? status)
    {
        filter = status;
        currentIndex = 0;
        ShowFront();
    }

    void ChooseGroup()
    {
        ShowChoices(groupButton, groups.Select(GroupName), index => SelectGroup(groups[index]));
    }

    // Для каждой группы создаём кнопку. При вводе текста обновляем результаты поиска.
    void BuildList()
    {
        Controls.AddRange(new Control[] { search, table, emptyList });
        search.TextChanged += (_, _) => UpdateList();
        search.Enter += (_, _) => Invalidate();
        search.Leave += (_, _) => Invalidate();
        for (int i = 0; i < groups.Length; i++)
        {
            var status = groups[i];
            AddButton(groupTabs[i], () => SelectGroup(status));
        }

        ConfigureTable();
    }

    // Таблица служит для просмотра. Слова и оценки меняются в режимах занятий.
    void ConfigureTable()
    {
        float scale = DeviceDpi / 96f;
        table.ReadOnly = true;
        table.AllowUserToAddRows = table.AllowUserToDeleteRows = table.AllowUserToResizeRows = false;
        table.MultiSelect = table.RowHeadersVisible = table.EnableHeadersVisualStyles = false;
        table.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        table.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        table.BorderStyle = BorderStyle.None;
        table.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        table.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        table.BackgroundColor = Color.White;
        table.GridColor = Paper.Line;
        table.RowTemplate.Height = (int)(42 * scale);
        table.ColumnHeadersHeight = (int)(39 * scale);
        table.DefaultCellStyle = new DataGridViewCellStyle
        {
            Font = new Font("Segoe UI", 11), ForeColor = Paper.Ink, BackColor = Color.White,
            SelectionBackColor = Paper.Tint, SelectionForeColor = Paper.Ink, Padding = new Padding(12, 0, 0, 0)
        };
        table.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle(table.DefaultCellStyle)
        {
            Font = new Font("Segoe UI", 10, FontStyle.Bold), ForeColor = Paper.Muted,
            BackColor = Color.FromArgb(234, 239, 247)
        };
        table.Columns.Add("ru", "Русский");
        table.Columns.Add("en", "Английский");
        table.Columns.Add("topic", "Категория");
        table.Columns.Add("status", "Статус");
        table.Columns[2].FillWeight = 122;
        table.Columns[3].FillWeight = 86;
    }

    // Делим ширину окна поровну между кнопками фильтров.
    void ArrangeList(bool visible)
    {
        search.Visible = table.Visible = visible;
        emptyList.Visible = visible && table.Rows.Count == 0;
        int cell = (PageWidth + 12) / groups.Length;
        for (int i = 0; i < groups.Length; i++)
        {
            groupTabs[i].Visible = visible;
            Place(groupTabs[i], i * cell, 158, cell - 12, 40);
        }
        Place(search, 260, 110, PageWidth - 277, 24);
        Place(table, 0, 217, PageWidth, PageHeight - 246);
        Place(emptyList, 0, 268, PageWidth, 70);
    }

    // Считаем слова для всех групп до применения фильтра по статусу.
    void UpdateList()
    {
        if (page != StudyPage.Vocabulary) return;
        // Ищем введённый фрагмент сразу в русском и английском словах.
        string query = search.Text.Trim();
        var results = cards.Where(c => InTopic(c) &&
            (c.Russian.Contains(query, StringComparison.OrdinalIgnoreCase) ||
             c.English.Contains(query, StringComparison.OrdinalIgnoreCase))).ToList();

        for (int i = 0; i < groups.Length; i++)
        {
            var status = groups[i];
            int count = results.Count(c => status == null || c.Status == status);
            groupTabs[i].Text = $"{GroupName(status)}  ·  {count}";
            groupTabs[i].Active = status == filter;
            groupTabs[i].Invalidate();
        }

        table.Rows.Clear();
        foreach (var card in results.Where(InGroup).OrderBy(c => c.Russian))
            AddRow(card);

        table.ClearSelection();
        emptyList.Visible = table.Rows.Count == 0;
        if (emptyList.Visible) emptyList.BringToFront();
    }

    // У каждой отметки есть текст и цвет. Выученное слово выделяем ещё и галочкой.
    void AddRow(WordCard card)
    {
        int row = table.Rows.Add(card.Russian, card.English, card.Category);
        var cell = table.Rows[row].Cells[3];
        if (card.Status == WordStatus.Learned)
        {
            cell.Value = "✓  Выучено";
            cell.Style.Font = table.ColumnHeadersDefaultCellStyle.Font;
            cell.Style.BackColor = cell.Style.SelectionBackColor = Paper.Mint;
            cell.Style.ForeColor = cell.Style.SelectionForeColor = Paper.Green;
        }
        else
        {
            bool repeat = card.Status == WordStatus.Review;
            cell.Value = repeat ? "На повтор" : "Не выучено";
            cell.Style.ForeColor = repeat ? Paper.Amber : Paper.Muted;
        }
    }
}
