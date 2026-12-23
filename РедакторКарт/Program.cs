using System.Drawing;
using System.Windows.Forms;

// Точка входа. Настраиваем Windows Forms и открываем редактор.
ApplicationConfiguration.Initialize();
Application.Run(new MapEditor());

// MapEditor — главное окно редактора. Слово partial позволяет разделить один класс между файлами.
// Здесь находятся окно и генерация карты, в Terrain.cs — отрисовка, в MapFiles.cs — работа с файлами.
partial class MapEditor : Form
{
    // Размеры карты в клетках и размер одной клетки в пикселях.
    const int MapWidth = 64;
    const int MapHeight = 40;
    const int TileSize = 32;
    // Эти же номера задают порядок кнопок в палитре и обозначают тайлы в файле карты.
    const int Sea = 0, Sand = 1, Grass = 2, Soil = 3, Forest = 4, Stone = 5, DenseForest = 6, Snow = 7, Swamp = 8, Lava = 9;

    // В каждой клетке храним номер покрытия из палитры.
    readonly int[,] map = new int[MapWidth, MapHeight];
    readonly CheckBox grid = new() { Text = "Сетка", AutoSize = true, Margin = new Padding(15, 8, 0, 0) };
    readonly string[] names = { "Вода", "Песок", "Трава", "Земля", "Лес", "Камень", "Густой лес", "Снег", "Болото", "Лава" };
    readonly Random random = new Random();
    int selected = Grass;
    readonly BufferedPanel canvas = new();

    // Создаём окно, загружаем текстуры и размещаем элементы управления.
    public MapEditor()
    {
        ClientSize = new Size(1100, 720);
        MinimumSize = new Size(800, 550);
        LoadPatterns();

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(layout);

        // Верхняя панель управляет генерацией, файлами карты и сеткой.
        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(6, 5, 0, 0) };
        var generate = new Button { Text = "Сгенерировать карту", AutoSize = true };
        var save = new Button { Text = "Сохранить…", AutoSize = true };
        var open = new Button { Text = "Загрузить…", AutoSize = true };
        // Обработчики связывают кнопки с методами, которые выполнятся при нажатии.
        generate.Click += (_, _) => { if (CanReplaceMap()) GenerateMap(); };
        save.Click += (_, _) => SaveMap();
        open.Click += (_, _) => LoadMap();
        FormClosing += (_, e) => { if (!CanReplaceMap()) e.Cancel = true; };
        toolbar.Controls.AddRange(new Control[] { generate, save, open });
        grid.CheckedChanged += (_, _) => canvas.Invalidate();
        toolbar.Controls.Add(grid);
        layout.Controls.Add(toolbar, 0, 0);

