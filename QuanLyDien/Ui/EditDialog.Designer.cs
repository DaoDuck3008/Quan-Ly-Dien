namespace QuanLyDien.Ui;

partial class EditDialog
{
    private FlowLayoutPanel fields = null!;
    private Label heading = null!;
    private Label message = null!;
    private Button saveButton = null!;

    private void InitializeComponent()
    {
        Font = new Font("Segoe UI", 10);
        ForeColor = Theme.Navy;
        BackColor = Color.White;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        heading = new Label { Dock = DockStyle.Top, Height = 55, Padding = new Padding(20, 0, 0, 0),
            BackColor = Theme.Canvas, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 15, FontStyle.Bold) };
        fields = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(20, 10, 20, 0),
            FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true };
        var actions = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 48, FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0, 0, 14, 0) };
        message = new Label { Dock = DockStyle.Bottom, Height = 64, ForeColor = Color.Firebrick, Padding = new Padding(20, 0, 20, 0) };
        saveButton = Theme.Button("Lưu", true);
        var cancel = Theme.Button("Hủy");
        cancel.DialogResult = DialogResult.Cancel;
        AcceptButton = saveButton;
        CancelButton = cancel;
        actions.Controls.AddRange([saveButton, cancel]);
        Controls.AddRange([fields, message, actions, heading]);
    }
}
