using System;
using System.Drawing;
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
        private AppSettings settings;
        private bool enabled = true;

        public TrayApplicationContext()
        {
            string basePath = AppDomain.CurrentDomain.BaseDirectory;
            OfflineScorer scorer = new OfflineScorer(Path.Combine(basePath, "data", "en", "en_50k.txt"),
                Path.Combine(basePath, "data", "ru", "ru_50k.txt"));
            settings = AppSettings.Load();
            keyboard = new KeyboardMonitor(scorer, settings.ExcludedProcesses, settings.Hotkeys, null);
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
            tray.Text = enabled ? "LangSwitch — enabled" : "LangSwitch — paused";
        }

        private void ShowSettings()
        {
            using (SettingsForm form = new SettingsForm(settings))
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
                    settings.Save();
                    keyboard.SetConfiguration(settings.ExcludedProcesses, settings.Hotkeys);
                }
            }
        }

        protected override void ExitThreadCore()
        {
            keyboard.Clear();
            keyboard.Dispose();
            hotkeys.Dispose();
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
        private Keys[] parsedBindings;

        public SettingsForm(AppSettings settings)
        {
            Text = "LangSwitch settings";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(440, 224);
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.Padding = new Padding(10);
            layout.ColumnCount = 2;
            layout.RowCount = 5;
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
            layout.Controls.Add(buttons, 0, 4);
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
    }

}
