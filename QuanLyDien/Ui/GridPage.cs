using SqlException = Microsoft.Data.SqlClient.SqlException;
using System.Globalization;

namespace QuanLyDien.Ui;

internal sealed record GridAction(string Label, Action Run, bool Primary = false);
internal sealed record GridRow(object Item, object?[] Cells, RecordDetails Details, GridAction[] Actions,
    GridOption[]? Routes = null);

internal sealed partial class GridPage : UserControl
{
    private sealed record Filter(ComboBox Control, GridOption All, Func<GridRow, IEnumerable<GridOption>> Options);

    private const int DefaultPageSize = 25;
    private readonly List<Filter> configuredFilters = [];
    private Func<IEnumerable<GridRow>>? source;
    private GridRow[] records = [];
    private GridRow? displayedRow;
    private int pageIndex, sortColumn = -1;
    private bool descending, updating;
    private GridColumn[] columns = [];

    internal event Action<GridRow?>? SelectionChanged;
    internal GridRow? SelectedRow => displayedRow;

    public GridPage()
    {
        InitializeComponent();
        grid.CurrentCellChanged += (_, _) => { if (!updating) RefreshSelection(); };
        search.TextChanged += (_, _) => CriteriaChanged();
        pageSize.SelectedIndexChanged += (_, _) => CriteriaChanged();
        previous.Click += (_, _) => { pageIndex--; RenderRows(); };
        next.Click += (_, _) => { pageIndex++; RenderRows(); };
        grid.ColumnHeaderMouseClick += (_, e) =>
        {
            if (e.Button != MouseButtons.Left || e.ColumnIndex < 0) return;
            SetOrder(e.ColumnIndex, sortColumn == e.ColumnIndex && !descending);
        };
        grid.CellPainting += PaintStatusCell;
        detailStatus.Paint += (_, e) => StatusBadge.Paint(e.Graphics, detailStatus.ClientRectangle,
            displayedRow?.Details.Status ?? "", Font, false);
        detailScroll.ClientSizeChanged += (_, _) => ResizeDetail();
    }

    internal GridPage(string title, string searchHint, GridColumn[] columns, Func<IEnumerable<GridRow>> source,
        params GridAction[] global) : this()
    {
        heading.Text = title;
        search.PlaceholderText = $"Tìm theo {searchHint}";
        search.AccessibleName = search.PlaceholderText;
        search.Width = Math.Max(search.Width, TextRenderer.MeasureText(search.PlaceholderText, search.Font).Width + 20);
        this.columns = columns;
        foreach (var definition in columns)
        {
            var column = new DataGridViewTextBoxColumn
            {
                HeaderText = definition.Header,
                SortMode = DataGridViewColumnSortMode.Programmatic,
                MinimumWidth = definition.Badge ? Math.Max(150, (int)definition.Weight) : (int)definition.Weight
            };
            column.DefaultCellStyle.Format = definition.Format;
            column.DefaultCellStyle.NullValue = "—";
            if (definition.Format == "N0")
                column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            grid.Columns.Add(column);
        }
        this.source = source;
        foreach (var action in global)
            footerActions.Controls.Add(ActionButton(action));
        var refresh = Theme.Button("Làm mới");
        refresh.Click += (_, _) => Reload();
        footerActions.Controls.Add(refresh);
        filters.Controls.Add(CreateSortButton());
        var reset = Theme.Button("Đặt lại");
        reset.Click += (_, _) => ResetCriteria();
        filters.Controls.Add(reset);
        Reload();
    }

    private Button CreateSortButton()
    {
        var button = Theme.Button("Sắp xếp ▾");
        var menu = new ContextMenuStrip();
        button.ContextMenuStrip = menu;
        button.Disposed += (_, _) => menu.Dispose();
        var newest = new ToolStripMenuItem("Mới nhất trước");
        newest.Click += (_, _) => SetOrder(-1, false);
        menu.Items.Add(newest);
        menu.Items.Add(new ToolStripSeparator());

        var orders = new List<(int Column, bool Descending, ToolStripMenuItem Option)>();
        for (int i = 0; i < columns.Length; i++)
        {
            int column = i;
            var byColumn = new ToolStripMenuItem(columns[i].Header);
            foreach (bool reverse in new[] { false, true })
            {
                var option = new ToolStripMenuItem(reverse ? "Giảm dần" : "Tăng dần");
                option.Click += (_, _) => SetOrder(column, reverse);
                byColumn.DropDownItems.Add(option);
                orders.Add((column, reverse, option));
            }
            menu.Items.Add(byColumn);
        }

        menu.Opening += (_, _) =>
        {
            newest.Checked = sortColumn < 0;
            foreach (var order in orders)
                order.Option.Checked = sortColumn == order.Column && descending == order.Descending;
        };
        button.Click += (_, _) => menu.Show(button, new Point(0, button.Height));
        return button;
    }

