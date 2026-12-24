using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

namespace LangSwitch
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new TrayApplicationContext());
        }
    }

    internal sealed class TrayApplicationContext : ApplicationContext
    {
        private readonly NotifyIcon tray;
        private readonly HotkeyWindow hotkeys;
        private readonly KeyboardMonitor keyboard;
        private readonly PairProvider pairs;
        private readonly Timer layoutStatusTimer;
        private readonly string primaryLanguage;
        private AppSettings settings;
        private bool enabled = true;

        public TrayApplicationContext()
        {
            string basePath = AppDomain.CurrentDomain.BaseDirectory;
            settings = AppSettings.Load();
            // The primary language follows the Windows display language, and
            // one model is loaded per language of the installed supported
            // layouts (designs D5 and D10).
            primaryLanguage = KeymapPairs.DetectPrimaryLanguage(CultureInfo.CurrentUICulture);
            pairs = new PairProvider(primaryLanguage, KeymapPairs.GetInstalledLayoutIdentities(),
                AppSettings.LayoutIdValue(settings.FallbackLayoutId));
            OfflineScorer scorer = new OfflineScorer(KeymapPairs.ModelPaths(basePath, pairs.LanguagesToLoad()));
            keyboard = new KeyboardMonitor(scorer, pairs, settings.ExcludedProcesses, settings.Hotkeys, null);
            hotkeys = new HotkeyWindow(this);
            if (!hotkeys.SetBindings(settings.Hotkeys))
                MessageBox.Show("One or more LangSwitch hotkeys could not be registered. Open Settings to choose a different key combination.",
                    "LangSwitch", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add("Pause correction", null, delegate { ToggleEnabled(); });
            menu.Items.Add("Settings...", null, delegate { ShowSettings(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Exit", null, delegate { ExitThread(); });
            tray = new NotifyIcon();
            tray.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application;
            tray.Text = "LangSwitch — enabled";
            tray.ContextMenuStrip = menu;
            tray.Visible = true;
            layoutStatusTimer = new Timer { Interval = 1000 };
            layoutStatusTimer.Tick += delegate { UpdateMenu(); };
            layoutStatusTimer.Start();
            UpdateMenu();
        }

        public void ToggleEnabled()
        {
            enabled = !enabled;
            keyboard.SetEnabled(enabled);
            UpdateMenu();
        }

        public bool EnabledForCorrection { get { return enabled; } }
        public void ManualConvert() { if (enabled) keyboard.ManualConvert(); }
        public void Undo() { keyboard.Undo(); }

        private void UpdateMenu()
        {
            if (tray.ContextMenuStrip.Items.Count > 0)
                tray.ContextMenuStrip.Items[0].Text = enabled ? "Pause correction" : "Resume correction";
            string state = enabled ? "LangSwitch — enabled" : "LangSwitch — paused";
            long activeLayout = KeymapPairs.GetForegroundLayoutIdentity();
            if (activeLayout == 0 || Keymaps.Get(activeLayout) == null)
                state += " (active layout unsupported)";
            else if (pairs.SecondaryKeymaps().Length == 0)
                state += " (no second layout)";
            tray.Text = state;
        }

        private void ShowSettings()
        {
            using (SettingsForm form = new SettingsForm(settings, pairs))
            {
                if (form.ShowDialog() == DialogResult.OK)
                {
                    if (!hotkeys.SetBindings(form.Bindings))
                    {
                        MessageBox.Show("A hotkey is already in use. Choose another combination.", "LangSwitch", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    settings.Hotkeys = form.Bindings;
                    settings.ExcludedProcesses = form.ExcludedProcesses;
                    settings.FallbackLayoutId = form.FallbackLayoutId;
                    settings.Save();
                    keyboard.SetConfiguration(settings.ExcludedProcesses, settings.Hotkeys);
                    // The fallback applies without a restart; installed
                    // layouts are read again in case they changed.
                    pairs.Update(KeymapPairs.GetInstalledLayoutIdentities(), AppSettings.LayoutIdValue(settings.FallbackLayoutId));
                    UpdateMenu();
                }
            }
        }

        protected override void ExitThreadCore()
        {
            keyboard.Clear();
            keyboard.Dispose();
            hotkeys.Dispose();
            layoutStatusTimer.Stop();
            layoutStatusTimer.Dispose();
            tray.Visible = false;
            tray.Dispose();
            base.ExitThreadCore();
        }
    }

    internal sealed class HotkeyWindow : Form
    {
        private readonly TrayApplicationContext owner;
        private readonly Keys[] keys = new Keys[3];
        private const int WmHotkey = 0x0312;

        public HotkeyWindow(TrayApplicationContext context)
        {
            owner = context;
            ShowInTaskbar = false;
            FormBorderStyle = FormBorderStyle.FixedToolWindow;
            WindowState = FormWindowState.Minimized;
            Opacity = 0;
            Show();
            Hide();
        }

        public Keys[] Bindings { get { return (Keys[])keys.Clone(); } }

        public bool SetBindings(Keys[] values)
        {
            Keys[] previous = (Keys[])keys.Clone();
            UnregisterHotKey(Handle, 1);
            Array.Copy(values, keys, keys.Length);
            if (RegisterHotKey(Handle, 1, Modifiers(keys[0]), (uint)(keys[0] & Keys.KeyCode))) return true;
            UnregisterHotKey(Handle, 1);
            Array.Copy(previous, keys, keys.Length);
            RegisterHotKey(Handle, 1, Modifiers(keys[0]), (uint)(keys[0] & Keys.KeyCode));
            return false;
        }

        private static int Modifiers(Keys value)
        {
            int modifiers = 0x4000;
            if ((value & Keys.Control) != 0) modifiers |= 0x0002;
            if ((value & Keys.Alt) != 0) modifiers |= 0x0001;
            if ((value & Keys.Shift) != 0) modifiers |= 0x0004;
            return modifiers;
        }

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == WmHotkey)
            {
                int id = message.WParam.ToInt32();
                if (id == 1) owner.ToggleEnabled();
            }
            base.WndProc(ref message);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                UnregisterHotKey(Handle, 1);
            base.Dispose(disposing);
        }

        [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, int modifiers, uint key);
        [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    }

    internal sealed class SettingsForm : Form
    {
        private readonly TextBox[] fields = new TextBox[3];
        private readonly string[] names = { "Pause or resume", "Convert current token", "Undo last replacement" };
        private readonly TextBox exclusions = new TextBox();
        private readonly ComboBox fallbackList = new ComboBox();
        private readonly PairProvider pairs;
        private readonly string primaryLanguage;
        private Keys[] parsedBindings;

        public SettingsForm(AppSettings settings, PairProvider pairProvider)
        {
            pairs = pairProvider;
            primaryLanguage = pairs.PrimaryLanguage;
            Text = "LangSwitch settings";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(460, 300);
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.Padding = new Padding(10);
            layout.ColumnCount = 2;
            layout.RowCount = 7;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
            for (int i = 0; i < names.Length; i++)
            {
                layout.Controls.Add(new Label { Text = names[i], AutoSize = true, Anchor = AnchorStyles.Left }, 0, i);
                fields[i] = new TextBox { Text = AppSettings.FormatHotkey(settings.Hotkeys[i]), Dock = DockStyle.Fill };
                layout.Controls.Add(fields[i], 1, i);
            }
            layout.Controls.Add(new Label { Text = "Excluded apps (.exe names)", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 3);
            exclusions.Text = String.Join(";", settings.ExcludedProcesses);
            exclusions.Dock = DockStyle.Fill;
            layout.Controls.Add(exclusions, 1, 3);

            // Detected Windows display language, with the English substitution
            // shown when the display language has no bundled model (design
            // D10), plus the recognized layouts so an unsupported active
            // layout is visible.
            CultureInfo display = CultureInfo.CurrentUICulture;
            string languageText = "Windows display language: " + display.DisplayName;
            if (display.TwoLetterISOLanguageName != primaryLanguage)
                languageText += " (using English — no model for " + display.TwoLetterISOLanguageName + ")";
            long[] installed = KeymapPairs.GetInstalledLayoutIdentities();
            System.Collections.Generic.List<string> recognized = new System.Collections.Generic.List<string>();
            for (int i = 0; i < installed.Length; i++)
            {
                Keymap installedKeymap;
                if (Keymaps.TryGet(installed[i], out installedKeymap))
                    recognized.Add(installedKeymap.DisplayName + " (" + installed[i].ToString("X8", CultureInfo.InvariantCulture) + ")");
            }
            languageText += "\nRecognized layouts: " + (recognized.Count > 0 ? String.Join(", ", recognized.ToArray())
                : "none — the active layout is not supported");
            long activeLayout = KeymapPairs.GetForegroundLayoutIdentity();
            Keymap activeKeymap = Keymaps.Get(activeLayout);
            languageText += activeKeymap == null
                ? "\nActive layout: unsupported — correction is unavailable"
                : "\nActive layout: " + activeKeymap.DisplayName;
            Label languageLabel = new Label { Text = languageText, AutoSize = true, Anchor = AnchorStyles.Left };
            layout.Controls.Add(languageLabel, 0, 4);
            layout.SetColumnSpan(languageLabel, 2);

            // Fallback layout: any installed supported secondary layout; the
            // choice applies without a restart (design D9).
            layout.Controls.Add(new Label { Text = "Fallback layout (used with the Windows language)", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 5);
            Keymap[] secondary = pairs.SecondaryKeymaps();
            if (secondary.Length == 0)
            {
                fallbackList.Items.Add("No supported second layout installed");
                fallbackList.SelectedIndex = 0;
                fallbackList.Enabled = false;
            }
            else
            {
                long configured = AppSettings.LayoutIdValue(settings.FallbackLayoutId);
                int selected = 0;
                for (int i = 0; i < secondary.Length; i++)
                {
                    fallbackList.Items.Add(secondary[i].DisplayName + " (" + secondary[i].Identity.ToString("X8", CultureInfo.InvariantCulture) + ")");
                    if (secondary[i].Identity == configured) selected = i;
                }
                fallbackList.SelectedIndex = selected;
            }
            fallbackList.DropDownStyle = ComboBoxStyle.DropDownList;
            fallbackList.Dock = DockStyle.Fill;
            layout.Controls.Add(fallbackList, 1, 5);

            FlowLayoutPanel buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Fill };
            Button save = new Button { Text = "Save" };
            Button cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };
            save.Click += delegate
            {
                try
                {
                    parsedBindings = Bindings;
                    AppSettings.ValidateHotkeys(parsedBindings);
                    DialogResult = DialogResult.OK;
                    Close();
                }
                catch (Exception error)
                {
                    MessageBox.Show(error.Message, "Invalid settings", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };
            buttons.Controls.Add(save);
            buttons.Controls.Add(cancel);
            layout.Controls.Add(buttons, 0, 6);
            layout.SetColumnSpan(buttons, 2);
            Controls.Add(layout);
            AcceptButton = save;
            CancelButton = cancel;
        }

        public Keys[] Bindings
        {
            get
            {
                Keys[] result = new Keys[fields.Length];
                for (int i = 0; i < fields.Length; i++)
                    result[i] = AppSettings.ParseHotkey(fields[i].Text);
                return result;
            }
        }

        public string[] ExcludedProcesses { get { return AppSettings.ParseExclusions(exclusions.Text); } }

        /// <summary>The chosen fallback layout ID, or the empty default when none is chosen.</summary>
        public string FallbackLayoutId
        {
            get
            {
                Keymap[] secondary = pairs.SecondaryKeymaps();
                if (secondary.Length == 0 || fallbackList.SelectedIndex < 0 || fallbackList.SelectedIndex >= secondary.Length)
                    return String.Empty;
                return secondary[fallbackList.SelectedIndex].Identity.ToString("X8", CultureInfo.InvariantCulture);
            }
        }
    }

}
