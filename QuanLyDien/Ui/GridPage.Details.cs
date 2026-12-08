namespace QuanLyDien.Ui;

partial class GridPage
{
    private readonly Font sectionFont = new("Segoe UI", 10, FontStyle.Bold);
    private readonly Font highlightFont = new("Segoe UI", 16, FontStyle.Bold);

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            sectionFont.Dispose();
            highlightFont.Dispose();
        }
        base.Dispose(disposing);
    }

    private void RefreshSelection()
    {
        var row = grid.CurrentRow?.Tag as GridRow;
        if (ReferenceEquals(row, displayedRow) && row is not null) return;
        displayedRow = row;
        SelectionChanged?.Invoke(row);
        var detail = row?.Details;
        detailTitle.Text = detail?.Title ?? "Chưa chọn bản ghi";
        detailSubtitle.Text = detail?.Subtitle ?? "Chọn một dòng trong bảng để xem chi tiết.";
        detailStatus.Visible = !string.IsNullOrWhiteSpace(detail?.Status);
        detailStatus.Invalidate();

        detailStack.SuspendLayout();
        foreach (Control control in detailStack.Controls.Cast<Control>().ToArray())
            control.Dispose();
        detailStack.RowStyles.Clear();
        detailStack.RowCount = 0;

        if (detail?.Highlight is { } highlight)
        {
            var card = DetailLayout(100);
            card.BackColor = Theme.Canvas;
            card.Padding = new Padding(12, 8, 12, 8);
            card.Margin = new Padding(0, 0, 0, 12);
            AddDetailLabel(card, highlight.Label, 0, 0, Theme.Muted);
            AddDetailLabel(card, highlight.Value, 0, 1, Theme.Blue, highlightFont);
            detailStack.Controls.Add(card, 0, detailStack.RowCount++);
        }

        if (detail is not null)
            foreach (var section in detail.Sections)
                detailStack.Controls.Add(BuildSection(section), 0, detailStack.RowCount++);
        detailStack.ResumeLayout();
        detailScroll.AutoScrollPosition = Point.Empty;
        ResizeDetail();

        foreach (Control control in selectionActions.Controls.Cast<Control>().ToArray())
            control.Dispose();
        if (row is not null)
            foreach (var action in row.Actions)
                selectionActions.Controls.Add(ActionButton(action));
        selectionActions.Visible = selectionActions.Controls.Count > 0;
    }

    private void ResizeDetail()
    {
        detailStack.Width = Math.Max(1, detailScroll.ClientSize.Width - 30 - SystemInformation.VerticalScrollBarWidth);
    }

    private TableLayoutPanel BuildSection(DetailSection section)
    {
        var layout = DetailLayout(39, 61);
        var title = AddDetailLabel(layout, section.Name, 0, 0, Theme.Blue, sectionFont);
        layout.SetColumnSpan(title, 2);
        var line = new Panel { Dock = DockStyle.Top, Height = 1, Margin = new Padding(0, 3, 0, 7), BackColor = Theme.Border };
        layout.Controls.Add(line, 0, 1);
        layout.SetColumnSpan(line, 2);

        int index = 2;
        foreach (var field in section.Fields)
        {
            AddDetailLabel(layout, field.Label, 0, index, Theme.Muted);
            AddDetailLabel(layout, field.Value, 1, index++, Theme.Navy);
        }
        if (section.Table is { } data)
        {
            var table = DetailLayout(Enumerable.Repeat(100f / data.Headers.Length, data.Headers.Length).ToArray());
            table.Margin = new Padding(0, 2, 0, 6);
            table.CellBorderStyle = TableLayoutPanelCellBorderStyle.Single;
            for (int col = 0; col < data.Headers.Length; col++)
                AddDetailLabel(table, data.Headers[col], col, 0, Theme.Navy, sectionFont, Theme.SoftBlue);
            for (int row = 0; row < data.Rows.Length; row++)
                for (int col = 0; col < data.Headers.Length; col++)
                    AddDetailLabel(table, data.Rows[row][col], col, row + 1, Theme.Navy, background:
                        row % 2 == 0 ? Color.White : Theme.Canvas);
            layout.Controls.Add(table, 0, index);
            layout.SetColumnSpan(table, 2);
        }
        return layout;
    }

    private static TableLayoutPanel DetailLayout(params float[] widths)
    {
        var panel = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = widths.Length, Margin = new Padding(0, 0, 0, 13) };
        foreach (float width in widths)
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, width));
        panel.SizeChanged += (_, _) => ResizeLabels(panel);
        return panel;
    }

    private static Label AddDetailLabel(TableLayoutPanel layout, string? text, int column, int row, Color color,
        Font? font = null, Color? background = null)
    {
        var label = new Label
        {
            AutoSize = true, Dock = DockStyle.Fill, Text = string.IsNullOrWhiteSpace(text) ? "—" : text, ForeColor = color,
            Margin = background.HasValue ? Padding.Empty : new Padding(0, 2, 7, 4),
            Padding = background.HasValue ? new Padding(6, 4, 4, 4) : Padding.Empty, UseMnemonic = false
        };
        if (font is not null) label.Font = font;
        if (background is Color colorValue) label.BackColor = colorValue;
        layout.Controls.Add(label, column, row);
        return label;
    }

    private static void ResizeLabels(TableLayoutPanel layout)
    {
        int width = layout.ClientSize.Width - layout.Padding.Horizontal;
        if (width <= 0) return;
        foreach (Label label in layout.Controls.OfType<Label>())
        {
            int column = layout.GetColumn(label);
            int span = layout.GetColumnSpan(label);
            float percent = 0;
            for (int i = column; i < column + span; i++)
                percent += layout.ColumnStyles[i].Width;
            label.MaximumSize = new Size(Math.Max(1, (int)(width * percent / 100) - label.Margin.Horizontal - 2), 0);
        }
    }
}
