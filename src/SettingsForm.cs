using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace TokeIME
{
    internal sealed class SettingsForm : Form
    {
        private readonly AppSettings _draft;
        private readonly Func<AppSettings, bool> _saveHandler;
        private readonly ListBox _processList;
        private readonly ContextMenuStrip _processMenu;
        private readonly ContextMenuStrip _customHotkeyMenu;
        private readonly CheckBox _autoAddPromptCheckBox;
        private readonly CheckBox _autoLockCheckBox;
        private readonly CheckBox _ctrlShiftCheckBox;
        private readonly CheckBox _altShiftCheckBox;
        private readonly CheckBox _ctrlSpaceCheckBox;
        private readonly CheckBox _startupCheckBox;
        private readonly ListBox _customHotkeyList;
        private readonly Label _swapStatusLabel;
        private readonly List<CheckBox> _swapOptionCheckBoxes;
        private bool _updatingSwapSelection;

        public AppSettings Result { get; private set; }

        internal void SetAutoLockEnabled(bool enabled)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<bool>(SetAutoLockEnabled), enabled);
                return;
            }

            _draft.AutoLockEnabled = enabled;
            _autoLockCheckBox.Checked = enabled;
        }

        internal void AddDetectedProgram(string processName)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<string>(AddDetectedProgram), processName);
                return;
            }

            string normalized = AppSettings.NormalizeProcessName(processName);
            if (normalized == null)
            {
                return;
            }

            AddProcess(normalized);
            if (!_draft.Processes.Exists(delegate(string existing) { return string.Equals(existing, normalized, StringComparison.OrdinalIgnoreCase); }))
            {
                _draft.Processes.Add(normalized);
            }
        }

        public SettingsForm(AppSettings settings)
            : this(settings, null)
        {
        }

        public SettingsForm(AppSettings settings, Func<AppSettings, bool> saveHandler)
        {
            _draft = settings.Clone();
            _saveHandler = saveHandler;
            _swapOptionCheckBoxes = new List<CheckBox>();

            Text = "TokeIME Settings";
            Icon = LoadApplicationIcon();
            ShowIcon = true;
            Font = SystemFonts.MessageBoxFont;
            UiAutoScale.Prepare(this);
            ClientSize = new Size(624, 760);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ShowInTaskbar = true;

            GroupBox gamesGroup = new GroupBox();
            gamesGroup.Text = "Program Auto-Lock";
            gamesGroup.Location = new Point(12, 12);
            gamesGroup.Size = new Size(600, 274);
            Controls.Add(gamesGroup);

            _autoLockCheckBox = new CheckBox();
            _autoLockCheckBox.Text = "Enable TokeIME";
            _autoLockCheckBox.Location = new Point(18, 25);
            _autoLockCheckBox.Size = new Size(330, 24);
            _autoLockCheckBox.Checked = _draft.AutoLockEnabled;
            gamesGroup.Controls.Add(_autoLockCheckBox);

            Label processLabel = new Label();
            processLabel.Text = "Added Programs (right-click to remove)";
            processLabel.Location = new Point(18, 58);
            processLabel.Size = new Size(450, 22);
            gamesGroup.Controls.Add(processLabel);

            _processList = new ListBox();
            _processList.Location = new Point(18, 84);
            _processList.Size = new Size(562, 112);
            _processList.IntegralHeight = false;
            foreach (string processName in _draft.Processes)
            {
                _processList.Items.Add(processName);
            }
            gamesGroup.Controls.Add(_processList);

            _processMenu = new ContextMenuStrip();
            ToolStripMenuItem removeItem = new ToolStripMenuItem("Remove");
            removeItem.Click += delegate { RemoveSelectedProcess(); };
            _processMenu.Items.Add(removeItem);
            _processMenu.Opening += delegate(object sender, System.ComponentModel.CancelEventArgs eventArgs)
            {
                Point point = _processList.PointToClient(Cursor.Position);
                if (_processList.IndexFromPoint(point) < 0)
                {
                    eventArgs.Cancel = true;
                }
            };
            _processList.ContextMenuStrip = _processMenu;
            _processList.MouseDown += delegate(object sender, MouseEventArgs eventArgs)
            {
                if (eventArgs.Button == MouseButtons.Right)
                {
                    int index = _processList.IndexFromPoint(eventArgs.Location);
                    if (index >= 0)
                    {
                        _processList.SelectedIndex = index;
                    }
                }
            };

            Button autoAddButton = new Button();
            autoAddButton.Text = "Add Running";
            autoAddButton.Location = new Point(18, 207);
            autoAddButton.Size = new Size(130, 28);
            autoAddButton.Click += delegate { SearchForPrograms(SoftwareSearchScope.Running); };
            gamesGroup.Controls.Add(autoAddButton);

            Button desktopSearchButton = new Button();
            desktopSearchButton.Text = "Desktop Search";
            desktopSearchButton.Location = new Point(382, 207);
            desktopSearchButton.Size = new Size(198, 28);
            desktopSearchButton.Click += delegate { SearchForPrograms(SoftwareSearchScope.Desktop); };
            gamesGroup.Controls.Add(desktopSearchButton);

            GroupBox shortcutsGroup = new GroupBox();
            shortcutsGroup.Text = "Shortcut Blocking";
            shortcutsGroup.Location = new Point(12, 296);
            shortcutsGroup.Size = new Size(600, 174);
            Controls.Add(shortcutsGroup);

            _ctrlShiftCheckBox = CreateShortcutCheckBox("Ctrl + Shift", 18, 28, shortcutsGroup);
            _ctrlShiftCheckBox.Checked = _draft.BlockCtrlShift;
            _altShiftCheckBox = CreateShortcutCheckBox("Alt + Shift", 308, 28, shortcutsGroup);
            _altShiftCheckBox.Checked = _draft.BlockAltShift;
            _ctrlSpaceCheckBox = CreateShortcutCheckBox("Ctrl + Space", 18, 66, shortcutsGroup);
            _ctrlSpaceCheckBox.Checked = _draft.BlockCtrlSpace;

            Label customLabel = new Label();
            customLabel.Text = "Custom Shortcuts";
            customLabel.Location = new Point(18, 92);
            customLabel.Size = new Size(396, 20);
            shortcutsGroup.Controls.Add(customLabel);

            _customHotkeyList = new ListBox();
            _customHotkeyList.Location = new Point(18, 114);
            _customHotkeyList.Size = new Size(396, 44);
            _customHotkeyList.IntegralHeight = false;
            _customHotkeyList.HorizontalScrollbar = true;
            foreach (HotkeyDefinition hotkey in _draft.CustomHotkeys)
            {
                _customHotkeyList.Items.Add(hotkey.Clone());
            }
            shortcutsGroup.Controls.Add(_customHotkeyList);

            _customHotkeyMenu = new ContextMenuStrip();
            ToolStripMenuItem removeHotkeyItem = new ToolStripMenuItem("Remove");
            removeHotkeyItem.Click += delegate { RemoveSelectedCustomHotkey(); };
            _customHotkeyMenu.Items.Add(removeHotkeyItem);
            _customHotkeyMenu.Opening += delegate(object sender, System.ComponentModel.CancelEventArgs eventArgs)
            {
                Point point = _customHotkeyList.PointToClient(Cursor.Position);
                if (_customHotkeyList.IndexFromPoint(point) < 0)
                {
                    eventArgs.Cancel = true;
                }
            };
            _customHotkeyList.ContextMenuStrip = _customHotkeyMenu;
            _customHotkeyList.MouseDown += delegate(object sender, MouseEventArgs eventArgs)
            {
                if (eventArgs.Button == MouseButtons.Right)
                {
                    int index = _customHotkeyList.IndexFromPoint(eventArgs.Location);
                    if (index >= 0)
                    {
                        _customHotkeyList.SelectedIndex = index;
                    }
                }
            };

            Button addCustomButton = new Button();
            addCustomButton.Text = "Add Custom...";
            addCustomButton.Location = new Point(430, 114);
            addCustomButton.Size = new Size(152, 27);
            addCustomButton.Click += delegate { AddCustomHotkey(); };
            shortcutsGroup.Controls.Add(addCustomButton);

            GroupBox swapGroup = new GroupBox();
            swapGroup.Text = "Key Swaps";
            swapGroup.Location = new Point(12, 482);
            swapGroup.Size = new Size(600, 112);
            Controls.Add(swapGroup);

            _swapStatusLabel = new Label();
            _swapStatusLabel.Location = new Point(18, 22);
            _swapStatusLabel.Size = new Size(396, 20);
            swapGroup.Controls.Add(_swapStatusLabel);

            FlowLayoutPanel swapOptionPanel = new FlowLayoutPanel();
            swapOptionPanel.Location = new Point(18, 46);
            swapOptionPanel.Size = new Size(562, 58);
            swapOptionPanel.FlowDirection = FlowDirection.LeftToRight;
            swapOptionPanel.WrapContents = true;
            swapGroup.Controls.Add(swapOptionPanel);

            string[] swapLabels = new string[] { "Ctrl", "Alt", "CapsLk", "Tab", "Shift" };
            int[] swapKeys = new int[]
            {
                NativeMethods.VK_LCONTROL,
                NativeMethods.VK_LMENU,
                CapsLockSwapKeys.CapsLockVirtualKey,
                NativeMethods.VK_TAB,
                NativeMethods.VK_LSHIFT
            };
            for (int index = 0; index < swapLabels.Length; index++)
            {
                CheckBox swapCheckBox = new CheckBox();
                swapCheckBox.Text = swapLabels[index];
                swapCheckBox.Tag = swapKeys[index];
                swapCheckBox.AutoSize = true;
                swapCheckBox.Margin = new Padding(0, 2, 14, 2);
                swapCheckBox.CheckedChanged += SwapOptionCheckedChanged;
                swapOptionPanel.Controls.Add(swapCheckBox);
                _swapOptionCheckBoxes.Add(swapCheckBox);
            }

            Button clearSwapButton = new Button();
            clearSwapButton.Text = "Clear All";
            clearSwapButton.Location = new Point(448, 16);
            clearSwapButton.Size = new Size(120, 27);
            clearSwapButton.Click += delegate
            {
                if (_draft.KeySwaps != null)
                {
                    _draft.KeySwaps.Clear();
                }
                RefreshSwapOptionChecks();
            };
            swapGroup.Controls.Add(clearSwapButton);

            RefreshSwapOptionChecks();
            UpdateSwapStatusText();

            GroupBox otherGroup = new GroupBox();
            otherGroup.Text = "Startup & Alerts";
            otherGroup.Location = new Point(12, 606);
            otherGroup.Size = new Size(600, 104);
            Controls.Add(otherGroup);

            _startupCheckBox = new CheckBox();
            _startupCheckBox.Text = "Run in the tray after Windows sign-in";
            _startupCheckBox.Location = new Point(18, 24);
            _startupCheckBox.Size = new Size(330, 24);
            _startupCheckBox.Checked = _draft.StartWithWindows;
            otherGroup.Controls.Add(_startupCheckBox);

            _autoAddPromptCheckBox = new CheckBox();
            _autoAddPromptCheckBox.Text = "Prompt to add newly opened programs";
            _autoAddPromptCheckBox.Location = new Point(18, 50);
            _autoAddPromptCheckBox.Size = new Size(330, 24);
            _autoAddPromptCheckBox.Checked = _draft.AutoAddPromptEnabled;
            otherGroup.Controls.Add(_autoAddPromptCheckBox);


            Button saveButton = new Button();
            saveButton.Text = "Save";
            saveButton.Location = new Point(426, 722);
            saveButton.Size = new Size(88, 30);
            saveButton.Click += delegate { SaveSettings(); };
            Controls.Add(saveButton);

            Button cancelButton = new Button();
            cancelButton.Text = "Cancel";
            cancelButton.Location = new Point(520, 722);
            cancelButton.Size = new Size(92, 30);
            cancelButton.DialogResult = DialogResult.Cancel;
            Controls.Add(cancelButton);

            AcceptButton = saveButton;
            CancelButton = cancelButton;
            FormClosed += delegate { _processMenu.Dispose(); _customHotkeyMenu.Dispose(); };
            UiAutoScale.Enable(this);
        }

        private static Icon LoadApplicationIcon()
        {
            try
            {
                using (Icon icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath))
                {
                    if (icon != null)
                    {
                        return (Icon)icon.Clone();
                    }
                }
            }
            catch
            {
            }
            return SystemIcons.Application;
        }
        private static CheckBox CreateShortcutCheckBox(string text, int x, int y, Control parent)
        {
            CheckBox checkBox = new CheckBox();
            checkBox.Text = text;
            checkBox.Location = new Point(x, y);
            checkBox.Size = new Size(230, 24);
            parent.Controls.Add(checkBox);
            return checkBox;
        }


        private bool AddProcess(string value)
        {
            string processName = AppSettings.NormalizeProcessName(value);
            if (processName == null)
            {
                MessageBox.Show("Enter a valid program name, for example game.exe.", "TokeIME", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }

            for (int index = 0; index < _processList.Items.Count; index++)
            {
                if (string.Equals(
                    _processList.Items[index].ToString(),
                    processName,
                    StringComparison.OrdinalIgnoreCase))
                {
                    _processList.SelectedIndex = index;
                    return false;
                }
            }

            int newIndex = _processList.Items.Add(processName);
            _processList.SelectedIndex = newIndex;
            return true;
        }

        private void RemoveSelectedProcess()
        {
            int selectedIndex = _processList.SelectedIndex;
            if (selectedIndex < 0)
            {
                return;
            }

            _processList.Items.RemoveAt(selectedIndex);
            if (_processList.Items.Count > 0)
            {
                _processList.SelectedIndex = Math.Min(selectedIndex, _processList.Items.Count - 1);
            }
        }


        private void SearchForPrograms(SoftwareSearchScope scope)
        {
            using (SoftwareSearchForm searchForm = new SoftwareSearchForm(string.Empty, scope))
            {
                if (searchForm.ShowDialog(this) == DialogResult.OK && searchForm.SelectedProcessName != null)
                {
                    AddProcess(searchForm.SelectedProcessName);

                }
            }
        }

        private void AddCustomHotkey()
        {
            List<HotkeyDefinition> existing = GetCustomHotkeysFromList();
            using (CustomHotkeyDialog dialog = new CustomHotkeyDialog(existing))
            {
                if (dialog.ShowDialog(this) == DialogResult.OK && dialog.Result != null)
                {
                    int newIndex = _customHotkeyList.Items.Add(dialog.Result.Clone());
                    _customHotkeyList.SelectedIndex = newIndex;
                }
            }
        }

        private void RemoveSelectedCustomHotkey()
        {
            int selectedIndex = _customHotkeyList.SelectedIndex;
            if (selectedIndex < 0)
            {
                return;
            }

            _customHotkeyList.Items.RemoveAt(selectedIndex);
            if (_customHotkeyList.Items.Count > 0)
            {
                _customHotkeyList.SelectedIndex = Math.Min(selectedIndex, _customHotkeyList.Items.Count - 1);
            }
        }

        private List<HotkeyDefinition> GetCustomHotkeysFromList()
        {
            List<HotkeyDefinition> hotkeys = new List<HotkeyDefinition>();
            for (int index = 0; index < _customHotkeyList.Items.Count; index++)
            {
                HotkeyDefinition hotkey = _customHotkeyList.Items[index] as HotkeyDefinition;
                if (hotkey != null && hotkey.IsValid)
                {
                    hotkeys.Add(hotkey.Clone());
                }
            }
            return hotkeys;
        }

        private KeySwapDefinition FindSwapForSource(int sourceKey)
        {
            if (_draft.KeySwaps == null)
            {
                return null;
            }

            for (int index = 0; index < _draft.KeySwaps.Count; index++)
            {
                KeySwapDefinition swap = _draft.KeySwaps[index];
                if (swap != null &&
                    (swap.SourceVirtualKey == sourceKey || swap.TargetVirtualKey == sourceKey))
                {
                    return swap;
                }
            }
            return null;
        }

        private int GetSwapPartner(int sourceKey)
        {
            KeySwapDefinition swap = FindSwapForSource(sourceKey);
            if (swap == null)
            {
                return 0;
            }
            return swap.SourceVirtualKey == sourceKey ? swap.TargetVirtualKey : swap.SourceVirtualKey;
        }

        private void RemoveSwapForSource(int sourceKey)
        {
            if (_draft.KeySwaps == null)
            {
                _draft.KeySwaps = new List<KeySwapDefinition>();
                return;
            }

            for (int index = _draft.KeySwaps.Count - 1; index >= 0; index--)
            {
                KeySwapDefinition swap = _draft.KeySwaps[index];
                if (swap == null ||
                    swap.SourceVirtualKey == sourceKey ||
                    swap.TargetVirtualKey == sourceKey)
                {
                    _draft.KeySwaps.RemoveAt(index);
                }
            }
        }

        private void SwapOptionCheckedChanged(object sender, EventArgs e)
        {
            if (_updatingSwapSelection)
            {
                return;
            }

            CheckBox changed = sender as CheckBox;
            if (changed == null)
            {
                return;
            }

            int sourceKey = (int)changed.Tag;
            if (!changed.Checked)
            {
                RemoveSwapForSource(sourceKey);
                RefreshSwapOptionChecks();
                return;
            }

            List<int> reservedKeys = new List<int>();
            if (_draft.KeySwaps != null)
            {
                for (int index = 0; index < _draft.KeySwaps.Count; index++)
                {
                    KeySwapDefinition swap = _draft.KeySwaps[index];
                    if (swap != null)
                    {
                        reservedKeys.Add(swap.SourceVirtualKey);
                        reservedKeys.Add(swap.TargetVirtualKey);
                    }
                }
            }

            using (SwapKeyDialog dialog = new SwapKeyDialog(sourceKey, reservedKeys))
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    RemoveSwapForSource(sourceKey);
                    if (_draft.KeySwaps == null)
                    {
                        _draft.KeySwaps = new List<KeySwapDefinition>();
                    }
                    _draft.KeySwaps.Add(new KeySwapDefinition
                    {
                        SourceVirtualKey = sourceKey,
                        TargetVirtualKey = dialog.SelectedVirtualKey
                    });
                }
            }
            RefreshSwapOptionChecks();
        }

        private void RefreshSwapOptionChecks()
        {
            _updatingSwapSelection = true;
            try
            {
                for (int index = 0; index < _swapOptionCheckBoxes.Count; index++)
                {
                    CheckBox box = _swapOptionCheckBoxes[index];
                    int sourceKey = (int)box.Tag;
                    int partner = GetSwapPartner(sourceKey);
                    box.Checked = partner != 0;
                    string sourceName = CapsLockSwapKeys.GetDisplayName(sourceKey);
                    box.Text = partner == 0
                        ? sourceName
                        : sourceName + " \u2194 " + CapsLockSwapKeys.GetDisplayName(partner);
                }
            }
            finally
            {
                _updatingSwapSelection = false;
            }
            UpdateSwapStatusText();
        }

        private void UpdateSwapStatusText()
        {
            _swapStatusLabel.Text = "Click a key to set a swap; click it again to clear.";
        }

        private void SaveSettings()
        {
            _draft.AutoLockEnabled = _autoLockCheckBox.Checked;
            _draft.AutoAddPromptEnabled = _autoAddPromptCheckBox.Checked;
            _draft.BlockCtrlShift = _ctrlShiftCheckBox.Checked;
            _draft.BlockAltShift = _altShiftCheckBox.Checked;
            _draft.BlockCtrlSpace = _ctrlSpaceCheckBox.Checked;
            _draft.RemapCapsLock = false;
            _draft.RemapCapsLockVirtualKey = CapsLockSwapKeys.DefaultVirtualKey;
            _draft.StartWithWindows = _startupCheckBox.Checked;

            List<string> processes = new List<string>();
            for (int index = 0; index < _processList.Items.Count; index++)
            {
                string processName = AppSettings.NormalizeProcessName(_processList.Items[index].ToString());
                if (processName != null)
                {
                    processes.Add(processName);
                }
            }
            _draft.Processes = processes;
            _draft.CustomHotkeys = GetCustomHotkeysFromList();

            Result = _draft;
            if (_saveHandler != null && !_saveHandler(_draft.Clone()))
            {
                return;
            }

            ToastForm.ShowFor(this, "Success");
        }
    }
}
