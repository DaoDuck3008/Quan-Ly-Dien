namespace QuanLyDien.Ui;

internal static class Theme
{
    internal static readonly Color Blue = Color.FromArgb(36, 89, 197);
    internal static readonly Color Navy = Color.FromArgb(20, 43, 75);
    internal static readonly Color Canvas = Color.FromArgb(243, 247, 253);
    internal static readonly Color Muted = Color.FromArgb(72, 92, 120);
    internal static readonly Color Border = Color.FromArgb(208, 221, 238);
    internal static readonly Color SoftBlue = Color.FromArgb(222, 235, 254);
    internal static Button Button(string text, bool primary = false)
    {
        var button = new Button { Text = text, AutoSize = true, MinimumSize = new Size(96, 36),
            Padding = new Padding(10, 0, 10, 0), FlatStyle = FlatStyle.Flat,
            BackColor = primary ? Blue : Color.White, ForeColor = primary ? Color.White : Navy };
        button.FlatAppearance.BorderColor = primary ? Blue : Border;
        return button;
    }
}
