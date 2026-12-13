using System;
using System.Drawing;
using System.Windows.Forms;
using LangSwitch;

internal static class ControlledTextHost
{
    [System.STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Form form = new Form { Text = "LangSwitch controlled text field", Width = 720, Height = 260, StartPosition = FormStartPosition.CenterScreen };
        Label instructions = new Label { Text = "Type ghbdtn followed by Space. Expected: привет with the space preserved.",
            AutoSize = false, Dock = DockStyle.Top, Height = 38, Padding = new Padding(8) };
        TextBox input = new TextBox { Name = "TestTextBox", Multiline = true, Dock = DockStyle.Fill, Font = new Font("Segoe UI", 14) };
        Label status = new Label { Text = "Starting local scorer and keyboard hook…", AutoSize = false, Dock = DockStyle.Bottom, Height = 30, Padding = new Padding(8) };
        form.Controls.Add(input);
        form.Controls.Add(status);
        form.Controls.Add(instructions);
        KeyboardMonitor monitor = null;
        form.Shown += delegate
        {
            try
            {
                string basePath = System.AppDomain.CurrentDomain.BaseDirectory;
                OfflineScorer scorer = new OfflineScorer(System.IO.Path.Combine(basePath, "data", "en", "en_50k.txt"),
                    System.IO.Path.Combine(basePath, "data", "ru", "ru_50k.txt"));
                monitor = new KeyboardMonitor(scorer, new string[0],
                    new System.Windows.Forms.Keys[] { System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.P,
                        System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.F11,
                        System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.F12 },
                    delegate(string message)
                    {
                        if (!status.IsDisposed && status.IsHandleCreated)
                            status.BeginInvoke(new System.Action(delegate { if (!status.IsDisposed) status.Text = message; }));
                    });
                long workingSet = System.Diagnostics.Process.GetCurrentProcess().WorkingSet64 / (1024 * 1024);
                status.Text = "Hook active; runtime working set " + workingSet + " MiB; no typed content is logged or saved.";
            }
            catch (System.Exception error) { status.Text = "Hook setup failed: " + error.GetType().Name; }
            input.Focus();
        };
        form.FormClosed += delegate { if (monitor != null) monitor.Dispose(); };
        Application.Run(form);
    }
}
