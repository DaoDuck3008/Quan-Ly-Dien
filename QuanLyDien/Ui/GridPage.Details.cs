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

        // Dựng toàn bộ khung chi tiết trong một lần: tắt vẽ và tạm dừng bố cục cho đến khi xong,
        // để các bảng lồng nhau không phải tính lại kích thước sau mỗi Label được thêm vào.
        using (new RedrawSuspension(detailScroll))
        {
            stacking = true;
            var old = detailStack.Controls.Cast<Control>().ToArray();
            detailStack.Controls.Clear();
            foreach (Control control in old)
                control.Dispose();
            detailStack.Width = DetailWidth();

            var blocks = new List<TableLayoutPanel>();
            if (detail?.Highlight is { } highlight)
            {
                var card = DetailLayout(100);
                card.BackColor = Theme.Canvas;
                card.Padding = new Padding(12, 8, 12, 8);
                card.Margin = new Padding(0, 0, 0, 12);
                AddDetailLabel(card, highlight.Label, 0, 0, Theme.Muted);
                AddDetailLabel(card, highlight.Value, 0, 1, Theme.Blue, highlightFont);
                blocks.Add(card);
            }
            if (detail is not null)
                foreach (var section in detail.Sections)
                    blocks.Add(BuildSection(section));

            foreach (var block in blocks)
            {
                // Khối được xếp tay theo chiều dọc; ghim độ rộng để nó chỉ tự tính chiều cao.
                block.Dock = DockStyle.None;
                PinWidth(block);
                ResumeDetailLayout(block);
                detailStack.Controls.Add(block);
                block.SizeChanged += (_, _) => StackDetail();
            }
            stacking = false;
            StackDetail();
            detailScroll.AutoScrollPosition = Point.Empty;
        }

        foreach (Control control in selectionActions.Controls.Cast<Control>().ToArray())
            control.Dispose();
        if (row is not null)
            foreach (var action in row.Actions)
                selectionActions.Controls.Add(ActionButton(action));
        selectionActions.Visible = selectionActions.Controls.Count > 0;
    }

    private bool stacking;

    private int DetailWidth() => Math.Max(1, detailScroll.ClientSize.Width - 30 - SystemInformation.VerticalScrollBarWidth);

    private void PinWidth(Control block)
    {
        int width = Math.Max(1, detailStack.Width - detailStack.Padding.Horizontal - block.Margin.Horizontal);
        if (block.MinimumSize.Width == width && block.MaximumSize.Width == width) return;
        block.MinimumSize = new Size(width, 0);
        block.MaximumSize = new Size(width, 0);
    }

    /// <summary>
    /// Xếp các khối chi tiết từ trên xuống theo chiều cao mà mỗi khối tự tính.
    /// Khung tổng không tự đo lại nội dung, nên không phải đo lại toàn bộ chữ bên trong mỗi lần.
    /// </summary>
    private void StackDetail()
    {
        if (stacking) return;
        stacking = true;
        int y = detailStack.Padding.Top;
        foreach (Control block in detailStack.Controls)
        {
            PinWidth(block);
            y += block.Margin.Top;
            var location = new Point(detailStack.Padding.Left + block.Margin.Left, y);
            if (block.Location != location) block.Location = location;
            y += block.Height + block.Margin.Bottom;
        }
        int height = y + detailStack.Padding.Bottom;
        if (detailStack.Height != height) detailStack.Height = height;
        stacking = false;
    }

    private void ResizeDetail()
    {
        int width = DetailWidth();
        if (detailStack.Width == width) return;
        detailStack.Width = width;
        StackDetail();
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
        // Bố cục được bật lại một lần trong ResumeDetailLayout, sau khi đã thêm hết Label.
        panel.SuspendLayout();
        foreach (float width in widths)
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, width));
        panel.SizeChanged += (_, _) => ResizeLabels(panel);
        return panel;
    }

    /// <summary>Bật lại bố cục cho một khối và các bảng con của nó, từ trong ra ngoài.</summary>
    private static void ResumeDetailLayout(TableLayoutPanel panel)
    {
        foreach (var child in panel.Controls.OfType<TableLayoutPanel>())
            ResumeDetailLayout(child);
        panel.ResumeLayout(false);
        panel.PerformLayout();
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
        // Chiều cao đổi (do chữ xuống dòng) cũng gọi SizeChanged, nhưng độ rộng tối đa của Label
        // chỉ phụ thuộc chiều ngang; bỏ qua để không tạo vòng tính lại bố cục.
        if (width <= 0 || layout.Tag is int last && last == width) return;
        layout.Tag = width;
        foreach (Label label in layout.Controls.OfType<Label>())
        {
            int column = layout.GetColumn(label);
            int span = layout.GetColumnSpan(label);
            float percent = 0;
            for (int i = column; i < column + span; i++)
                percent += layout.ColumnStyles[i].Width;
            var size = new Size(Math.Max(1, (int)(width * percent / 100) - label.Margin.Horizontal - 2), 0);
            if (label.MaximumSize != size)
                label.MaximumSize = size;
        }
    }

    /// <summary>Tắt vẽ lại một control trong lúc dựng nội dung, rồi vẽ một lần khi xong.</summary>
    private sealed class RedrawSuspension : IDisposable
    {
        private const int SetRedraw = 0x000B;
        private readonly Control control;

        internal RedrawSuspension(Control control)
        {
            this.control = control;
            if (control.IsHandleCreated)
                SendMessage(control.Handle, SetRedraw, IntPtr.Zero, IntPtr.Zero);
        }

        public void Dispose()
        {
            if (!control.IsHandleCreated) return;
            SendMessage(control.Handle, SetRedraw, (IntPtr)1, IntPtr.Zero);
            control.Invalidate(true);
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);
    }
}
