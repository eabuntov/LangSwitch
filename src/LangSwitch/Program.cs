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
        private readonly UiText ui;
        private AppSettings settings;
        private bool enabled = true;

        public TrayApplicationContext()
        {
            string basePath = AppDomain.CurrentDomain.BaseDirectory;
            ui = UiText.ForCulture(CultureInfo.CurrentUICulture);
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
                MessageBox.Show(ui.Get("hotkeys_unavailable"), ui.Get("app_name"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add(ui.Get("pause"), null, delegate { ToggleEnabled(); });
            menu.Items.Add(ui.Get("settings"), null, delegate { ShowSettings(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(ui.Get("exit"), null, delegate { ExitThread(); });
            tray = new NotifyIcon();
            tray.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application;
            tray.Text = ui.Get("app_name") + " — " + ui.Get("enabled");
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
                tray.ContextMenuStrip.Items[0].Text = ui.Get(enabled ? "pause" : "resume");
            string state = ui.Get("app_name") + " — " + ui.Get(enabled ? "enabled" : "paused");
            long activeLayout = KeymapPairs.GetForegroundLayoutIdentity();
            if (activeLayout == 0 || Keymaps.Get(activeLayout) == null)
                state += " (" + ui.Get("unsupported_layout") + ")";
            else if (pairs.SecondaryKeymaps().Length == 0)
                state += " (" + ui.Get("no_second_layout") + ")";
            tray.Text = state;
        }

        private void ShowSettings()
        {
            using (SettingsForm form = new SettingsForm(settings, pairs, ui))
            {
                if (form.ShowDialog() == DialogResult.OK)
                {
                    if (!hotkeys.SetBindings(form.Bindings))
                    {
                        MessageBox.Show(ui.Get("hotkey_in_use"), ui.Get("app_name"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
        private readonly string[] names;
        private readonly TextBox exclusions = new TextBox();
        private readonly ComboBox fallbackList = new ComboBox();
        private readonly PairProvider pairs;
        private readonly UiText ui;
        private readonly string primaryLanguage;
        private Keys[] parsedBindings;

        public SettingsForm(AppSettings settings, PairProvider pairProvider, UiText text)
        {
            pairs = pairProvider;
            ui = text;
            names = new string[] { ui.Get("hotkey_pause"), ui.Get("hotkey_convert"), ui.Get("hotkey_undo") };
            primaryLanguage = pairs.PrimaryLanguage;
            Text = ui.Get("settings_title");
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
            layout.Controls.Add(new Label { Text = ui.Get("excluded_apps"), AutoSize = true, Anchor = AnchorStyles.Left }, 0, 3);
            exclusions.Text = String.Join(";", settings.ExcludedProcesses);
            exclusions.Dock = DockStyle.Fill;
            layout.Controls.Add(exclusions, 1, 3);

            // Detected Windows display language, with the English substitution
            // shown when the display language has no bundled model (design
            // D10), plus the recognized layouts so an unsupported active
            // layout is visible.
            CultureInfo display = CultureInfo.CurrentUICulture;
            string languageText = ui.Get("display_language") + display.DisplayName;
            if (display.TwoLetterISOLanguageName != primaryLanguage)
                languageText += ui.Get("english_substitution_prefix") + display.TwoLetterISOLanguageName + ui.Get("english_substitution_suffix");
            long[] installed = KeymapPairs.GetInstalledLayoutIdentities();
            System.Collections.Generic.List<string> recognized = new System.Collections.Generic.List<string>();
            for (int i = 0; i < installed.Length; i++)
            {
                Keymap installedKeymap;
                if (Keymaps.TryGet(installed[i], out installedKeymap))
                    recognized.Add(ui.LayoutName(installedKeymap) + " (" + installed[i].ToString("X8", CultureInfo.InvariantCulture) + ")");
            }
            languageText += "\n" + ui.Get("recognized_layouts") + (recognized.Count > 0 ? String.Join(", ", recognized.ToArray())
                : ui.Get("no_recognized_layouts"));
            long activeLayout = KeymapPairs.GetForegroundLayoutIdentity();
            Keymap activeKeymap = Keymaps.Get(activeLayout);
            languageText += activeKeymap == null
                ? "\n" + ui.Get("active_unsupported")
                : "\n" + ui.Get("active_layout_prefix") + ui.LayoutName(activeKeymap);
            Label languageLabel = new Label { Text = languageText, AutoSize = true, Anchor = AnchorStyles.Left };
            layout.Controls.Add(languageLabel, 0, 4);
            layout.SetColumnSpan(languageLabel, 2);

            // Fallback layout: any installed supported secondary layout; the
            // choice applies without a restart (design D9).
            layout.Controls.Add(new Label { Text = ui.Get("fallback_layout"), AutoSize = true, Anchor = AnchorStyles.Left }, 0, 5);
            Keymap[] secondary = pairs.SecondaryKeymaps();
            if (secondary.Length == 0)
            {
                fallbackList.Items.Add(ui.Get("no_supported_second_layout"));
                fallbackList.SelectedIndex = 0;
                fallbackList.Enabled = false;
            }
            else
            {
                long configured = AppSettings.LayoutIdValue(settings.FallbackLayoutId);
                int selected = 0;
                for (int i = 0; i < secondary.Length; i++)
                {
                    fallbackList.Items.Add(ui.LayoutName(secondary[i]) + " (" + secondary[i].Identity.ToString("X8", CultureInfo.InvariantCulture) + ")");
                    if (secondary[i].Identity == configured) selected = i;
                }
                fallbackList.SelectedIndex = selected;
            }
            fallbackList.DropDownStyle = ComboBoxStyle.DropDownList;
            fallbackList.Dock = DockStyle.Fill;
            layout.Controls.Add(fallbackList, 1, 5);

            FlowLayoutPanel buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Fill };
            Button save = new Button { Text = ui.Get("save") };
            Button cancel = new Button { Text = ui.Get("cancel"), DialogResult = DialogResult.Cancel };
            save.Click += delegate
            {
                try
                {
                    parsedBindings = Bindings;
                    AppSettings.ValidateHotkeys(parsedBindings);
                    DialogResult = DialogResult.OK;
                    Close();
                }
                catch (Exception)
                {
                    MessageBox.Show(ui.Get("invalid_settings"), ui.Get("app_name"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
