using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;

namespace TokeIME
{
    internal static class NativeMethods
    {
        internal const int WH_KEYBOARD_LL = 13;
        internal const uint EVENT_SYSTEM_FOREGROUND = 0x0003;
        internal const uint WINEVENT_OUTOFCONTEXT = 0x0000;
        internal const uint KEYEVENTF_KEYUP = 0x0002;
        internal const int WM_KEYDOWN = 0x0100;
        internal const int WM_KEYUP = 0x0101;
        internal const int WM_SYSKEYDOWN = 0x0104;
        internal const int WM_SYSKEYUP = 0x0105;

        internal const int VK_SHIFT = 0x10;
        internal const int VK_CONTROL = 0x11;
        internal const int VK_MENU = 0x12;
        internal const int VK_CAPITAL = 0x14;
        internal const int VK_SPACE = 0x20;
        internal const int VK_TAB = 0x09;
        internal const int VK_LWIN = 0x5B;
        internal const int VK_RWIN = 0x5C;
        internal const int VK_LSHIFT = 0xA0;
        internal const int VK_LCONTROL = 0xA2;
        internal const int VK_RCONTROL = 0xA3;
        internal const int VK_LMENU = 0xA4;
        internal const int VK_RMENU = 0xA5;
        internal const int VK_RSHIFT = 0xA1;

        internal delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        internal delegate void WinEventDelegate(
            IntPtr hWinEventHook,
            uint eventType,
            IntPtr hwnd,
            int idObject,
            int idChild,
            uint dwEventThread,
            uint dwmsEventTime);

        [StructLayout(LayoutKind.Sequential)]
        internal struct KbdLlHookStruct
        {
            public uint vkCode;
            public uint scanCode;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        internal static extern IntPtr SetWindowsHookEx(
            int idHook,
            LowLevelKeyboardProc lpfn,
            IntPtr hMod,
            uint dwThreadId);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        internal static extern IntPtr CallNextHookEx(
            IntPtr hhk,
            int nCode,
            IntPtr wParam,
            IntPtr lParam);

        [DllImport("user32.dll")]
        internal static extern short GetAsyncKeyState(int vKey);

        [DllImport("user32.dll")]
        internal static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        [DllImport("user32.dll")]
        internal static extern uint MapVirtualKey(uint uCode, uint uMapType);

        [DllImport("user32.dll")]
        internal static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        internal static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

        [DllImport("user32.dll")]
        internal static extern IntPtr SetWinEventHook(
            uint eventMin,
            uint eventMax,
            IntPtr hmodWinEventProc,
            WinEventDelegate lpfnWinEventProc,
            uint idProcess,
            uint idThread,
            uint dwFlags);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool UnhookWinEvent(IntPtr hWinEventHook);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool IsIconic(IntPtr hWnd);

        [DllImport("dwmapi.dll")]
        internal static extern int DwmGetWindowAttribute(
            IntPtr hWnd,
            int attribute,
            out int value,
            int valueSize);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        internal static extern IntPtr GetModuleHandle(string moduleName);

        internal static bool IsKeyDown(int virtualKey)
        {
            return (GetAsyncKeyState(virtualKey) & 0x8000) != 0;
        }

        internal static bool IsMainWindowVisible(IntPtr windowHandle)
        {
            if (windowHandle == IntPtr.Zero ||
                !IsWindowVisible(windowHandle) ||
                IsIconic(windowHandle))
            {
                return false;
            }

            try
            {
                int cloaked;
                if (DwmGetWindowAttribute(windowHandle, 14, out cloaked, sizeof(int)) == 0 && cloaked != 0)
                {
                    return false;
                }
            }
            catch
            {
            }
            return true;
        }

        internal static string GetForegroundProcessName()
        {
            IntPtr foregroundWindow = GetForegroundWindow();
            if (!IsMainWindowVisible(foregroundWindow))
            {
                return string.Empty;
            }

            uint processId;
            GetWindowThreadProcessId(foregroundWindow, out processId);
            if (processId == 0)
            {
                return string.Empty;
            }

            try
            {
                using (Process process = Process.GetProcessById((int)processId))
                {
                    return process.ProcessName + ".exe";
                }
            }
            catch (ArgumentException)
            {
                return string.Empty;
            }
            catch (InvalidOperationException)
            {
                return string.Empty;
            }
            catch (Win32Exception)
            {
                return string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }
    }

    internal static class IconLoader
    {
        [DllImport("shell32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern uint ExtractIconEx(
            string lpszFile,
            int nIconIndex,
            IntPtr[] phiconLarge,
            IntPtr[] phiconSmall,
            uint nIcons);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        internal static Icon Load(string iconPath, int iconIndex)
        {
            if (string.IsNullOrWhiteSpace(iconPath))
            {
                return null;
            }

            string path;
            try
            {
                path = Environment.ExpandEnvironmentVariables(iconPath.Trim().Trim('"'));
                if (!File.Exists(path))
                {
                    return null;
                }
            }
            catch
            {
                return null;
            }

            try
            {
                IntPtr[] largeIcons = new IntPtr[1];
                uint extracted = ExtractIconEx(path, iconIndex, largeIcons, null, 1);
                if (extracted > 0 && largeIcons[0] != IntPtr.Zero)
                {
                    try
                    {
                        return (Icon)Icon.FromHandle(largeIcons[0]).Clone();
                    }
                    finally
                    {
                        DestroyIcon(largeIcons[0]);
                    }
                }
            }
            catch
            {
            }

            if (iconIndex == 0)
            {
                try
                {
                    return new Icon(path);
                }
                catch
                {
                }

                try
                {
                    return Icon.ExtractAssociatedIcon(path);
                }
                catch
                {
                }
            }

            return null;
        }

        internal static bool IsRasterImagePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return false;
            }

            try
            {
                string extension = Path.GetExtension(path.Trim());
                return string.Equals(extension, ".png", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(extension, ".bmp", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(extension, ".jpg", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(extension, ".jpeg", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(extension, ".gif", StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        internal static Bitmap LoadBitmap(string imagePath)
        {
            try
            {
                string path = Environment.ExpandEnvironmentVariables(imagePath.Trim().Trim('"'));
                if (!File.Exists(path))
                {
                    return null;
                }

                using (Image image = Image.FromFile(path))
                {
                    return new Bitmap(image);
                }
            }
            catch
            {
                return null;
            }
        }

        internal static bool TryParseIconLocation(string iconLocation, out string iconPath, out int iconIndex)
        {
            iconPath = null;
            iconIndex = 0;
            if (string.IsNullOrWhiteSpace(iconLocation))
            {
                return false;
            }

            string value;
            try
            {
                value = Environment.ExpandEnvironmentVariables(iconLocation.Trim());
            }
            catch
            {
                return false;
            }

            int comma = value.LastIndexOf(',');
            if (comma > 0)
            {
                int parsedIndex;
                if (int.TryParse(value.Substring(comma + 1).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out parsedIndex))
                {
                    iconIndex = parsedIndex;
                    value = value.Substring(0, comma);
                }
            }

            value = value.Trim();
            if (value.Length >= 2 && value[0] == '"' && value[value.Length - 1] == '"')
            {
                value = value.Substring(1, value.Length - 2).Trim();
            }
            if (value.Length == 0)
            {
                return false;
            }

            try
            {
                value = Path.GetFullPath(value);
            }
            catch
            {
                return false;
            }

            if (!File.Exists(value))
            {
                return false;
            }

            iconPath = value;
            return true;
        }
    }
}
