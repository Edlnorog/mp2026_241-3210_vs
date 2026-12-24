using System.Drawing.Imaging;
using System.Runtime.InteropServices;

// Эта часть класса MapEditor превращает таблицу клеток в изображение карты.
// Render обновляет всю карту при загрузке или только часть после мазка кисти.
partial class MapEditor
{
    const int PatternSize = 128; // Ширина и высота узора покрытия на листе текстур.
    const int AtlasColumns = 5;
    int pixelWidth, pixelHeight;
    readonly Bitmap atlas = new(Path.Combine(AppContext.BaseDirectory, "Assets", "terrain.png"));
    readonly Bitmap trees = new(Path.Combine(AppContext.BaseDirectory, "Assets", "trees.png"));
    Bitmap picture = null!;
    // Сохраняем тип покрытия для каждого пикселя. Готовые цвета переносим в картинку по одной строке.
    int[] rowColors = Array.Empty<int>();
    byte[] surface = Array.Empty<byte>();
    readonly int[] bendX = new int[MaxSide * TileSize], bendY = new int[MaxSide * TileSize];
    readonly int[][] patterns = new int[10][];

    // При создании и загрузке карты подгоняем изображение и прокрутку под число клеток.
    void PrepareCanvas()
    {
        widthBox.Value = MapWidth;
        heightBox.Value = MapHeight;
        pixelWidth = MapWidth * TileSize;
        pixelHeight = MapHeight * TileSize;
        picture?.Dispose();
        picture = new Bitmap(pixelWidth, pixelHeight, PixelFormat.Format32bppArgb);
        rowColors = new int[pixelWidth];
        surface = new byte[pixelWidth * pixelHeight];
        canvas.AutoScrollPosition = Point.Empty;
        canvas.AutoScrollMinSize = ScreenMap;
    }

    // Готовим изгибы границ и читаем десять узоров из общего изображения.
    void LoadPatterns()
    {
        for (int y = 0; y < bendX.Length; y++)
            bendX[y] = (int)(1.7 * Math.Sin(y * .23) + 1.2 * Math.Sin(y * .56));
        for (int x = 0; x < bendY.Length; x++)
            bendY[x] = (int)(1.7 * Math.Sin(x * .21) + 1.2 * Math.Sin(x * .55));

        // Один раз читаем цвета из файла. При рисовании берём их из памяти.
        for (int tile = 0; tile < patterns.Length; tile++)
        {
            Point start = PatternStart(tile);
            patterns[tile] = new int[PatternSize * PatternSize];
            for (int y = 0; y < PatternSize; y++)
                for (int x = 0; x < PatternSize; x++)
                    patterns[tile][y * PatternSize + x] = atlas.GetPixel(start.X + x, start.Y + y).ToArgb();
        }
    }

    // Остаток от деления даёт столбец на листе текстур, целая часть — строку.
    static Point PatternStart(int tile) =>
        new(tile % AtlasColumns * PatternSize, tile / AtlasColumns * PatternSize);

    // Если координаты выходят за карту, берём ближайшую клетку на краю.
    int Tile(int x, int y) => map[Math.Clamp(x, 0, MapWidth - 1), Math.Clamp(y, 0, MapHeight - 1)];

    // Чем больше вес покрытия, тем дальше оно заходит на соседнее.
    static readonly int[] weight = { 12, 17, 10, 14, 13, 16, 15, 19, 13, 14 };

    // Выбираем покрытие пикселя по четырём ближайшим клеткам.
    int TerrainAt(int px, int py)
    {
        // Слегка смещаем точку по её координатам, чтобы границы были неровными и не менялись при перерисовке.
        int noise = (px * 113 + py * 71 + px * py * 31) ^ (px * 17 + py * 53);
        int u = px + TileSize / 2 + bendX[py] + ((noise >> 4) & 1);
        int v = py + TileSize / 2 + bendY[px] + ((noise >> 6) & 1);
        int x = u / TileSize - 1, y = v / TileSize - 1;
        // a и b — верхняя пара клеток, c и d — нижняя.
        int a = Tile(x, y), b = Tile(x + 1, y);
        int c = Tile(x, y + 1), d = Tile(x + 1, y + 1);
        if (a == b && a == c && a == d) return a;

        int dx = u % TileSize, dy = v % TileSize;
        // Складываем вклад клеток одного типа, чтобы между ними не было шва.
        int Score(int t)
        {
            int top = (a == t ? TileSize - dx : 0) + (b == t ? dx : 0);
            int bottom = (c == t ? TileSize - dx : 0) + (d == t ? dx : 0);
            return (top * (TileSize - dy) + bottom * dy) * weight[t];
        }

        int best = a;
        if (Score(b) > Score(best)) best = b;
        if (Score(c) > Score(best)) best = c;
        if (Score(d) > Score(best)) best = d;
        return best;
    }