    private void SetOrder(int column, bool reverse)
    {
        sortColumn = column;
        descending = reverse;
        CriteriaChanged();
    }

    /// <summary>Đặt một khối tổng quan (biểu đồ...) giữa bộ lọc và bảng, chiếm <paramref name="share"/>% chiều cao còn lại.</summary>
    internal void SetOverview(Control overview, float share)
    {
        layout.SuspendLayout();
        layout.RowCount = 5;
        layout.RowStyles[2] = new RowStyle(SizeType.Percent, 100 - share);
        layout.RowStyles.Insert(2, new RowStyle(SizeType.Percent, share));
        layout.SetRow(footer, 4);
        layout.SetRow(split, 3);
        overview.Dock = DockStyle.Fill;
        overview.Margin = new Padding(0, 0, 0, 8);
        layout.Controls.Add(overview, 0, 2);
        layout.ResumeLayout();
    }

    /// <summary>Chọn dòng đang hiển thị có Item bằng <paramref name="item"/>.</summary>
    internal bool SelectItem(object item)
    {
        foreach (DataGridViewRow row in grid.Rows)
        {
            if (row.Tag is GridRow data && Equals(data.Item, item))
            {
                grid.CurrentCell = row.Cells[0];
                return true;
            }
        }
        return false;
    }

    internal void FilterColumn(string label, int column) => AddFilter(label, row =>
        row.Cells[column] is { } value ? [new(value, FormatValue(value, columns[column].Format))] : []);

    internal void FilterRoutes() => AddFilter("Tất cả tuyến", row => row.Routes ?? []);

    internal void AddFilter(string allLabel, Func<GridRow, IEnumerable<GridOption>> options)
    {
        var control = new ComboBox { Width = 142, DropDownWidth = 235, DropDownStyle = ComboBoxStyle.DropDownList,
            AccessibleName = allLabel };
        var filter = new Filter(control, new(new object(), allLabel), options);
        configuredFilters.Add(filter);
        filters.Controls.Add(control);
        filters.Controls.SetChildIndex(control, filters.Controls.Count - 3);
        PopulateFilter(filter);
        control.SelectedIndexChanged += (_, _) => CriteriaChanged();
    }

    private void PopulateFilter(Filter filter)
    {
        var current = filter.Control.SelectedIndex > 0 ? filter.Control.SelectedItem as GridOption : null;
        var options = records.SelectMany(filter.Options).DistinctBy(option => option.Key).ToList();
        if (current is not null && options.All(option => !Equals(option.Key, current.Key)))
            options.Add(current);
        filter.Control.BeginUpdate();
        filter.Control.Items.Clear();
        filter.Control.Items.Add(filter.All);
        filter.Control.Items.AddRange(options.OrderBy(option => option.Label, StringComparer.CurrentCultureIgnoreCase).ToArray());
        filter.Control.SelectedIndex = current is null ? 0 : Enumerable.Range(1, options.Count)
            .First(index => Equals(((GridOption)filter.Control.Items[index]!).Key, current.Key));
        filter.Control.EndUpdate();
    }

    private void ResetCriteria()
    {
        updating = true;
        search.Clear();
        sortColumn = -1;
        descending = false;
        pageSize.SelectedItem = DefaultPageSize;
        foreach (var filter in configuredFilters)
        {
            filter.Control.SelectedIndex = 0;
            PopulateFilter(filter);
        }
        updating = false;
        CriteriaChanged();
    }

    private void CriteriaChanged()
    {
        if (updating) return;
        pageIndex = 0;
        RenderRows();
    }

