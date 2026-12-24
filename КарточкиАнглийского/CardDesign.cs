using System.Drawing.Drawing2D;
using System.Drawing.Text;

// Общие цвета и небольшие функции рисования. Все размеры заданы для масштаба Windows 100 %.
static class Paper
{
    public static readonly Color Ink = Color.FromArgb(26, 36, 54);
    public static readonly Color Muted = Color.FromArgb(96, 110, 132);
    public static readonly Color Line = Color.FromArgb(219, 225, 235);
    public static readonly Color Background = Color.FromArgb(246, 248, 252);
    public static readonly Color Blue = Color.FromArgb(44, 90, 211);
    public static readonly Color Tint = Color.FromArgb(234, 240, 255);
    public static readonly Color Green = Color.FromArgb(21, 124, 92);
    public static readonly Color Mint = Color.FromArgb(231, 248, 239);
    public static readonly Color Amber = Color.FromArgb(160, 94, 19);
    public static readonly Color Red = Color.FromArgb(184, 57, 57);

    public static void Prepare(Graphics g, float scale)
    {
        g.ScaleTransform(scale, scale);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
    }

    // Скруглённый прямоугольник для карточки, кнопок и полосы прогресса.
    public static void Box(Graphics g, RectangleF r, float radius, Color fill, Color border = default, float width = 1)
    {
        float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        if (d <= 0) return;
        using var path = new GraphicsPath();
        path.AddArc(r.Left, r.Top, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Top, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        using var brush = new SolidBrush(fill);
        g.FillPath(brush, path);
        if (border.IsEmpty) return;
        using var pen = new Pen(border, width);
        g.DrawPath(pen, path);
    }

    // Общая функция для надписей. Если строка не помещается, в конце появится многоточие.
    public static void Write(Graphics g, string text, RectangleF rect, float size, Color color,
        bool bold = false, StringAlignment align = StringAlignment.Center, string family = "Segoe UI")
    {
        using var font = new Font(family, size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
        using var brush = new SolidBrush(color);
        using var format = new StringFormat
        {
            Alignment = align, LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap
        };
        g.DrawString(text, font, brush, rect, format);
    }

    // Значки системного шрифта Windows остаются чёткими и при увеличенном масштабе.
    public static void Icon(Graphics g, string symbol, float x, float y, float size, Color color)
    {
        Write(g, symbol, new RectangleF(x - size, y - size, size * 2, size * 2), size, color, family: "Segoe MDL2 Assets");
    }
}

// Обычная кнопка Windows Forms со своей отрисовкой. Нажатия, фокус и Tab работают как обычно.
class PaperButton : Button
{
    public string Symbol = "";
    public bool Primary, MenuArrow, Tab, Active, Round;
    protected bool Hover;

    public PaperButton()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        BackColor = Paper.Background;
        Cursor = Cursors.Hand;
        SetStyle(ControlStyles.UserPaint | ControlStyles.Opaque | ControlStyles.ResizeRedraw |
                 ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        UseVisualStyleBackColor = false;
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); Hover = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); Hover = false; Invalidate(); }

    // У всех кнопок и у карточки общий первый шаг. Очищаем и углы за скруглённой рамкой,
    // иначе в них могут остаться фрагменты предыдущего кадра из буфера Windows.
    protected sealed override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        float scale = DeviceDpi / 96f;
        Paper.Prepare(g, scale);
        DrawContent(g, Width / scale, Height / scale);
    }

    protected virtual void DrawContent(Graphics g, float w, float h)
    {
        bool highlight = Enabled && (Hover || (Focused && ShowFocusCues));
        if (Tab)
        {
            DrawTab(g, w, h, highlight);
            return;
        }

        Color ink = Enabled ? Paper.Ink : Paper.Muted;
        Color fill = Active || highlight ? Paper.Tint : Color.White;
        Color border = Active || highlight ? Paper.Blue : Paper.Line;
        if (Active) ink = Paper.Blue;
        if (Primary && Enabled)
        {
            fill = border = highlight ? Color.FromArgb(32, 70, 180) : Paper.Blue;
            ink = Color.White;
        }
        Paper.Box(g, new RectangleF(1, 1, w - 2, h - 2), Round ? h / 2 : 9, fill, border, 1.2f);
        DrawCaption(g, w, h, ink);
    }

    // Вкладка обозначается линией под названием.
    void DrawTab(Graphics g, float w, float h, bool highlight)
    {
        using var divider = new Pen(Paper.Line);
        g.DrawLine(divider, 0, h - 1, w, h - 1);
        Paper.Write(g, Text, new RectangleF(0, 0, w, h - 2), 15,
            Active || highlight ? Paper.Blue : Paper.Muted, Active);
        if (Active || (Focused && ShowFocusCues))
            Paper.Box(g, new RectangleF(10, h - 3, w - 20, 3), 1.5f, Active ? Paper.Blue : Paper.Line);
    }

    // На кнопке может быть один значок, выпадающее меню или подпись со значком.
    void DrawCaption(Graphics g, float w, float h, Color ink)
    {
        if (Text == "")
        {
            Paper.Icon(g, Symbol, w / 2, h / 2, Round ? 19 : 17, ink);
            return;
        }
        if (MenuArrow)
        {
            Paper.Write(g, Text, new RectangleF(12, 0, w - 44, h), 14, ink, align: StringAlignment.Near);
            Paper.Icon(g, "\uE70D", w - 19, h / 2, 12, Paper.Muted);
            return;
        }

        float size = h >= 50 ? 17 : 14;
        using var font = new Font("Segoe UI", size, FontStyle.Bold, GraphicsUnit.Pixel);
        float textWidth = g.MeasureString(Text, font).Width;
        float gap = Symbol == "" ? 0 : 25;
        if (gap > 0) Paper.Icon(g, Symbol, w / 2 - textWidth / 2 - 5, h / 2, size, ink);
        Paper.Write(g, Text, new RectangleF(gap, 0, w - gap, h), size, ink, true);
    }
}

