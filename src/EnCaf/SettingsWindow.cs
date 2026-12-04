namespace EnCaf;

internal sealed class SettingsWindow : Form
{
    public SettingsWindow(TrayApp app, bool startsWithWindows)
    {
        var text = app.Text;
        var current = app.Settings;
        Text = $"{text[TextKey.Settings]} · EnCaf";
        Font = new Font("Segoe UI", 10, FontStyle.Bold);
        AutoScaleMode = AutoScaleMode.Dpi;
        FormBorderStyle = SystemInformation.HighContrast ? FormBorderStyle.FixedDialog : FormBorderStyle.None;
        ClientSize = new Size(SystemInformation.HighContrast ? 430 : 416, 370);
        MinimumSize = new Size(330, 270);
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        MinimizeBox = false;
        MaximizeBox = false;

        var actions = new FlowLayoutPanel
        {
            AutoSize = true, Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false, Padding = new Padding(12, 6, 12, 12)
        };
        var cancel = new MetalButton { Text = text[TextKey.Cancel], Width = 145, Height = 42, DialogResult = DialogResult.Cancel };
        var save = new MetalButton { Text = text[TextKey.Save], Width = 145, Height = 42 };
        actions.Controls.AddRange([cancel, save]);
        AcceptButton = save;
        CancelButton = cancel;

        var viewport = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        var body = new TableLayoutPanel { AutoSize = true, Dock = DockStyle.Top, ColumnCount = 1, Padding = new Padding(18) };
        viewport.Controls.Add(body);
        var content = new Panel { Dock = DockStyle.Fill };
        content.Controls.Add(viewport);
        content.Controls.Add(actions);
        Finish.AddFrame(this, content, showOuterFrame: false);
        BrushedMetal.Apply(body, MetalSurface.Chassis);
        BrushedMetal.Apply(actions, MetalSurface.Recess);

        var brand = new SessionBrand { Size = new Size(288, 66), Margin = new Padding(4, 0, 0, 5) };
        brand.SetActive(app.IsKeepingAwake);
        var title = new TableLayoutPanel
        {
            ColumnCount = 2, BackColor = Color.Transparent, Dock = DockStyle.Top, Height = 70,
            Margin = Padding.Empty
        };
        title.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        title.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        title.Controls.Add(brand, 0, 0);
        if (!SystemInformation.HighContrast)
        {
            var close = new MetalButton
            {
                Text = "×", AccessibleName = text[TextKey.Close], Width = 41, Height = 33,
                Anchor = AnchorStyles.Top | AnchorStyles.Right, DialogResult = DialogResult.Cancel
            };
            title.Controls.Add(close, 1, 0);
            WindowChrome.Apply(this, title, brand);
        }
        body.Controls.Add(title);
        body.Controls.Add(new SettingsHeading
        {
            Text = text[TextKey.Settings], BackColor = Color.Transparent, TextAlign = ContentAlignment.MiddleCenter,
            AutoSize = false, Height = 40, Dock = DockStyle.Top, Margin = new Padding(3, 0, 3, 9)
        });

        bool use12Hours = current.Use12HourClock;
        var formatRow = new FlowLayoutPanel
        {
            BackColor = Color.Transparent, AutoSize = true, WrapContents = false, Margin = new Padding(3, 0, 3, 6)
        };
        BrushedMetal.Apply(formatRow, MetalSurface.Recess);
        var formatLabel = new Label
        {
            Text = text[TextKey.ClockFormat], AutoSize = true, BackColor = Color.Transparent, Margin = new Padding(8, 11, 10, 3)
        };
        var twelve = new MetalButton { Text = "12 h", Width = 67, Height = 36 };
        var twentyFour = new MetalButton { Text = "24 h", Width = 67, Height = 36 };
        twelve.Click += (_, _) => SelectFormat(true);
        twentyFour.Click += (_, _) => SelectFormat(false);
        formatRow.Controls.AddRange([formatLabel, twelve, twentyFour]);
        body.Controls.Add(formatRow);
        SelectFormat(use12Hours);

        var language = AddChoice(TextKey.Language, UiText.LanguageNames, text.LanguageIndex);
        var theme = AddChoice(TextKey.Theme, [text[TextKey.System], text[TextKey.Light], text[TextKey.Dark]], (int)current.Theme);
        var display = AddCheck(TextKey.KeepDisplay, current.KeepDisplay);
        var battery = AddCheck(TextKey.PauseBattery, current.PauseOnBattery);
        var notify = AddCheck(TextKey.Notify, current.NotifyOnExpiry);
        var startup = AddCheck(TextKey.Startup, startsWithWindows);
        var startActive = AddCheck(TextKey.StartActive, startsWithWindows && current.StartActiveWithWindows);
        startActive.Margin = new Padding(22, startActive.Margin.Top, startActive.Margin.Right, startActive.Margin.Bottom);
        startActive.Enabled = startup.Checked;
        startup.CheckedChanged += (_, _) => startActive.Enabled = startup.Checked;

        Load += (_, _) =>
        {
            PerformLayout();
            var area = Screen.FromControl(this).WorkingArea;
            int frameHeight = Height - ClientSize.Height;
            int contentHeight = body.Height + actions.Height + Padding.Vertical;
            ClientSize = new Size(ClientSize.Width, Math.Min(contentHeight, area.Height - frameHeight));
            int centerY = Owner is { } owner ? owner.Top + owner.Height / 2 : area.Top + area.Height / 2;
            Top = Math.Max(area.Top, Math.Min(centerY - Height / 2, area.Bottom - Height));
        };

        save.Click += (_, _) =>
        {
            var updated = new Preferences
            {
                Language = UiText.LanguageCodes[language.SelectedIndex],
                Theme = (AppTheme)theme.SelectedIndex,
                Use12HourClock = use12Hours,
                StartActiveWithWindows = startup.Checked && startActive.Checked,
                KeepDisplay = display.Checked,
                PauseOnBattery = battery.Checked,
                NotifyOnExpiry = notify.Checked
            };
            try
            {
                app.SaveSettings(updated, startup.Checked);
                DialogResult = DialogResult.OK;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                MessageBox.Show(this, text[TextKey.SaveError], Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };

        void SelectFormat(bool value)
        {
            use12Hours = value;
            twelve.SetSelected(value);
            twentyFour.SetSelected(!value);
        }

        ComboBox AddChoice(TextKey key, string[] options, int selected)
        {
            body.Controls.Add(new Label { Text = text[key], BackColor = Color.Transparent, AutoSize = true });
            var choice = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 265, BackColor = SystemInformation.HighContrast ? SystemColors.Window : Color.FromArgb(246, 248, 248), ForeColor = SystemInformation.HighContrast ? SystemColors.WindowText : Color.FromArgb(20, 23, 24), AccessibleName = text[key] };
            choice.Items.AddRange(options);
            choice.SelectedIndex = selected;
            body.Controls.Add(choice);
            return choice;
        }

        CheckBox AddCheck(TextKey key, bool value)
        {
            var check = new CheckBox { Text = text[key], BackColor = Color.Transparent, AutoSize = true, Checked = value };
            body.Controls.Add(check);
            return check;
        }
    }

    private sealed class SettingsHeading : Label
    {
        public SettingsHeading()
        {
            if (!SystemInformation.HighContrast)
                ForeColor = Color.FromArgb(5, 44, 37);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            base.OnPaintBackground(e);
            if (!SystemInformation.HighContrast)
                MetalButton.DrawPill(e.Graphics, ClientRectangle, mint: true, hot: false, pressed: false);
        }
    }
}