    private void Reload()
    {
        if (source is null) return;
        try { records = source().ToArray(); }
        catch (SqlException error)
        {
            MessageBox.Show(this, SqlReadError(error),
                "EVN", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        updating = true;
        foreach (var filter in configuredFilters)
            PopulateFilter(filter);
        updating = false;
        RenderRows();
    }

    private static string SqlReadError(SqlException error) => error.Number switch
    {
        207 or 208 => "Cấu trúc CSDL chưa khớp với ứng dụng (thiếu bảng hoặc cột). "
            + "Chạy cập nhật CSDL theo database/README.md rồi chọn Làm mới.",
        229 => "Tài khoản SQL chưa đủ quyền đọc dữ liệu. Kiểm tra cấp quyền theo database/README.md.",
        _ => $"Không đọc được dữ liệu SQL Server (mã lỗi {error.Number}). Kiểm tra kết nối rồi chọn Làm mới."
    };

    private void RenderRows()
    {
        var selected = (grid.CurrentRow?.Tag as GridRow)?.Item;
        string query = search.Text.Trim();
        var choices = configuredFilters.Where(filter => filter.Control.SelectedIndex > 0)
            .Select(filter => (filter.Options, ((GridOption)filter.Control.SelectedItem!).Key)).ToArray();
        IEnumerable<GridRow> matching = records.Where(row =>
            choices.All(choice => choice.Options(row).Any(option => Equals(option.Key, choice.Key)))
            && (query.Length == 0 || Matches(row, query)));
        if (sortColumn >= 0)
        {
            var comparer = Comparer<object?>.Create(CompareValues);
            matching = descending ? matching.OrderByDescending(row => row.Cells[sortColumn], comparer)
                : matching.OrderBy(row => row.Cells[sortColumn], comparer);
        }
        var results = matching.ToArray();
        int size = pageSize.SelectedItem is int value ? value : DefaultPageSize;
        int pages = Math.Max(1, (results.Length + size - 1) / size);
        pageIndex = Math.Clamp(pageIndex, 0, pages - 1);

        updating = true;
        grid.SuspendLayout();
        grid.Rows.Clear();
        DataGridViewRow? match = null;
        foreach (var row in results.Skip(pageIndex * size).Take(size))
        {
            int index = grid.Rows.Add(row.Cells.Select(value => value ?? DBNull.Value).ToArray());
            var gridRow = grid.Rows[index];
            gridRow.Tag = row;
            if (Equals(selected, row.Item)) match = gridRow;
        }
        if (grid.Rows.Count > 0)
            grid.CurrentCell = (match ?? grid.Rows[0]).Cells[0];
        for (int i = 0; i < grid.Columns.Count; i++)
            grid.Columns[i].HeaderCell.SortGlyphDirection = i != sortColumn ? SortOrder.None
                : descending ? SortOrder.Descending : SortOrder.Ascending;
        grid.ResumeLayout();
        updating = false;

        count.Text = results.Length == 0 ? "0 bản ghi"
            : $"{pageIndex * size + 1}–{pageIndex * size + grid.Rows.Count} / {results.Length}";
        pageNumber.Text = $"Trang {pageIndex + 1}/{pages}";
        previous.Enabled = pageIndex > 0;
        next.Enabled = pageIndex + 1 < pages;
        RefreshSelection();
    }

    private bool Matches(GridRow row, string query)
    {
        var values = row.Cells.Select((value, index) => FormatValue(value, columns[index].Format));
        var compare = CultureInfo.CurrentCulture.CompareInfo;
        return values.Concat(row.Details.SearchTerms()).Any(value => value is not null &&
            compare.IndexOf(value, query, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0);
    }

    private static string FormatValue(object? value, string format) => value is IFormattable formatted && format.Length > 0
        ? formatted.ToString(format, CultureInfo.CurrentCulture)
        : Convert.ToString(value, CultureInfo.CurrentCulture) ?? "";

    private static int CompareValues(object? left, object? right)
    {
        if (left is null) return right is null ? 0 : -1;
        if (right is null) return 1;
        if (left is string a && right is string b) return StringComparer.CurrentCultureIgnoreCase.Compare(a, b);
        return left is IComparable value ? value.CompareTo(right) : 0;
    }

    private void PaintStatusCell(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0 || !columns[e.ColumnIndex].Badge
            || e.FormattedValue is not string text || text.Length == 0 || e.Graphics is null) return;
        e.Paint(e.ClipBounds, e.PaintParts & ~DataGridViewPaintParts.ContentForeground);
        var bounds = e.CellBounds;
        bounds.Inflate(-6, -3);
        StatusBadge.Paint(e.Graphics, bounds, text, e.CellStyle?.Font ?? Font, true);
        e.Handled = true;
    }

    private Button ActionButton(GridAction action)
    {
        var button = Theme.Button(action.Label, action.Primary);
        button.Click += (_, _) =>
        {
            try { action.Run(); }
            catch (SqlException error)
            {
                MessageBox.Show(this, SqlReadError(error),
                    "EVN", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            Reload();
        };
        return button;
    }
}
