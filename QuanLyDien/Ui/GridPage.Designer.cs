namespace QuanLyDien.Ui;

partial class GridPage
{
    private DataGridView grid = null!;
    private Label heading = null!, count = null!, pageNumber = null!;
    private TextBox search = null!;
    private ComboBox pageSize = null!;
    private Button previous = null!, next = null!;
    private Label detailTitle = null!, detailSubtitle = null!;
    private Panel detailStatus = null!, detailScroll = null!;
    private TableLayoutPanel detailStack = null!;
    private FlowLayoutPanel filters = null!, footerActions = null!, selectionActions = null!;
    private TableLayoutPanel layout = null!;
    private SplitContainer split = null!;
    private Panel footer = null!;

    private void InitializeComponent()
    {
        heading = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", 21, FontStyle.Bold), ForeColor = Theme.Navy };
        search = new TextBox { Width = 205, PlaceholderText = "Tìm trong danh sách...", BorderStyle = BorderStyle.FixedSingle };
        filters = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, Padding = new Padding(0, 4, 0, 6) };
        filters.Controls.Add(search);
        grid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, RowHeadersVisible = false,
            AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false, MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Color.White, GridColor = Theme.Border, BorderStyle = BorderStyle.FixedSingle,
            EnableHeadersVisualStyles = false, ColumnHeadersHeight = 42 };
        grid.RowTemplate.Height = 38;
        grid.ColumnHeadersDefaultCellStyle.BackColor = Theme.SoftBlue;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Theme.Navy;
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10, FontStyle.Bold);
        grid.DefaultCellStyle.SelectionBackColor = Theme.SoftBlue;
        grid.DefaultCellStyle.SelectionForeColor = Theme.Navy;
        grid.DefaultCellStyle.Padding = new Padding(5, 0, 5, 0);
        grid.AlternatingRowsDefaultCellStyle.BackColor = Theme.Canvas;

        var side = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
        var header = new Panel { Dock = DockStyle.Top, Height = 78, BackColor = Theme.Canvas, Padding = new Padding(16, 8, 16, 6) };
        detailTitle = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Theme.Navy,
            Font = new Font("Segoe UI", 16, FontStyle.Bold), AutoEllipsis = true };
        detailSubtitle = new Label { Dock = DockStyle.Bottom, Height = 24, ForeColor = Theme.Muted,
            TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
        detailStatus = new Panel { Dock = DockStyle.Top, Height = 35, Padding = new Padding(0, 0, 0, 5), Visible = false };

        detailStack = new TableLayoutPanel { ColumnCount = 1, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Location = new Point(15, 10), Padding = new Padding(0, 0, 0, 12) };
        detailStack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        detailScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        detailScroll.Controls.Add(detailStack);
        header.Controls.AddRange([detailTitle, detailSubtitle]);
        var statusStrip = new Panel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(16, 0, 12, 0), BackColor = Theme.Canvas };
        statusStrip.Controls.Add(detailStatus);
        selectionActions = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, WrapContents = true,
            Padding = new Padding(10, 5, 7, 5), BackColor = Theme.Canvas, Visible = false };
        side.Controls.AddRange([detailScroll, selectionActions, statusStrip, header]);

        split = new SplitContainer { Dock = DockStyle.Fill, Size = new Size(1000, 400),
            Panel1MinSize = 345, Panel2MinSize = 260, SplitterDistance = 675, SplitterWidth = 8,
            FixedPanel = FixedPanel.Panel2, BackColor = Theme.Border };
        bool userSized = false;
        split.SplitterMoving += (_, _) => userSized = true;
        split.SizeChanged += (_, _) =>
        {
            if (userSized || split.Width < 650) return;
            int detailWidth = Math.Clamp((int)(split.Width * .31), 300, 490);
            split.SplitterDistance = Math.Max(split.Panel1MinSize, split.Width - detailWidth - split.SplitterWidth);
        };
        split.Panel1.Controls.Add(grid);
        split.Panel2.Controls.Add(side);

        count = FooterLabel(100);
        pageNumber = FooterLabel(82);
        previous = Theme.Button("‹"); previous.MinimumSize = new Size(33, 32); previous.AccessibleName = "Trang trước";
        next = Theme.Button("›"); next.MinimumSize = new Size(33, 32); next.AccessibleName = "Trang sau";
        pageSize = new ComboBox { Width = 61, DropDownStyle = ComboBoxStyle.DropDownList, AccessibleName = "Số dòng mỗi trang",
            Margin = new Padding(4, 8, 0, 3) };
        pageSize.Items.AddRange([10, 25, 50]);
        pageSize.SelectedItem = DefaultPageSize;
        var pager = new FlowLayoutPanel { Dock = DockStyle.Left, AutoSize = true, WrapContents = false, Padding = new Padding(0, 2, 0, 0) };
        pager.Controls.AddRange([count, previous, pageNumber, next, pageSize, FooterLabel(85, "dòng/trang")]);
        footerActions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false };
        footer = new Panel { Dock = DockStyle.Fill };
        footer.Controls.AddRange([footerActions, pager]);

        layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(18, 8, 18, 9),
            ColumnCount = 1, RowCount = 4 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 49));
        layout.Controls.Add(heading, 0, 0);
        layout.Controls.Add(filters, 0, 1);
        layout.Controls.Add(split, 0, 2);
        layout.Controls.Add(footer, 0, 3);
        Controls.Add(layout);
    }

    private static Label FooterLabel(int width, string text = "") => new()
    {
        Width = width, Height = 36, Text = text, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Theme.Muted
    };
}
