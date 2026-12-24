using System.Drawing.Drawing2D;

// Масштаб влияет только на отображение. В файле и в памяти тайл остаётся размером 32 × 32.
partial class MapEditor
{
    readonly Pen gridPen = new(Color.FromArgb(55, 20, 35, 38));
    readonly int[] zoomLevels = { 25, 50, 75, 100, 125, 150, 200, 300, 400 };
    int zoom = 100;
    int ScreenTile => TileSize * zoom / 100;
    Size ScreenMap => new(MapWidth * ScreenTile, MapHeight * ScreenTile);
    readonly Button zoomOut = new() { Text = "−", Width = 32 };
    readonly Button zoomReset = new() { Text = "100%", Width = 58 };
    readonly Button zoomIn = new() { Text = "+", Width = 32 };

    // Кнопка с текущим процентом возвращает исходный масштаб.
    void AddZoom(FlowLayoutPanel panel)
    {
        panel.Controls.Add(new Label { Text = "Масштаб", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(20, 0, 3, 0) });
        panel.Controls.AddRange(new Control[] { zoomOut, zoomReset, zoomIn });
        zoomOut.Click += (_, _) => ChangeZoom(-1);
        zoomReset.Click += (_, _) => ChangeZoom(0);
        zoomIn.Click += (_, _) => ChangeZoom(1);
        canvas.ZoomWheel += (_, e) => ChangeZoom(Math.Sign(e.Delta), e.Location);
    }

    // Кнопки приближают центр видимой области, колёсико — точку под мышью.
    void ChangeZoom(int step, Point? mouse = null)
    {
        int current = Array.IndexOf(zoomLevels, zoom);
        int index = Math.Clamp(current + step, 0, zoomLevels.Length - 1);
        int next = step == 0 ? 100 : zoomLevels[index];
        if (next == zoom) return;

        Point anchor = mouse ?? new Point(canvas.ClientSize.Width / 2, canvas.ClientSize.Height / 2);
        // При чтении смещение отрицательное, при установке прокрутки нужны положительные значения.
        Point offset = canvas.AutoScrollPosition;
        int left = (anchor.X - offset.X) * next / zoom - anchor.X;
        int top = (anchor.Y - offset.Y) * next / zoom - anchor.Y;

        zoom = next;
        zoomReset.Text = zoom + "%";
        zoomOut.Enabled = zoom > zoomLevels[0];
        zoomIn.Enabled = zoom < zoomLevels[^1];
        canvas.AutoScrollMinSize = ScreenMap;
        canvas.AutoScrollPosition = new Point(Math.Max(0, left), Math.Max(0, top));
        canvas.Invalidate();
    }

    // Переводим прямоугольник карты в экранные координаты. Запас в 2 пикселя учитывает округление.
    void RefreshArea(Rectangle area)
    {
        Point offset = canvas.AutoScrollPosition;
        int left = offset.X + area.Left * zoom / 100;
        int top = offset.Y + area.Top * zoom / 100;
        canvas.Invalidate(new Rectangle(left, top, area.Width * zoom / 100 + 2, area.Height * zoom / 100 + 2));
    }

    // Рисуем только в окне. При увеличении пиксели текстуры остаются чёткими.
    void DrawMap(Graphics g)
    {
        Point offset = canvas.AutoScrollPosition;
        var bounds = new Rectangle(offset, ScreenMap);
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.DrawImage(picture, bounds, 0, 0, pixelWidth, pixelHeight, GraphicsUnit.Pixel);
        if (!grid.Checked) return;
        for (int x = bounds.Left; x < bounds.Right; x += ScreenTile)
            g.DrawLine(gridPen, x, bounds.Top, x, bounds.Bottom);
        for (int y = bounds.Top; y < bounds.Bottom; y += ScreenTile)
            g.DrawLine(gridPen, bounds.Left, y, bounds.Right, y);
    }
}
