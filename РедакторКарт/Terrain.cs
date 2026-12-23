using System.Drawing.Imaging;
using System.Runtime.InteropServices;

// Эта часть класса MapEditor превращает таблицу клеток в изображение карты.
// Метод Render используется и при создании мира, и после каждого мазка кисти.
// Это продолжение класса MapEditor из Program.cs.
partial class MapEditor
{
    const int W = MapWidth * TileSize, H = MapHeight * TileSize;
    readonly Bitmap atlas = new(Path.Combine(AppContext.BaseDirectory, "Assets", "terrain.png"));
    readonly Bitmap picture = new(W, H, PixelFormat.Format32bppArgb);
    // Для каждого пикселя в surface хранится тип покрытия, а в pixels — его итоговый цвет.
    readonly int[] pixels = new int[W * H];
    readonly byte[] surface = new byte[W * H];
    readonly int[] bendX = new int[H], bendY = new int[W];
    readonly int[][] patterns = new int[10][];

    // Готовим изгибы границ и читаем десять узоров из общего изображения.
    void LoadPatterns()
    {
        for (int y = 0; y < H; y++)
            bendX[y] = (int)(1.7 * Math.Sin(y * .23) + 1.2 * Math.Sin(y * .56));
        for (int x = 0; x < W; x++)
            bendY[x] = (int)(1.7 * Math.Sin(x * .21) + 1.2 * Math.Sin(x * .55));

        // В листе текстур пять столбцов. Остаток от деления на 5 даёт столбец, целая часть — строку.
        for (int t = 0; t < patterns.Length; t++)
        {
            patterns[t] = new int[128 * 128];
            for (int y = 0; y < 128; y++)
                for (int x = 0; x < 128; x++)
                    patterns[t][y * 128 + x] = atlas.GetPixel(t % 5 * 128 + x, t / 5 * 128 + y).ToArgb();
        }
    }

    // Если координаты выходят за карту, берём ближайшую клетку на краю.
    int Tile(int x, int y) => map[Math.Clamp(x, 0, MapWidth - 1), Math.Clamp(y, 0, MapHeight - 1)];

    // Чем больше вес покрытия, тем дальше оно заходит на соседнее.
    static readonly int[] weight = { 12, 17, 10, 14, 13, 16, 15, 19, 13, 14 };

