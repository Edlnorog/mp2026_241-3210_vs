// Здесь создаётся случайный мир. Все размеры указаны в клетках.
partial class MapEditor
{
    void GenerateMap()
    {
        // Чем больше высота, тем больше шанс, что здесь будет суша.
        var height = new double[MapWidth, MapHeight];
        for (int y = 0; y < MapHeight; y++)
            for (int x = 0; x < MapWidth; x++)
                height[x, y] = random.NextDouble();

        // На каждом проходе берём высоты только из предыдущей таблицы.
        // Так соседние клетки постепенно объединяются в острова.
        for (int pass = 0; pass < 9; pass++)
        {
            var smooth = new double[MapWidth, MapHeight];
            for (int y = 0; y < MapHeight; y++)
                for (int x = 0; x < MapWidth; x++)
                    smooth[x, y] = AverageHeight(height, x, y);
            height = smooth;
        }

        // Если поднять порог 0.49, воды станет больше.
        for (int y = 0; y < MapHeight; y++)
            for (int x = 0; x < MapWidth; x++)
                map[x, y] = height[x, y] > 0.49 ? Grass : Sea;

        // Второе число задаёт количество участков этого типа.
        AddPatches(Sand, 4);
        AddPatches(Forest, 12);
        AddPatches(Soil, 3);
        AddPatches(Stone, 3);
        AddPatches(DenseForest, 3);
        AddPatches(Snow, 3);
        AddPatches(Swamp, 3);
        AddPatches(Lava, 2);

        // Рисунки выбираем один раз, чтобы деревья не менялись при перерисовке.
        for (int y = 0; y < MapHeight; y++)
            for (int x = 0; x < MapWidth; x++)
                details[x, y] = NewDetail(map[x, y]);
        ShowMap(null, changed: false);
    }

    // В центре карты учитываем девять клеток, у края — только доступные.
    double AverageHeight(double[,] height, int x, int y)
    {
        double sum = 0;
        int count = 0;
        for (int row = Math.Max(0, y - 1); row <= Math.Min(MapHeight - 1, y + 1); row++)
            for (int col = Math.Max(0, x - 1); col <= Math.Min(MapWidth - 1, x + 1); col++)
            {
                sum += height[col, row];
                count++;
            }
        return sum / count;
    }

    // Ищем траву для каждого участка. Пляж должен касаться воды хотя бы с одной стороны.
    void AddPatches(int tile, int count)
    {
        for (int i = 0; i < count; i++)
        {
            // Ограничиваем поиск на случай, если подходящих клеток нет.
            for (int attempt = 0; attempt < 200; attempt++)
            {
                int x = random.Next(MapWidth), y = random.Next(MapHeight);
                if (map[x, y] != Grass) continue;
                if (tile == Sand && !NearWater(x, y)) continue;
                DrawPatch(tile, x, y);
                break;
            }
        }
    }

    bool NearWater(int x, int y) =>
        Tile(x - 1, y) == Sea || Tile(x + 1, y) == Sea ||
        Tile(x, y - 1) == Sea || Tile(x, y + 1) == Sea;

    // Рисуем овал на траве. Воду и уже созданные участки оставляем как есть.
    void DrawPatch(int tile, int centerX, int centerY)
    {
        int radiusX = random.Next(2, 5), radiusY = random.Next(2, 5);
        for (int y = Math.Max(0, centerY - radiusY); y <= Math.Min(MapHeight - 1, centerY + radiusY); y++)
            for (int x = Math.Max(0, centerX - radiusX); x <= Math.Min(MapWidth - 1, centerX + radiusX); x++)
            {
                double dx = (x - centerX) / (double)radiusX;
                double dy = (y - centerY) / (double)radiusY;
                if (map[x, y] == Grass && dx * dx + dy * dy <= 1)
                    map[x, y] = tile;
            }
    }
}
