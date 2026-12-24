// Эта часть класса MapEditor отвечает за работу с файлами и предупреждение о несохранённых правках.
// В MAP и CSV храним номера тайлов, а в PNG — готовую картинку.
partial class MapEditor
{
    const string MapFilter = "Карты игрового мира (*.map)|*.map";
    const string CsvFilter = "Таблица тайлов (*.csv)|*.csv";
    const string ExportFilter = CsvFilter + "|Изображение карты (*.png)|*.png";
    string? fileName;
    bool edited;

    // Звёздочка рядом с именем карты означает, что есть несохранённые правки.
    void SetMapTitle(string? path, bool changed)
    {
        fileName = path;
        edited = changed;
        string name = Path.GetFileName(path) ?? "Новая карта";
        Text = (edited ? "* " : "") + name + $" — {MapWidth} × {MapHeight} — Редактор карт игрового мира";
    }

    // Перед заменой карты или выходом предлагаем сохранить изменения.
    bool CanReplaceMap()
    {
        if (!edited) return true;
        var choice = MessageBox.Show(this, "Сохранить изменения карты?", "Редактор карт",
            MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
        // Если пользователь отменил сохранение или запись не удалась, оставляем текущую карту открытой.
        return choice == DialogResult.No || (choice == DialogResult.Yes && SaveMap());
    }

    // CSV хранит только типы клеток. В MAP после знака | записываем ещё и варианты рисунков.
    string[] MapRows(bool csv)
    {
        var rows = new string[MapHeight];
        var tiles = new int[MapWidth];
        var variants = new int[MapWidth];
        for (int y = 0; y < MapHeight; y++)
        {
            for (int x = 0; x < MapWidth; x++)
            {
                tiles[x] = map[x, y];
                variants[x] = HasDetails(tiles[x]) ? details[x, y] : 0;
            }
            rows[y] = csv ? string.Join(",", tiles)
                          : string.Join("", tiles) + "|" + string.Join(",", variants);
        }
        return rows;
    }

    // Экспорт создаёт отдельную копию и не меняет имя открытого файла .map.
    bool SaveMap(bool export = false)
    {
        using var dialog = new SaveFileDialog
        {
            Title = export ? "Экспорт карты" : "Сохранить карту",
            Filter = export ? ExportFilter : MapFilter,
            DefaultExt = export ? "" : "map",
            FileName = export ? Path.GetFileNameWithoutExtension(fileName ?? "Моя карта")
                              : fileName ?? "Моя карта.map"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return false;

        try
        {
            string path = dialog.FileName;
            if (!export)
            {
                File.WriteAllLines(path, MapRows(csv: false));
                SetMapTitle(path, changed: false);
                return true;
            }

            // Сетка видна только в окне. В PNG попадает сама карта в исходном размере.
            switch (Path.GetExtension(path).ToLowerInvariant())
            {
                case ".png": picture.Save(path, System.Drawing.Imaging.ImageFormat.Png); break;
                case ".csv": File.WriteAllLines(path, MapRows(csv: true)); break;
                default:
                    MessageBox.Show(this, "Выберите расширение .csv или .png.", "Экспорт карты");
                    return false;
            }
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Runtime.InteropServices.ExternalException)
        {
            MessageBox.Show(this, ex.Message, "Не удалось сохранить карту");
            return false;
        }
    }

    // Принимаем CSV с запятыми и точками с запятой. Каждая клетка занимает одну цифру.
    static string CsvRow(string line, int rowNumber)
    {
        string[] cells = line.Split(new[] { ',', ';' }, StringSplitOptions.TrimEntries);
        if (cells.Any(cell => cell.Length != 1))
            throw new InvalidDataException($"В строке {rowNumber} каждая клетка должна содержать одну цифру.");
        return string.Concat(cells);
    }

    // Сначала проверяем файл во временных таблицах. При ошибке открытая карта останется на месте.
    string[] ReadRows(string path, bool csv, out int[,] variants)
    {
        if (new FileInfo(path).Length > MaxSide * MaxSide * 8)
            throw new InvalidDataException("Файл слишком большой для карты этого размера.");
        string[] rows = File.ReadAllLines(path);
        if (rows.Length < 1 || rows.Length > MaxSide)
            throw new InvalidDataException($"Высота карты должна быть от 1 до {MaxSide} клеток.");

        variants = new int[MaxSide, MaxSide];
        for (int y = 0; y < rows.Length; y++)
        {
            // До знака | идут тайлы, после него — рисунки. В старых картах есть только тайлы.
            string[] parts = rows[y].Split('|');
            if (parts.Length > 2 || (csv && parts.Length > 1))
                throw new InvalidDataException($"Неверная запись в строке {y + 1}.");
            string tiles = csv ? CsvRow(parts[0], y + 1) : parts[0];
            string[]? saved = parts.Length == 2 ? parts[1].Split(',') : null;

            if (tiles.Length < 1 || tiles.Length > MaxSide)
                throw new InvalidDataException($"Ширина карты должна быть от 1 до {MaxSide} клеток.");
            if (y > 0 && tiles.Length != rows[0].Length)
                throw new InvalidDataException($"В строке {y + 1} должно быть {rows[0].Length} клеток.");
            if (saved != null && saved.Length != tiles.Length)
                throw new InvalidDataException($"Неверное количество рисунков в строке {y + 1}.");

            for (int x = 0; x < tiles.Length; x++)
            {
                int tile = tiles[x] - '0';
                if (tile < 0 || tile >= names.Length)
                    throw new InvalidDataException($"Неизвестный тайл в строке {y + 1}, столбце {x + 1}.");
                if (saved == null)
                    variants[x, y] = NewDetail(tile);
                else if (!int.TryParse(saved[x], out variants[x, y]) ||
                         variants[x, y] < 0 || variants[x, y] >= DetailLimit(tile))
                    throw new InvalidDataException($"Неверный рисунок в строке {y + 1}, столбце {x + 1}.");
            }
            rows[y] = tiles;
        }
        return rows;
    }

    // Загружаем карту из файла и заново рисуем все переходы между тайлами.
    void LoadMap(bool import = false)
    {
        using var dialog = new OpenFileDialog
        {
            Title = import ? "Импорт карты из CSV" : "Загрузить карту",
            Filter = import ? CsvFilter : MapFilter
        };
        if (dialog.ShowDialog(this) != DialogResult.OK || !CanReplaceMap()) return;

        try
        {
            string[] rows = ReadRows(dialog.FileName, import, out var variants);
            details = variants;

            // Число столбцов и строк определяет размер карты, в том числе у старых файлов.
            map = new int[rows[0].Length, rows.Length];
            PrepareCanvas();
            // Вычитаем код символа «0», чтобы из цифры получить номер тайла.
            for (int y = 0; y < MapHeight; y++)
                for (int x = 0; x < MapWidth; x++)
                    map[x, y] = rows[y][x] - '0';

            // Импортированную карту предлагаем сохранить как новый файл .map.
            ShowMap(import ? null : dialog.FileName, changed: import);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            MessageBox.Show(this, ex.Message, "Не удалось загрузить карту");
        }
    }
}
