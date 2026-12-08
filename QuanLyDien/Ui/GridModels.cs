namespace QuanLyDien.Ui;

internal sealed record GridColumn(string Header, string Format = "", float Weight = 100, bool Badge = false)
{
    public static implicit operator GridColumn(string header) => new(header);
}

internal sealed record GridOption(object Key, string Label)
{
    public override string ToString() => Label;
}

internal sealed record DetailField(string Label, string? Value);
internal sealed record DetailTable(string[] Headers, string[][] Rows);
internal sealed record DetailSection(string Name, DetailField[] Fields, DetailTable? Table = null);
internal sealed record RecordDetails(string Title, string Subtitle, string Status, DetailField? Highlight, DetailSection[] Sections)
{
    internal IEnumerable<string?> SearchTerms()
    {
        yield return Title;
        yield return Subtitle;
        yield return Status;
        yield return Highlight?.Value;
        foreach (var section in Sections)
        {
            foreach (var field in section.Fields)
                yield return field.Value;
            if (section.Table is not null)
                foreach (var row in section.Table.Rows)
                    foreach (var value in row)
                        yield return value;
        }
    }
}