// На обеих сторонах остаются видны язык, категория и текущая отметка.
class WordFace : PaperButton
{
    public WordCard? Card;
    public bool English, Back, Spelling;
    public int Pulse;

    protected override void DrawContent(Graphics g, float w, float h)
    {
        // Выученную карточку выделяем зелёной рамкой и светлым фоном с обеих сторон.
        bool learned = Card?.Status == WordStatus.Learned;
        var body = new RectangleF(2, 2, w - 4, h - 8);
        Paper.Box(g, new RectangleF(3, 6, w - 6, h - 7), 16, Color.FromArgb(232, 236, 244));
        Color border = learned ? Paper.Green : Paper.Line;
        if (Focused && ShowFocusCues) border = Paper.Blue;
        Paper.Box(g, body, 16, learned ? Color.FromArgb(245, 253, 249) : Color.White, border, learned ? 2 : 1);
        if (Pulse > 0) Paper.Box(g, body, 16, Color.FromArgb(Pulse * 5, Paper.Blue));

        DrawWord(g, w, h);
        if (Card == null) return;
        DrawInfo(g, w, Card);
        DrawHint(g, w, h);
    }

    // Наверху видны язык, тема и отметка слова.
    void DrawInfo(Graphics g, float w, WordCard card)
    {
        var badge = new RectangleF(23, 19, 41, 26);
        Paper.Box(g, badge, 6, Paper.Tint);
        Paper.Write(g, English ? "EN" : "RU", badge, 13, Paper.Blue, true);
        Paper.Write(g, card.Category, new RectangleF(73, 16, w - 240, 32), 14, Paper.Muted, align: StringAlignment.Near);
        if (card.Status == WordStatus.Learned)
        {
            var mark = new RectangleF(w - 148, 16, 125, 33);
            Paper.Box(g, mark, 17, Paper.Green);
            Paper.Icon(g, "\uE73E", mark.Left + 22, 33, 16, Color.White);
            Paper.Write(g, "Выучено", new RectangleF(mark.Left + 31, 16, 82, 32), 15, Color.White, true);
        }
        else if (card.Status == WordStatus.Review)
            Paper.Write(g, "На повтор", new RectangleF(w - 129, 16, 105, 32), 14, Paper.Amber, true, StringAlignment.Far);
    }

    void DrawWord(Graphics g, float w, float h)
    {
        // Размер шрифта зависит только от места и длины слова, а не от кадра анимации.
        var word = new RectangleF(30, 45, w - 60, h - 111);
        float size = Math.Clamp(h * .18f, 35, 57);
        while (size > 15)
        {
            using var font = new Font("Segoe UI", size, FontStyle.Bold, GraphicsUnit.Pixel);
            if (g.MeasureString(Text, font).Width <= word.Width) break;
            size -= 2;
        }
        Paper.Write(g, Text, word, size, Paper.Ink, true);
    }

    // В правописании подсказываем язык ответа, в карточках предлагаем переворот.
    void DrawHint(Graphics g, float w, float h)
    {
        if (Spelling)
        {
            Paper.Write(g, English ? "Напишите перевод на русском" : "Напишите перевод на английском",
                new RectangleF(0, h - 58, w, 30), 15, Paper.Muted);
            return;
        }

        var prompt = new RectangleF(w / 2 - 104, h - 70, 208, 39);
        Paper.Box(g, prompt, 9, Hover ? Color.FromArgb(219, 230, 255) : Paper.Tint);
        Paper.Icon(g, "\uE8AB", prompt.Left + 26, prompt.Top + 20, 16, Paper.Blue);
        prompt.X += 11;
        Paper.Write(g, Back ? "Вернуть слово" : "Показать перевод", prompt, 15, Paper.Blue, true);
    }
}
