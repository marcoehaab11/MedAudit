namespace Planora.Desktop;

internal sealed class ActivationDialog : Form
{
    internal string LicensePath { get; private set; } = "";

    internal ActivationDialog(Guid installationId)
    {
        Text = "Activate Planora Desktop";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(440, 170);
        var layout = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), FlowDirection = FlowDirection.TopDown };
        layout.Controls.Add(new Label { Text = "Use this installation ID in your clinic settings to issue a license.", AutoSize = true });
        layout.Controls.Add(new TextBox { Text = installationId.ToString("D"), ReadOnly = true, Width = 380 });
        var import = new Button { Text = "Import Planora.license", AutoSize = true };
        import.Click += (_, _) =>
        {
            using var picker = new OpenFileDialog { Filter = "Planora license (*.license)|*.license", CheckFileExists = true };
            if (picker.ShowDialog(this) != DialogResult.OK) return;
            LicensePath = picker.FileName;
            DialogResult = DialogResult.OK;
        };
        layout.Controls.Add(import);
        Controls.Add(layout);
    }
}

internal sealed record InitialClinic(IReadOnlyDictionary<string, string> Values, string Password);

internal sealed class ClinicSetupDialog : Form
{
    internal InitialClinic? Clinic { get; private set; }

    internal ClinicSetupDialog()
    {
        Text = "Set up the clinic";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(480, 420);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), AutoScroll = true, ColumnCount = 2 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
        var fields = new Dictionary<string, TextBox>();
        Add("Name", "Clinic name");
        Add("Phone", "Clinic phone");
        Add("Address", "Street address");
        Add("City", "City");
        Add("Country", "Country", "Egypt");
        Add("TimeZone", "Time zone", "Africa/Cairo");
        Add("Currency", "Currency", "EGP");
        Add("AdminName", "Administrator name");
        Add("AdminEmail", "Administrator email");
        Add("Password", "Password (12+ characters)");
        fields["Password"].UseSystemPasswordChar = true;
        var create = new Button { Text = "Create local clinic", AutoSize = true };
        create.Click += (_, _) =>
        {
            if (fields.Values.Any(field => string.IsNullOrWhiteSpace(field.Text)) || fields["Password"].Text.Length < 12)
            {
                MessageBox.Show(this, "Complete all fields and enter a password with at least 12 characters.", "Planora");
                return;
            }
            var values = fields.Where(item => item.Key != "Password").ToDictionary(item => item.Key, item => item.Value.Text.Trim());
            Clinic = new InitialClinic(values, fields["Password"].Text);
            fields["Password"].Clear();
            DialogResult = DialogResult.OK;
        };
        layout.Controls.Add(create);
        layout.SetColumnSpan(create, 2);
        AcceptButton = create;
        Controls.Add(layout);

        void Add(string name, string label, string value = "")
        {
            layout.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left });
            var field = new TextBox { Text = value, Dock = DockStyle.Fill, MaxLength = 256 };
            fields.Add(name, field);
            layout.Controls.Add(field);
        }
    }
}