        // Слева располагаем палитру, справа — карту с прокруткой.
        var split = new SplitContainer { Dock = DockStyle.Fill, FixedPanel = FixedPanel.Panel1 };
        layout.Controls.Add(split, 0, 1);
        split.SplitterDistance = 180;
        split.Panel1.BackColor = Color.FromArgb(238, 236, 224);
        var palette = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(8), AutoScroll = true, WrapContents = false };
        split.Panel1.Controls.Add(palette);

        // Каждая кнопка выбирает свой тип тайла для кисти.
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

        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.FromArgb(35, 38, 40) };
        split.Panel2.Controls.Add(scroll);
        canvas.Size = new Size(W, H);
        canvas.Cursor = Cursors.Cross;
        scroll.Controls.Add(canvas);
        scroll.AutoScrollMinSize = canvas.Size;

        canvas.Paint += (_, e) =>
        {
            // Карта уже нарисована в памяти. Сетка накладывается сверху по желанию.
            e.Graphics.DrawImageUnscaled(picture, 0, 0);
            if (!grid.Checked) return;
            for (int x = 0; x < W; x += TileSize)
                e.Graphics.DrawLine(PensGrid, x, 0, x, H);
            for (int y = 0; y < H; y += TileSize)
                e.Graphics.DrawLine(PensGrid, 0, y, W, y);
        };
        // Рисуем щелчком или движением мыши с зажатой левой кнопкой.
        canvas.MouseDown += (_, e) => { if (e.Button == MouseButtons.Left) PaintTile(e.X, e.Y); };
        canvas.MouseMove += (_, e) => { if (e.Button == MouseButtons.Left) PaintTile(e.X, e.Y); };

        GenerateMap();
    }

    static readonly Pen PensGrid = new Pen(Color.FromArgb(55, 20, 35, 38));

    // Переводим координаты мыши в номер клетки и меняем её покрытие.
    void PaintTile(int px, int py)
    {
        if (px < 0 || py < 0 || px >= W || py >= H) return;
        // Например, при ширине тайла 32 пикселя точки от 32 до 63 попадают во второй столбец.
        int x = px / TileSize, y = py / TileSize;
        if (map[x, y] == selected) return;
        map[x, y] = selected;
        if (!edited) SetMapTitle(fileName, true);
        // Кромка меняется и у восьми соседей, включая углы.
        Render(new Rectangle((x - 1) * TileSize, (y - 1) * TileSize, 3 * TileSize, 3 * TileSize));
    }

    // Создаём случайные высоты, по которым определим сушу и воду.
    void GenerateMap()
    {
        var height = new double[MapWidth, MapHeight];
        for (int y = 0; y < MapHeight; y++)
            for (int x = 0; x < MapWidth; x++)
                height[x, y] = random.NextDouble();

        // Сглаживание случайного шума собирает клетки в большие участки суши.
        for (int pass = 0; pass < 9; pass++)
        {
            // Пишем результат в отдельную таблицу, чтобы все клетки брали высоты из одного прохода.
            var smooth = new double[MapWidth, MapHeight];
            for (int y = 0; y < MapHeight; y++)
                for (int x = 0; x < MapWidth; x++)
                {
                    double sum = 0;
                    int count = 0;
                    for (int oy = -1; oy <= 1; oy++)
                        for (int ox = -1; ox <= 1; ox++)
                        {
                            int nx = x + ox, ny = y + oy;
                            if (nx >= 0 && nx < MapWidth && ny >= 0 && ny < MapHeight)
                            { sum += height[nx, ny]; count++; }
                        }
                    smooth[x, y] = sum / count;
                }
            height = smooth;
        }

        // Чем выше порог 0.49, тем меньше клеток окажется на суше.
        for (int y = 0; y < MapHeight; y++)
            for (int x = 0; x < MapWidth; x++)
                map[x, y] = height[x, y] > 0.49 ? Grass : Sea;

        // Узкий берег рисуется автоматически. Широкие пляжи добавляем только местами.
        AddPatches(Sand, 4, true);
        AddPatches(Forest, 12);
        AddPatches(Soil, 3);
        AddPatches(Stone, 3);
        AddPatches(DenseForest, 3);
        AddPatches(Snow, 3);
        AddPatches(Swamp, 3);
        AddPatches(Lava, 2);
        SetMapTitle(null, false);
        Render(new Rectangle(0, 0, W, H));
    }

    // Размещает несколько овальных пятен выбранной текстуры только на траве.
    void AddPatches(int tile, int patchCount, bool beach = false)
    {
        for (int i = 0; i < patchCount; i++)
        {
            int centerX = -1, centerY = -1;
            for (int attempt = 0; attempt < 200; attempt++)
            {
                int x = random.Next(MapWidth), y = random.Next(MapHeight);
                // Для пляжа выбираем центр рядом с водой. Для остальных участков подходит любая трава.
                bool coast = Tile(x - 1, y) == Sea || Tile(x + 1, y) == Sea ||
                             Tile(x, y - 1) == Sea || Tile(x, y + 1) == Sea;
                if (map[x, y] == Grass && (!beach || coast))
                {
                    centerX = x;
                    centerY = y;
                    break;
                }
            }
            if (centerX < 0) continue;

            int radiusX = random.Next(2, 5), radiusY = random.Next(2, 5);
            for (int y = Math.Max(0, centerY - radiusY); y <= Math.Min(MapHeight - 1, centerY + radiusY); y++)
                for (int x = Math.Max(0, centerX - radiusX); x <= Math.Min(MapWidth - 1, centerX + radiusX); x++)
                    if (map[x, y] == Grass && Math.Pow((x - centerX) / (double)radiusX, 2) + Math.Pow((y - centerY) / (double)radiusY, 2) <= 1)
                        map[x, y] = tile;
        }
    }

    // Освобождаем изображения при закрытии редактора.
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            atlas.Dispose();
            picture.Dispose();
        }
        base.Dispose(disposing);
    }
}

// BufferedPanel — панель, на которой отображается карта. Сначала кадр собирается в памяти.
// Двойная буферизация уменьшает мерцание при рисовании.
class BufferedPanel : Panel
{
    public BufferedPanel() { DoubleBuffered = true; ResizeRedraw = true; }
}
