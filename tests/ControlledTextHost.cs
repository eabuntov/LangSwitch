using System;
using System.Drawing;
using System.Windows.Forms;
using LangSwitch;

internal static class ControlledTextHost
{
    private static Label status = new Label { Text = "Starting local scorer and keyboard hook…", AutoSize = false, Dock = DockStyle.Bottom, Height = 30, Padding = new Padding(8) };
    private static readonly System.Collections.Generic.List<string> diagnosticLog = new System.Collections.Generic.List<string>();

    [System.STAThread]
    private static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Form form = new Form { Text = "LangSwitch controlled text field", Width = 780, Height = 620, StartPosition = FormStartPosition.CenterScreen, KeyPreview = true };
        Label instructions = new Label {
            Text = String.Join(Environment.NewLine, new string[] {
                "Scenarios (F9 pauses/resumes correction; Ctrl+Alt+F11 converts; Ctrl+Alt+F12 undoes):",
                "1. Type ghbdtn + Space with the Russian layout active. Expected: nothing changes",
                "    (Russian is valid as typed).",
                "2. Type ghbdtn + Space with the US layout active. Expected: привет, space and caret after it.",
                "3. Type hello + Space. Expected: unchanged (a valid word is never corrected).",
                "4. Type d2tqil + Space with the US layout active (French fallback). Expected: détail.",
                "5. Type zqtch + Space with the French (Legacy) layout active. Expected: watch.",
                "6. Select zqtch with the French layout active and press Ctrl+Alt+F11. Expected: watch; undo",
                "    with Ctrl+Alt+F12 restores zqtch.",
                "7. Type [etre + Space with the US layout active (French fallback). Expected: être.",
                "8. Type h[otel + Space with the US layout active (French fallback). Expected: hôtel.",
                "9. Type ab2cd + Space with the US layout active (French fallback). Expected: unchanged.",
                "10. Press Space twice with no token. Expected: two spaces appear.",
                "11. Type ghbdtn then a period. Expected: ghbdtn. (only Space triggers correction).",
                "12. Type ghb, click another window, press Space. Expected: space lands, no replacement.",
                "13. Type ghbdtn, switch the layout, press Space. Expected: space lands, no replacement",
                "    (a layout change mid-token discards the token).",
                "14. Redo 2, then Ctrl+Alt+F12. Expected: ghbdtn + space restored, caret after the space." }),
            AutoSize = false, Dock = DockStyle.Top, Height = 318, Padding = new Padding(8) };
        TextBox input = new TextBox { Name = "TestTextBox", Multiline = true, Dock = DockStyle.Fill, Font = new Font("Segoe UI", 14) };
        form.Controls.Add(input);
        form.Controls.Add(status);
        form.Controls.Add(instructions);
        KeyboardMonitor monitor = null;
        form.Shown += delegate
        {
            try
            {
                WindowsTextInjection.Diagnostic = LogDiagnostic;
                string basePath = System.AppDomain.CurrentDomain.BaseDirectory;
                // Same wiring as the app: primary language from the display
                // language, one model per installed supported layout.
                string primary = KeymapPairs.DetectPrimaryLanguage(System.Globalization.CultureInfo.CurrentUICulture);
                // Optional first argument: fallback layout identity in hex, e.g.
                // 40c or F0CE040C, so French pairs can be exercised end to end.
                long fallback = args.Length > 0 ? AppSettings.LayoutIdValue(args[0]) : 0;
                // Optional second argument: primary language override for testing.
                string primaryOverride = args.Length > 1 ? args[1] : null;
                if (primaryOverride != null) primary = primaryOverride;
                PairProvider pairs = new PairProvider(primary, KeymapPairs.GetInstalledLayoutIdentities(), fallback);
                OfflineScorer scorer = new OfflineScorer(KeymapPairs.ModelPaths(basePath, pairs.LanguagesToLoad()));
                // Optional third argument: excluded process names, separated
                // by semicolons, for exercising the exclusion rules.
                // Optional third argument: excluded process names, separated
                // by semicolons, for exercising the exclusion rules.
                string[] exclusions = args.Length > 2 ? args[2].Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries) : new string[0];
                monitor = new KeyboardMonitor(scorer, pairs, exclusions,
                    new System.Windows.Forms.Keys[] { System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.P,
                        System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.F11,
                        System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Alt | System.Windows.Forms.Keys.F12 },
                    LogDiagnostic);
                long workingSet = System.Diagnostics.Process.GetCurrentProcess().WorkingSet64 / (1024 * 1024);
                status.Text = "Hook active (" + primary + " primary, " + pairs.LanguagesToLoad().Length + " models); runtime working set "
                    + workingSet + " MiB; no typed content is logged or saved.";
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

    // Diagnostic sink shared by the hook and the injection path: keeps the
    // recent messages (lengths and outcomes only) visible in the status bar.
    private static void LogDiagnostic(string message)
    {
        if (diagnosticLog.Count > 11) diagnosticLog.RemoveAt(0);
        diagnosticLog.Add(message);
        if (status.IsDisposed || !status.IsHandleCreated) return;
        status.BeginInvoke(new System.Action(delegate {
            if (!status.IsDisposed) status.Text = String.Join(" | ", diagnosticLog.ToArray());
        }));
    }
}
