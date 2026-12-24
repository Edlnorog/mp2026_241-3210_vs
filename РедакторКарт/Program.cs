using System.Drawing;
using System.Windows.Forms;

// Точка входа в редактор.
static class Program
{
    // Системным окнам выбора и сохранения файлов нужен поток в режиме STA.
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MapEditor());
    }
}

// MapEditor — главное окно редактора. Слово partial позволяет разделить один класс между файлами.
// Здесь создаём окно, обрабатываем щелчки и меняем размеры карты.
partial class MapEditor : Form
{
    // Ограничиваем стороны карты, чтобы изображение помещалось в памяти.
    const int MaxSide = 128;
    const int TileSize = 32;
    // Эти же номера задают порядок кнопок в палитре и обозначают тайлы в файле карты.
    const int Sea = 0, Sand = 1, Grass = 2, Soil = 3, Forest = 4, Stone = 5, DenseForest = 6, Snow = 7, Swamp = 8, Lava = 9;

    // Первый индекс — столбец, второй — строка. Верхняя левая клетка — map[0, 0].
    int[,] map = new int[64, 40];
    // Храним случайное число каждой клетки отдельно, чтобы рисунок не менялся при перерисовке.
    int[,] details = new int[MaxSide, MaxSide];
    int MapWidth => map.GetLength(0);
    int MapHeight => map.GetLength(1);

    readonly CheckBox grid = new() { Text = "Сетка", AutoSize = true, Margin = new Padding(15, 8, 0, 0) };
    readonly string[] names = { "Вода", "Песок", "Трава", "Земля", "Лес", "Камень", "Густой лес", "Снег", "Болото", "Лава" };
    readonly Random random = new Random();
    int selected = Grass;
    readonly BufferedPanel canvas = new() { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.FromArgb(35, 38, 40) };
    readonly NumericUpDown widthBox = new() { Minimum = 1, Maximum = MaxSide, Width = 64 };
    readonly NumericUpDown heightBox = new() { Minimum = 1, Maximum = MaxSide, Width = 64 };

    // Создаём окно, загружаем текстуры и размещаем элементы управления.
    public MapEditor()
    {
        ClientSize = new Size(1100, 720);
        MinimumSize = new Size(800, 550);
        LoadPatterns();

        BuildWindow();
        PrepareCanvas();
        GenerateMap();
    }