    // Ищем ближайшее другое покрытие и подбираем цвет границы.
    int EdgeColor(int x, int y, int i)
    {
        int t = surface[i];
        int pattern = y % PatternSize * PatternSize + x % PatternSize;
        // У воды ищем берег на расстоянии до восьми пикселей, у других покрытий — до пяти.
        int reach = t == Sea ? 8 : 5;
        for (int d = 1; d <= reach; d++)
        {
            int other;
            if (y >= d && surface[i - pixelWidth * d] != t) other = surface[i - pixelWidth * d];
            else if (x >= d && surface[i - d] != t) other = surface[i - d];
            else if (y + d < pixelHeight && surface[i + pixelWidth * d] != t) other = surface[i + pixelWidth * d];
            else if (x + d < pixelWidth && surface[i + d] != t) other = surface[i + d];
            else continue;

            return BorderColor(t, other, d, x, y, pattern);
        }
        return patterns[t][pattern];
    }

    // t — текущее покрытие, other — соседнее, d — расстояние до него в пикселях.
    int BorderColor(int t, int other, int d, int x, int y, int pattern)
    {
        int color = patterns[t][pattern];
        // На стыке воды и лавы рисуем каменную кромку.
        if (t == Lava || other == Lava)
        {
            if (t == Sea || other == Sea)
            {
                if (d == 1) return 0x292639;
                return d < 5 ? patterns[Stone][pattern] : 0x463744;
            }
            if (d == 1) return 0x332436;
            if (d == 2) return 0x574255;
            return t == Lava ? 0xba392b : patterns[Stone][pattern];
        }

        // Со стороны воды видна пена, со стороны суши — полоса берега.
        if (t == Sea)
        {
            if (other == Swamp) return d < 3 ? 0x316969 : 0x297986;
            if (d == 1) return 0xd4ffed;
            if (d <= 3) return 0x5ed7cd;
            return d <= 6 ? 0x29b4bd : 0x2592b0;
        }
        if (other == Sea)
        {
            if (t == Snow) return d == 1 ? 0x659bc2 : 0xb1e5f4;
            if (t == Stone || t == Swamp) return d == 1 ? 0x263e48 : color;
            return d == 1 ? 0xa8693d : patterns[Sand][pattern];
        }
        // Добавляем отдельные песчинки по ту сторону границы, сохраняя тип соседней клетки.
        if (other == Sand && t is Grass or Soil or Forest)
        {
            int grain = (x * 53 ^ y * 137 ^ x * y * 11) & 63;
            if (d >= 3 && grain < 6) return patterns[Sand][pattern];
            if (d == 1) return t == Soil ? 0x996135 : 0x557c33;
            return color;
        }
        if (t == Sand && other is Grass or Soil or Forest)
        {
            if (d == 1) return 0xc98e44;
            return d == 2 ? 0xffdf91 : color;
        }

        // У остальных покрытий обводка не шире трёх пикселей.
        if (d > 3) return color;
        if (t == Snow) return d == 1 ? 0x92b7d2 : 0xf2fcff;
        if (other == Snow) return d == 1 ? 0x5b7387 : color;
        if (t == Swamp) return d == 1 ? 0x273f37 : 0x587538;
        if (t == Stone) return d == 1 ? 0x474351 : color;
        if (t == Grass && other == Soil) return d == 1 ? 0x508339 : 0x92cc4d;
        if (t == Forest || t == DenseForest)
            return d == 1 ? 0x225837 : color;
        if (t == Sand && d <= 2) return d == 1 ? 0xb88a48 : 0xd7a857;
        if (t == Soil) return d == 1 ? 0x884a37 : color;
        return color;
    }

