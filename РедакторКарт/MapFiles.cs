// Эта часть класса MapEditor отвечает за файлы .map и предупреждение о несохранённых правках.
// В файл записываем номера тайлов. При открытии редактор заново рисует текстуры и декорации.
partial class MapEditor
{
    const string MapFilter = "Карты игрового мира (*.map)|*.map";
    string? fileName;
    bool edited;

    // Звёздочка рядом с именем карты означает, что есть несохранённые правки.
    void SetMapTitle(string? path, bool changed)
    {
        fileName = path;
        edited = changed;
        string name = Path.GetFileName(path) ?? "Новая карта";
        Text = (edited ? "* " : "") + name + " — Редактор карт игрового мира";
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

    // Выбираем файл .map и записываем в него все клетки карты.
    bool SaveMap()
    {
        using var dialog = new SaveFileDialog
        {
            Title = "Сохранить карту", Filter = MapFilter, DefaultExt = "map",
            FileName = fileName ?? "Моя карта.map"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return false;

        // Одна строка файла соответствует ряду карты, одна цифра — типу тайла.
        var rows = new string[MapHeight];
        for (int y = 0; y < MapHeight; y++)
        {
            var row = new char[MapWidth];
            // Прибавляем номер тайла к коду символа «0». Например, песок с номером 1 запишется как «1».
            for (int x = 0; x < MapWidth; x++)
                row[x] = (char)('0' + map[x, y]);
            rows[y] = new string(row);
        }

        try
        {
            File.WriteAllLines(dialog.FileName, rows);
            SetMapTitle(dialog.FileName, false);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, ex.Message, "Не удалось сохранить карту");
            return false;
        }
    }

    // Загружаем карту из файла и заново рисуем все переходы между тайлами.
    void LoadMap()
    {
        using var dialog = new OpenFileDialog { Title = "Загрузить карту", Filter = MapFilter };
        if (dialog.ShowDialog(this) != DialogResult.OK || !CanReplaceMap()) return;

        try
        {
            // Проверяем весь файл до замены текущей карты.
            if (new FileInfo(dialog.FileName).Length > (MapWidth + 2) * MapHeight + 3)
                throw new InvalidDataException("Файл слишком большой для карты этого размера.");
            string[] rows = File.ReadAllLines(dialog.FileName);
            if (rows.Length != MapHeight || rows.Any(row => row.Length != MapWidth))
                throw new InvalidDataException($"Ожидается карта размером {MapWidth} × {MapHeight} клеток.");
            if (rows.Any(row => row.Any(c => c < '0' || c - '0' >= names.Length)))
                throw new InvalidDataException("В файле есть неизвестные типы тайлов.");

            // Вычитаем код символа «0», чтобы снова получить число. В файле сначала выбираем строку y, затем столбец x.
            for (int y = 0; y < MapHeight; y++)
                for (int x = 0; x < MapWidth; x++)
                    map[x, y] = rows[y][x] - '0';

            SetMapTitle(dialog.FileName, false);
            Render(new Rectangle(0, 0, W, H));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            MessageBox.Show(this, ex.Message, "Не удалось загрузить карту");
        }
    }
}
