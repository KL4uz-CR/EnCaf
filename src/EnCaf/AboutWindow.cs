namespace EnCaf;

internal sealed class AboutWindow : Form
{
    private static readonly Color Plate = Color.FromArgb(29, 31, 33);
    private readonly Bitmap logo = LoadLogo();
    private readonly Font titleFont = new("Segoe UI", 17, FontStyle.Bold);
    private readonly Font bodyFont = new("Segoe UI", 10);

    public AboutWindow(UiText text)
    {
        bool highContrast = SystemInformation.HighContrast;
        Text = text[TextKey.About] + " · EnCaf";
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        FormBorderStyle = highContrast ? FormBorderStyle.FixedDialog : FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        ShowIcon = false;
        MinimizeBox = false;
        MaximizeBox = false;
        DoubleBuffered = true;
        Font = bodyFont;
        ClientSize = new Size(360, 243);

        var content = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            Padding = new Padding(14, 15, 14, 12)
        };
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 82));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 37));

        var picture = new PictureBox
        {
            BackColor = Color.Transparent,
            Image = logo,
            Size = new Size(280, 80),
            SizeMode = PictureBoxSizeMode.Zoom,
            Anchor = AnchorStyles.None,
            Margin = Padding.Empty,
            AccessibleName = "KLZ Works"
        };
        var version = typeof(AboutWindow).Assembly.GetName().Version?.ToString(3);
        content.Controls.Add(picture, 0, 0);
        content.Controls.Add(Caption($"EnCaf  {version}", titleFont), 0, 1);
        content.Controls.Add(Caption(text[TextKey.AboutDescription], bodyFont), 0, 2);

        var close = new Button
        {
            Text = text[TextKey.Close], Size = new Size(96, 32),
            Anchor = AnchorStyles.None, DialogResult = DialogResult.OK, Margin = Padding.Empty
        };
        if (!highContrast)
        {
            close.FlatStyle = FlatStyle.Flat;
            close.UseVisualStyleBackColor = false;
            close.BackColor = Color.FromArgb(38, 67, 66);
            close.ForeColor = Color.WhiteSmoke;
            close.FlatAppearance.BorderColor = Color.FromArgb(88, 157, 147);
            close.FlatAppearance.MouseOverBackColor = Color.FromArgb(45, 85, 82);
        }
        content.Controls.Add(close, 0, 4);
        AcceptButton = close;
        CancelButton = close;
        Finish.AddFrame(this, content);

        if (!highContrast)
        {
            content.BackColor = Plate;
            content.ForeColor = Color.FromArgb(241, 242, 241);
            content.SizeChanged += (_, _) => RoundPlate();
            RoundPlate();
            WindowChrome.Apply(this, content, picture);

            void RoundPlate()
            {
                if (content.Width < 20 || content.Height < 20) return;
                using var outline = BrushedMetal.Outline(content.ClientRectangle, 10 * DeviceDpi / 96f);
                var previous = content.Region;
                content.Region = new Region(outline);
                previous?.Dispose();
            }
        }
    }

    private static Label Caption(string text, Font font) => new()
    {
        Text = text,
        Font = font,
        BackColor = Color.Transparent,
        Dock = DockStyle.Fill,
        TextAlign = ContentAlignment.MiddleCenter,
        Margin = Padding.Empty
    };

    private static Bitmap LoadLogo()
    {
        using var resource = typeof(AboutWindow).Assembly.GetManifestResourceStream("EnCaf.KlzWorks.png")
            ?? throw new InvalidOperationException("The KLZ Works logo resource is missing.");
        using var image = Image.FromStream(resource);
        return new Bitmap(image);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing) return;
        logo.Dispose();
        titleFont.Dispose();
        bodyFont.Dispose();
    }
}