    // У деревьев шесть рисунков, у камней и камышей по четыре.
    static bool HasDetails(int tile) => tile is Forest or DenseForest or Stone or Swamp;

    // Для чтения файлов и для случайного выбора используем один диапазон номеров.
    static int DetailLimit(int tile) => tile is Forest or DenseForest ? 384 : 256;
    int NewDetail(int tile) => random.Next(DetailLimit(tile));

    // Числа 0–255 сохраняют рисунки старых карт. По 64 числа приходится на каждый вариант.
    static int Variant(int number) => number < 256 ? number % 4 : 4 + number % 2;

    // На дополнительном листе сначала идут два лиственных дерева, затем две ели.
    void Decorate(Graphics g, int t, int x, int y, int variant)
    {
        if (!HasDetails(t)) return;
        if (variant >= 4)
        {
            int column = (t == Forest ? 0 : 2) + variant - 4;
            g.DrawImage(trees, new Rectangle(x, y, 32, 32), column * 32, 0, 32, 32, GraphicsUnit.Pixel);
            return;
        }
        var source = new Rectangle(t * 64 + variant % 2 * 32, 256 + variant / 2 * 32, 32, 32);
        g.DrawImage(atlas, new Rectangle(x, y, 32, 32), source, GraphicsUnit.Pixel);
    }

    // Создаём миниатюру тайла для кнопки палитры.
    Bitmap IconFor(int t)
    {
        var icon = atlas.Clone(new Rectangle(PatternStart(t), new Size(TileSize, TileSize)), PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(icon);
        Decorate(g, t, 0, 0, 0);
        return icon;
    }

    // Перерисовываем участок с запасом для границ и выступающих крон.
    void Render(Rectangle area)
    {
        // Крона выступает на 6 пикселей. Для расчёта берега нужны ещё 8 соседних пикселей.
        var bounds = new Rectangle(Point.Empty, picture.Size);
        area.Inflate(6, 6);
        area.Intersect(bounds);
        var border = Rectangle.Inflate(area, 8, 8);
        border.Intersect(bounds);
        for (int y = border.Top; y < border.Bottom; y++)
            for (int x = border.Left; x < border.Right; x++)
                surface[y * pixelWidth + x] = (byte)TerrainAt(x, y);

        DrawGround(area);
        DrawDetails(area);
        RefreshArea(area);
    }

    // Переносим готовые строки в изображение. Так быстрее, чем менять каждый пиксель через SetPixel.
    void DrawGround(Rectangle area)
    {
        const int opaque = unchecked((int)0xff000000); // Цвета обводки должны быть непрозрачными.
        var data = picture.LockBits(area, ImageLockMode.WriteOnly, picture.PixelFormat);
        try
        {
            for (int y = area.Top; y < area.Bottom; y++)
            {
                for (int x = area.Left; x < area.Right; x++)
                    rowColors[x] = EdgeColor(x, y, y * pixelWidth + x) | opaque;

                var destination = data.Scan0 + (y - area.Top) * data.Stride;
                Marshal.Copy(rowColors, area.Left, destination, area.Width);
            }
        }
        finally
        {
            picture.UnlockBits(data);
        }
    }

    // Захватываем соседние клетки, но рисуем только в пределах обновляемой области.
    void DrawDetails(Rectangle area)
    {
        using var g = Graphics.FromImage(picture);
        g.SetClip(area);
        for (int y = Math.Max(0, area.Top / TileSize - 1); y < Math.Min(MapHeight, area.Bottom / TileSize + 1); y++)
            for (int x = Math.Max(0, area.Left / TileSize - 1); x < Math.Min(MapWidth, area.Right / TileSize + 1); x++)
            {
                int t = map[x, y];
                if (!HasDetails(t)) continue;
                int variant = Variant(details[x, y]);
                // Из сохранённого числа всякий раз получаем тот же сдвиг рисунка.
                var detail = new Random(details[x, y]);
                bool edge = Tile(x - 1, y) != t || Tile(x + 1, y) != t ||
                            Tile(x, y - 1) != t || Tile(x, y + 1) != t;
                if (t == Stone && detail.Next(3) == 0) continue;
                int shift = edge ? 0 : 6;
                Decorate(g, t, x * TileSize + detail.Next(-shift, shift + 1),
                         y * TileSize + detail.Next(-shift, shift + 1), variant);
            }
    }
}
