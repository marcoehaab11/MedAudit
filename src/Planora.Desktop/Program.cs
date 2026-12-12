using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace Planora.Desktop;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Planora", "Desktop");
        Directory.CreateDirectory(root);
        using var lease = AcquireInstance(root);
        if (lease is null)
        {
            MessageBox.Show("Planora Desktop is already open for this Windows user.", "Planora");
            return;
        }

        using var window = new Form { Text = "Planora Desktop", Width = 1240, Height = 800, MinimumSize = new Size(640, 480) };
        using var view = new WebView2 { Dock = DockStyle.Fill };
        using var tools = new ToolStrip();
        var licenseButton = new ToolStripButton("Desktop license") { Enabled = false };
        tools.Items.Add(licenseButton);
        window.Controls.Add(view);
        window.Controls.Add(tools);
        DesktopRuntime? runtime = null;
        licenseButton.Click += (_, _) =>
        {
            if (runtime is null) return;
            using var activation = new ActivationDialog(runtime.InstallationId);
            if (activation.ShowDialog(window) != DialogResult.OK) return;
            try
            {
                runtime.ImportLicense(activation.LicensePath);
                MessageBox.Show(window, "License saved. Reopen Planora Desktop when ready to apply it.", "Planora");
            }
            catch (Exception)
            {
                MessageBox.Show(window, "The selected license could not be applied to this installation.", "Planora");
            }
        };
        var starting = false;
        window.FormClosing += (_, closing) => closing.Cancel = starting;
        window.Shown += async (_, _) =>
        {
            try
            {
                runtime = new DesktopRuntime(root);
                if (!runtime.HasActiveLicense)
                {
                    using var activation = new ActivationDialog(runtime.InstallationId);
                    if (activation.ShowDialog(window) != DialogResult.OK) { window.Close(); return; }
                    runtime.ImportLicense(activation.LicensePath);
                }

                InitialClinic? clinic = null;
                if (!runtime.IsProvisioned)
                {
                    using var setup = new ClinicSetupDialog();
                    if (setup.ShowDialog(window) != DialogResult.OK) { window.Close(); return; }
                    clinic = setup.Clinic;
                }

                starting = true;
                window.Text = "Starting Planora Desktop…";
                await runtime.StartAsync(clinic);
                var environment = await CoreWebView2Environment.CreateAsync(userDataFolder: Path.Combine(root, "webview"));
                await view.EnsureCoreWebView2Async(environment);
                view.CoreWebView2.NavigationStarting += (_, navigation) => navigation.Cancel = !runtime.OwnsAddress(navigation.Uri);
                view.CoreWebView2.NewWindowRequested += (_, request) => request.Handled = true;
                view.Source = runtime.Address;
                licenseButton.Enabled = true;
                window.Text = "Planora Desktop";
            }
            catch (Exception)
            {
                starting = false;
                MessageBox.Show(window, "Planora could not start. Check the license and installed components and try again.", "Planora");
                window.Close();
            }
            finally { starting = false; }
        };
        try { Application.Run(window); }
        finally { runtime?.DisposeAsync().AsTask().GetAwaiter().GetResult(); }
    }

    private static FileStream? AcquireInstance(string root)
    {
        try { return new FileStream(Path.Combine(root, "launcher.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
        catch (IOException) { return null; }
    }
}
