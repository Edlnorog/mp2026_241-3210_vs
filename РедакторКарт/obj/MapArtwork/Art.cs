using System.Drawing;
using System.Windows.Forms;

ApplicationConfiguration.Initialize();
using var editor = new MapEditor(); editor.Export();

partial class MapEditor : Form
{
    const int MapWidth = 64;
    const int MapHeight = 40;
    const int TileSize = 32;
    const int Sea = 0, Sand = 1, Grass = 2, Soil = 3, Forest = 4, Stone = 5, DenseForest = 6, Snow = 7, Swamp = 8, Lava = 9;

    readonly int[,] map = new int[MapWidth, MapHeight];
    readonly CheckBox grid = new() { Text = "Сетка", AutoSize = true, Margin = new Padding(15, 8, 0, 0) };
    readonly string[] names = { "Вода", "Песок", "Трава", "Земля", "Лес", "Камень", "Густой лес", "Снег", "Болото", "Лава" };
    readonly Random random = new Random(73);
    int selected = Grass;
    readonly BufferedPanel canvas = new();

    public MapEditor()
    {
        Text = "Редактор карт игрового мира";
        ClientSize = new Size(1100, 720);
        MinimumSize = new Size(800, 550);
        LoadPatterns();

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(layout);

        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(6, 5, 0, 0) };
        var generate = new Button { Text = "Сгенерировать карту", AutoSize = true };
        generate.Click += (_, _) => GenerateMap();
        toolbar.Controls.Add(generate);
        grid.CheckedChanged += (_, _) => canvas.Invalidate();
        toolbar.Controls.Add(grid);
        layout.Controls.Add(toolbar, 0, 0);

        var split = new SplitContainer { Dock = DockStyle.Fill, FixedPanel = FixedPanel.Panel1 };
        layout.Controls.Add(split, 0, 1);
        split.SplitterDistance = 180;
        split.Panel1.BackColor = Color.FromArgb(238, 236, 224);
        var palette = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(8), AutoScroll = true, WrapContents = false };
        split.Panel1.Controls.Add(palette);

        for (int i = 0; i < names.Length; i++)
        {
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
        canvas.MouseDown += (_, e) => { if (e.Button == MouseButtons.Left) PaintTile(e.X, e.Y); };
        canvas.MouseMove += (_, e) => { if (e.Button == MouseButtons.Left) PaintTile(e.X, e.Y); };

        GenerateMap();
    }

    static readonly Pen PensGrid = new Pen(Color.FromArgb(55, 20, 35, 38));

    void PaintTile(int px, int py)
    {
        if (px < 0 || py < 0 || px >= W || py >= H) return;
        int x = px / TileSize, y = py / TileSize;
        if (map[x, y] == selected) return;
        map[x, y] = selected;
        // Кромка меняется и у восьми соседей, включая углы.
        Render(new Rectangle((x - 1) * TileSize, (y - 1) * TileSize, 3 * TileSize, 3 * TileSize));
    }

    void GenerateMap()
    {
        var height = new double[MapWidth, MapHeight];
        for (int y = 0; y < MapHeight; y++)
            for (int x = 0; x < MapWidth; x++)
                height[x, y] = random.NextDouble();

        // Сглаживание случайного шума собирает клетки в большие участки суши.
        for (int pass = 0; pass < 9; pass++)
        {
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

class BufferedPanel : Panel
{
    public BufferedPanel() { DoubleBuffered = true; ResizeRedraw = true; }
}
partial class MapEditor
{
    internal void Export()
    {
        picture.Save("Карта.png",System.Drawing.Imaging.ImageFormat.Png);
        using var sample=picture.Clone(new Rectangle(288,640,896,608),picture.PixelFormat);
        sample.Save("Фрагмент.png",System.Drawing.Imaging.ImageFormat.Png);
        using var variants = new Bitmap(128,128);
        using var chart = new Bitmap(548,548);
        using var g = Graphics.FromImage(chart);
        g.Clear(Color.FromArgb(29,43,43));
        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
        for(int i=0;i<16;i++)
        {
            int u=2+i%4*4,v=2+i/4*4;
            for(int j=-1;j<=1;j++)
                for(int k=-1;k<=1;k++){
                    bool sand = k==-1 && (i&1)!=0 || j==-1 && (i&2)!=0 || k==1 && (i&4)!=0 || j==1 && (i&8)!=0;
                    map[u+k,v+j]=sand ? Sand : Grass;
                }
            Render(new Rectangle((u-1)*32,(v-1)*32,96,96));
            var rect=new Rectangle(u*32,v*32,32,32);
            using var tile=picture.Clone(rect,picture.PixelFormat);
            using var context=Graphics.FromImage(variants);
            context.DrawImageUnscaled(tile,i%4*32,i/4*32);
            g.DrawImage(tile,4+i%4*136,4+i/4*136,128,128);
        }
        chart.Save("Варианты.png",System.Drawing.Imaging.ImageFormat.Png);
        variants.Save("ПесокНаТраве.png",System.Drawing.Imaging.ImageFormat.Png);
        using var large = new Bitmap(256,256);
        using var scaled = Graphics.FromImage(large);
        scaled.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
        scaled.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
        scaled.DrawImage(variants,0,0,256,256);
        large.Save("ПесокНаТраве-64.png",System.Drawing.Imaging.ImageFormat.Png);
    }
}
