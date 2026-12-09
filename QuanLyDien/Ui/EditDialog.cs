namespace QuanLyDien.Ui;

internal sealed record Input(string Label, string Value = "", string[]? Choices = null, bool Secret = false,
    bool RequireSelection = false);

internal sealed partial class EditDialog : Form
{
    private readonly List<Control> editors = [];
    public EditDialog() => InitializeComponent();

    internal static bool Open(IWin32Window owner, string title, Input[] inputs, Func<string[], string?> save)
    {
        using var form = new EditDialog { Text = title };
        form.heading.Text = title;
        foreach (var input in inputs)
        {
            Control editor;
            if (input.Choices is { } choices)
            {
                var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
                combo.Items.AddRange(choices);
                combo.SelectedItem = input.Value;
                if (combo.SelectedIndex < 0 && choices.Length > 0 && !input.RequireSelection) combo.SelectedIndex = 0;
                editor = combo;
            }
            else
                editor = new TextBox { Text = input.Value, BorderStyle = BorderStyle.FixedSingle, UseSystemPasswordChar = input.Secret };
            editor.Width = 420;
            editor.AccessibleName = input.Label;
            editor.Margin = new Padding(0, 2, 0, 10);
            form.fields.Controls.Add(new Label { Text = input.Label, AutoSize = true, Margin = Padding.Empty });
            form.fields.Controls.Add(editor);
            form.editors.Add(editor);
        }
        form.ClientSize = new Size(475, Math.Min(620, 161 + inputs.Length * 62));
        form.saveButton.Click += (_, _) =>
        {
            for (int i = 0; i < inputs.Length; i++)
                if (inputs[i].RequireSelection && form.editors[i] is ComboBox { SelectedIndex: < 0 } choice)
                {
                    form.message.Text = $"Vui lòng chọn {inputs[i].Label.ToLowerInvariant()}.";
                    form.fields.ScrollControlIntoView(choice);
                    choice.Focus();
                    return;
                }
            string? error = save(form.editors.Select(editor => editor.Text.Trim()).ToArray());
            if (error is not null)
            {
                form.message.Text = error;
                return;
            }
            form.DialogResult = DialogResult.OK;
        };
        return form.ShowDialog(owner) == DialogResult.OK;
    }
}
