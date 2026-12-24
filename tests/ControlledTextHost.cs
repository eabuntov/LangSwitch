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
        Form form = new Form { Text = "LangSwitch controlled text field", Width = 720, Height = 500, StartPosition = FormStartPosition.CenterScreen, KeyPreview = true };
        Label instructions = new Label {
            Text = String.Join(Environment.NewLine, new string[] {
                "Scenarios (F9 pauses/resumes correction; Ctrl+Alt+F11 converts; Ctrl+Alt+F12 undoes):",
                "1. Type ghbdtn + Space. Expected: привет with the space and caret after it.",
                "2. Type hello + Space. Expected: unchanged (a valid word is never corrected).",
                "3. Press Space twice with no token. Expected: two spaces appear.",
                "4. Type ghbdtn then a period. Expected: ghbdtn. (only Space triggers correction).",
                "5. Type ghb, click another window, press Space. Expected: space lands, no replacement.",
                "6. Type ghbdtn + Space and press F9 at once. Expected: space appears (correction may already",
                "    have happened); the space must never be lost.",
                "7. Redo 1, then Ctrl+Alt+F12. Expected: ghbdtn + space restored, caret after the space." }),
            AutoSize = false, Dock = DockStyle.Top, Height = 172, Padding = new Padding(8) };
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
        bool enabled = true;
        form.KeyDown += delegate(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.F9 || monitor == null) return;
            enabled = !enabled;
            monitor.SetEnabled(enabled);
            string message = enabled ? "Correction enabled; no typed content is logged or saved."
                                     : "Correction paused (F9 resumes); no typed content is logged or saved.";
            if (status.IsDisposed) return;
            if (status.IsHandleCreated)
                status.BeginInvoke(new System.Action(delegate { if (!status.IsDisposed) status.Text = message; }));
            else status.Text = message;
            e.Handled = true;
        };
        form.FormClosed += delegate { if (monitor != null) monitor.Dispose(); };
        Application.Run(form);
    }
}