    // Две верхние строки подстраиваются под кнопки. Остальное место занимает карта.
    void BuildWindow()
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(layout);

        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(6, 4, 0, 0) };
        AddButton(toolbar, "Сохранить…", () => SaveMap());
        AddButton(toolbar, "Загрузить…", () => LoadMap());
        AddButton(toolbar, "Импорт CSV…", () => LoadMap(import: true));
        AddButton(toolbar, "Экспорт…", () => SaveMap(export: true));
        AddButton(toolbar, "Сгенерировать карту", () => { if (CanReplaceMap()) GenerateMap(); });
        grid.CheckedChanged += (_, _) => canvas.Invalidate();
        toolbar.Controls.Add(grid);
        layout.Controls.Add(toolbar, 0, 0);

        // Применяем обе величины одновременно, когда пользователь закончил ввод.
        var sizes = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(6, 0, 0, 4) };
        sizes.Controls.Add(new Label { Text = "Ширина", AutoSize = true, Anchor = AnchorStyles.Left });
        sizes.Controls.Add(widthBox);
        sizes.Controls.Add(new Label { Text = "Высота", AutoSize = true, Anchor = AnchorStyles.Left });
        sizes.Controls.Add(heightBox);
        AddButton(sizes, "Изменить размер", () => ResizeMap((int)widthBox.Value, (int)heightBox.Value));
        AddZoom(sizes);
        layout.Controls.Add(sizes, 0, 1);

        // Слева располагаем палитру, справа — карту с прокруткой.
        var split = new SplitContainer { Dock = DockStyle.Fill, FixedPanel = FixedPanel.Panel1 };
        layout.Controls.Add(split, 0, 2);
        split.SplitterDistance = 180;
        split.Panel1.BackColor = Color.FromArgb(238, 236, 224);
        split.Panel1.Controls.Add(CreatePalette());
        split.Panel2.Controls.Add(canvas);
        canvas.Cursor = Cursors.Cross;
        canvas.Paint += (_, e) => DrawMap(e.Graphics);
        canvas.MouseDown += (_, e) => { if (e.Button == MouseButtons.Left) PaintTile(e.X, e.Y, click: true); };
        canvas.MouseMove += (_, e) => { if (e.Button == MouseButtons.Left) PaintTile(e.X, e.Y); };
        FormClosing += (_, e) => e.Cancel = !CanReplaceMap();
    }

    // Action — действие, которое нужно выполнить при нажатии на кнопку.
    static void AddButton(FlowLayoutPanel panel, string text, Action action)
    {
        var button = new Button { Text = text, AutoSize = true };
        button.Click += (_, _) => action();
        panel.Controls.Add(button);
    }

    // В палитре каждой текстуре соответствует одна кнопка с миниатюрой.
    FlowLayoutPanel CreatePalette()
    {
        var palette = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown,
            Padding = new Padding(8), AutoScroll = true, WrapContents = false
        };

        for (int i = 0; i < names.Length; i++)
        {
            // Для каждой кнопки запоминаем свой номер, поскольку щелчок произойдёт уже после цикла.
            int tile = i;
            var button = new RadioButton
            {
                Appearance = Appearance.Button, Text = "  " + names[i], Checked = tile == selected,
                Width = 150, Height = 42, Image = IconFor(tile), ImageAlign = ContentAlignment.MiddleLeft,
                TextAlign = ContentAlignment.MiddleLeft, TextImageRelation = TextImageRelation.ImageBeforeText
            };
            button.CheckedChanged += (_, _) => { if (button.Checked) selected = tile; };
            button.Disposed += (_, _) => button.Image?.Dispose();
            palette.Controls.Add(button);
        }

        return palette;
    }

    // При изменении размера сохраняем верхний левый угол, новые клетки заполняем травой.
    void ResizeMap(int width, int height)
    {
        if (width == MapWidth && height == MapHeight) return;
        if (width < MapWidth || height < MapHeight)
        {
            var answer = MessageBox.Show(this, "Клетки за пределами нового размера будут удалены. Продолжить?",
                "Уменьшение карты", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (answer != DialogResult.Yes)
            {
                widthBox.Value = MapWidth;
                heightBox.Value = MapHeight;
                return;
            }
        }

        var resized = new int[width, height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                resized[x, y] = x < MapWidth && y < MapHeight ? map[x, y] : Grass;

        map = resized;
        PrepareCanvas();
        ShowMap(fileName, changed: true);
    }

    // После генерации, загрузки или изменения размера нужно обновить всю карту.
    void ShowMap(string? path, bool changed)
    {
        SetMapTitle(path, changed);
        Render(new Rectangle(Point.Empty, picture.Size));
    }

    // Переводим координаты мыши в номер клетки и меняем её покрытие.
    void PaintTile(int px, int py, bool click = false)
    {
        // Прокрутка сдвигает карту, а масштаб меняет размер клетки на экране.
        px -= canvas.AutoScrollPosition.X;
        py -= canvas.AutoScrollPosition.Y;
        if (px < 0 || py < 0 || px >= ScreenMap.Width || py >= ScreenMap.Height) return;
        int x = px / ScreenTile, y = py / ScreenTile;
        bool same = map[x, y] == selected;
        // Повторный щелчок меняет рисунок. При движении мыши оставляем его на месте.
        bool decorated = HasDetails(selected);
        if (same && (!click || !decorated)) return;
        if (decorated)
        {
            int oldVariant = Variant(details[x, y]);
            do details[x, y] = NewDetail(selected);
            while (same && Variant(details[x, y]) == oldVariant);
        }
        map[x, y] = selected;
        if (!edited) SetMapTitle(fileName, true);
        // Кромка меняется и у восьми соседей, включая углы.
        Render(new Rectangle((x - 1) * TileSize, (y - 1) * TileSize, 3 * TileSize, 3 * TileSize));
    }

    // Освобождаем изображения при закрытии редактора.
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            atlas.Dispose();
            trees.Dispose();
            picture?.Dispose();
            gridPen.Dispose();
        }
        base.Dispose(disposing);
    }
}

// BufferedPanel — панель, на которой отображается карта. Сначала кадр собирается в памяти.
// Двойная буферизация уменьшает мерцание при рисовании.
class BufferedPanel : Panel
{
    // Обычное колёсико прокручивает карту. С зажатым Ctrl оно меняет масштаб.
    public event MouseEventHandler? ZoomWheel;
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        if ((ModifierKeys & Keys.Control) == 0)
        {
            base.OnMouseWheel(e);
            return;
        }
        if (e is HandledMouseEventArgs wheel) wheel.Handled = true;
        ZoomWheel?.Invoke(this, e);
    }

    public BufferedPanel()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
    }
}