    // Выбираем покрытие пикселя по четырём ближайшим клеткам.
    int TerrainAt(int px, int py)
    {
        // Слегка смещаем точку по её координатам, чтобы границы были неровными и не менялись при перерисовке.
        int noise = (px * 113 + py * 71 + px * py * 31) ^ (px * 17 + py * 53);
        int u = px + 16 + bendX[py] + ((noise >> 4) & 1);
        int v = py + 16 + bendY[px] + ((noise >> 6) & 1);
        int x = u / 32 - 1, y = v / 32 - 1;
        int a = Tile(x, y), b = Tile(x + 1, y);
        int c = Tile(x, y + 1), d = Tile(x + 1, y + 1);
        if (a == b && a == c && a == d) return a;

        int dx = u % 32, dy = v % 32;
        // Складываем вклад клеток одного типа, чтобы между ними не было шва.
        int Score(int t)
        {
            int top = (a == t ? 32 - dx : 0) + (b == t ? dx : 0);
            int bottom = (c == t ? 32 - dx : 0) + (d == t ? dx : 0);
            return (top * (32 - dy) + bottom * dy) * weight[t];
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
        int pattern = y % 128 * 128 + x % 128;
        int color = patterns[t][pattern];
        // У воды ищем берег на расстоянии до восьми пикселей, у других покрытий — до пяти.
        int reach = t == Sea ? 8 : 5;
        for (int d = 1; d <= reach; d++)
        {
            int other;
            if (y >= d && surface[i - W * d] != t) other = surface[i - W * d];
            else if (x >= d && surface[i - d] != t) other = surface[i - d];
            else if (y + d < H && surface[i + W * d] != t) other = surface[i + W * d];
            else if (x + d < W && surface[i + d] != t) other = surface[i + d];
            else continue;

            // На стыке воды и лавы рисуем каменную кромку.
            if ((t == Sea && other == Lava) || (t == Lava && other == Sea))
                return d < 2 ? 0x292639 : d < 5 ? patterns[Stone][pattern] : 0x463744;
            if (t == Lava || other == Lava)
                return d == 1 ? 0x332436 : d == 2 ? 0x574255 : t == Lava ? 0xba392b : patterns[Stone][pattern];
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
            if (other == Sand && (t == Grass || t == Soil || t == Forest))
            {
                int grain = (x * 53 ^ y * 137 ^ x * y * 11) & 63;
                if (d >= 3 && grain < 6) return patterns[Sand][pattern];
                if (d == 1) return t == Soil ? 0x996135 : 0x557c33;
                return color;
            }
            if (t == Sand && (other == Grass || other == Soil || other == Forest))
                return d == 1 ? 0xc98e44 : d == 2 ? 0xffdf91 : color;
            if (d > 3) return color;
            if (t == Snow) return d == 1 ? 0x92b7d2 : 0xf2fcff;
            if (other == Snow) return d == 1 ? 0x5b7387 : color;
            if (t == Swamp) return d == 1 ? 0x273f37 : 0x587538;
            if (t == Stone) return d == 1 ? 0x474351 : color;
            if (t == Grass && other == Soil) return d == 1 ? 0x508339 : 0x92cc4d;
            if (t == Forest || t == DenseForest)
                return d == 1 ? 0x225837 : color;
            if (t == Sand) return d == 1 ? 0xb88a48 : d == 2 ? 0xd7a857 : color;
            if (t == Soil) return d == 1 ? 0x884a37 : color;
            return color;
        }
        return color;
    }

    // Накладываем деревья, валуны или камыши поверх основного узора.
    void Decorate(Graphics g, int t, int x, int y, int variant)
    {
        if (t != Forest && t != DenseForest && t != Stone && t != Swamp) return;
        var source = new Rectangle(t * 64 + variant % 2 * 32, 256 + variant / 2 * 32, 32, 32);
        g.DrawImage(atlas, new Rectangle(x, y, 32, 32), source, GraphicsUnit.Pixel);
    }

    // Создаём миниатюру тайла для кнопки палитры.
    Bitmap IconFor(int t)
    {
        var icon = atlas.Clone(new Rectangle(t % 5 * 128, t / 5 * 128, 32, 32), PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(icon);
        Decorate(g, t, 0, 0, 0);
        return icon;
    }

    // Перерисовываем участок с запасом для границ и выступающих крон.
    void Render(Rectangle area)
    {
        area.Inflate(6, 6);
        area.Intersect(new Rectangle(0, 0, W, H));
        var border = Rectangle.Inflate(area, 8, 8);
        border.Intersect(new Rectangle(0, 0, W, H));
        // Сначала определяем покрытие с запасом по краям. Затем по соседним пикселям вычисляем цвет обводки.
        for (int y = border.Top; y < border.Bottom; y++)
            for (int x = border.Left; x < border.Right; x++)
                surface[y * W + x] = (byte)TerrainAt(x, y);

        for (int y = area.Top; y < area.Bottom; y++)
            for (int x = area.Left; x < area.Right; x++)
                pixels[y * W + x] = EdgeColor(x, y, y * W + x) | unchecked((int)0xff000000);

        // Копируем готовые цвета в изображение построчно.
        var data = picture.LockBits(area, ImageLockMode.WriteOnly, picture.PixelFormat);
        for (int y = 0; y < area.Height; y++)
            Marshal.Copy(pixels, (area.Top + y) * W + area.Left, data.Scan0 + y * data.Stride, area.Width);
        picture.UnlockBits(data);

        using var g = Graphics.FromImage(picture);
        g.SetClip(area);
        for (int y = Math.Max(0, area.Top / 32 - 1); y < Math.Min(MapHeight, area.Bottom / 32 + 1); y++)
            for (int x = Math.Max(0, area.Left / 32 - 1); x < Math.Min(MapWidth, area.Right / 32 + 1); x++)
            {
                int t = map[x, y];
                if (t != Forest && t != DenseForest && t != Stone && t != Swamp) continue;
                // Привязываем декорации к координатам, чтобы они не сдвигались при перерисовке.
                int seed = (x + y * MapWidth) * 7919;
                var detail = new Random(seed);
                int variant = detail.Next(4);
                bool edge = Tile(x - 1, y) != t || Tile(x + 1, y) != t ||
                            Tile(x, y - 1) != t || Tile(x, y + 1) != t;
                if (t == Forest || t == DenseForest)
                    variant = edge ? 0 : detail.Next(1, 4);
                if (t == Stone && detail.Next(3) == 0) continue;
                int shift = edge ? 0 : 6;
                Decorate(g, t, x * 32 + detail.Next(-shift, shift + 1),
                         y * 32 + detail.Next(-shift, shift + 1), variant);
            }
        canvas.Invalidate(area);
    }
}
