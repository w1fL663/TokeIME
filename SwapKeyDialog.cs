using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace TokeIME
{
    internal sealed class SwapKeyDialog : Form
    {
        private readonly Label _promptLabel;
        private readonly Label _statusLabel;
        private readonly NativeMethods.LowLevelKeyboardProc _hookCallback;
        private readonly int _sourceVirtualKey;
        private readonly IList<int> _reservedKeys;
        private IntPtr _hookHandle;

        public int SelectedVirtualKey { get; private set; }

        public SwapKeyDialog(int sourceVirtualKey, IList<int> reservedKeys)
        {
            _sourceVirtualKey = sourceVirtualKey;
            _reservedKeys = reservedKeys ?? new List<int>();
            _hookCallback = CaptureHookCallback;
            Text = "Choose Swap Key";
            Font = SystemFonts.MessageBoxFont;
            UiAutoScale.Prepare(this);
            ClientSize = new Size(440, 180);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;

            _promptLabel = new Label();
            _promptLabel.Text = "Press the key to swap with " + CapsLockSwapKeys.GetDisplayName(sourceVirtualKey);
            _promptLabel.Font = new Font(Font.FontFamily, Math.Min(Font.Size + 3F, 18F), FontStyle.Bold, GraphicsUnit.Point);
            _promptLabel.Location = new Point(20, 22);
            _promptLabel.Size = new Size(400, 30);
            Controls.Add(_promptLabel);

            Label hintLabel = new Label();
            hintLabel.Text = "Click Cancel or press the same key to cancel.";
            hintLabel.Location = new Point(20, 62);
            hintLabel.Size = new Size(400, 22);
            Controls.Add(hintLabel);

            _statusLabel = new Label();
            _statusLabel.Text = "Waiting for a key...";
            _statusLabel.Location = new Point(20, 94);
            _statusLabel.Size = new Size(400, 24);
            _statusLabel.Font = new Font(Font.FontFamily, Math.Min(Font.Size + 1F, 14F), FontStyle.Bold, GraphicsUnit.Point);
            Controls.Add(_statusLabel);

            Button cancelButton = new Button();
            cancelButton.Text = "Cancel";
            cancelButton.Location = new Point(330, 136);
            cancelButton.Size = new Size(90, 28);
            cancelButton.DialogResult = DialogResult.Cancel;
            Controls.Add(cancelButton);
            CancelButton = cancelButton;

            Shown += delegate { InstallCaptureHook(); };
            FormClosed += delegate { UninstallCaptureHook(); };
            UiAutoScale.Enable(this);
        }

        private void InstallCaptureHook()
        {
            if (_hookHandle != IntPtr.Zero)
            {
                return;
            }

            try
            {
                _hookHandle = NativeMethods.SetWindowsHookEx(
                    NativeMethods.WH_KEYBOARD_LL,
                    _hookCallback,
                    NativeMethods.GetModuleHandle(null),
                    0);
            }
            catch
            {
                _hookHandle = IntPtr.Zero;
            }

            if (_hookHandle == IntPtr.Zero)
            {
                _statusLabel.Text = "Unable to capture keyboard input. Click Cancel.";
                _statusLabel.ForeColor = Color.Firebrick;
            }
        }

        private void UninstallCaptureHook()
        {
            if (_hookHandle != IntPtr.Zero)
            {
                NativeMethods.UnhookWindowsHookEx(_hookHandle);
                _hookHandle = IntPtr.Zero;
            }
        }

        private IntPtr CaptureHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                try
                {
                    NativeMethods.KbdLlHookStruct data =
                        (NativeMethods.KbdLlHookStruct)Marshal.PtrToStructure(
                            lParam,
                            typeof(NativeMethods.KbdLlHookStruct));

                    bool keyDown = wParam == (IntPtr)NativeMethods.WM_KEYDOWN ||
                                   wParam == (IntPtr)NativeMethods.WM_SYSKEYDOWN;
                    if (keyDown)
                    {
                        int virtualKey = (int)data.vkCode;
                        if (virtualKey == _sourceVirtualKey)
                        {
                            DialogResult = DialogResult.Cancel;
                            Close();
                            return (IntPtr)1;
                        }

                        bool supported = virtualKey == CapsLockSwapKeys.CapsLockVirtualKey ||
                                         CapsLockSwapKeys.IsAllowed(virtualKey);
                        if (supported && _reservedKeys.Contains(virtualKey))
                        {
                            _statusLabel.Text = "This key is already used by another swap. Cancel it first.";
                            _statusLabel.ForeColor = Color.Firebrick;
                            return (IntPtr)1;
                        }

                        if (supported)
                        {
                            SelectedVirtualKey = virtualKey;
                            DialogResult = DialogResult.OK;
                            Close();
                            return (IntPtr)1;
                        }

                        _statusLabel.Text = "This key is not supported. Press another key.";
                        _statusLabel.ForeColor = Color.Firebrick;
                    }

                    return (IntPtr)1;
                }
                catch
                {
                }
            }

            return NativeMethods.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
        }
    }
}
