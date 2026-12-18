using System;
using System.Collections.Generic;

namespace TokeIME
{
    public sealed class KeySwapDefinition
    {
        public int SourceVirtualKey { get; set; }
        public int TargetVirtualKey { get; set; }
    }

    internal sealed class SwapKeyOption
    {
        public SwapKeyOption(int virtualKey, string displayName)
        {
            VirtualKey = virtualKey;
            DisplayName = displayName;
        }

        public int VirtualKey { get; private set; }
        public string DisplayName { get; private set; }
    }

    internal static class CapsLockSwapKeys
    {
        internal const int DisabledVirtualKey = 0;
        internal const int DefaultVirtualKey = 0x70;
        internal const int CapsLockVirtualKey = 0x14;

        private static readonly SwapKeyOption[] AllOptions = CreateOptions();

        internal static SwapKeyOption[] Options
        {
            get { return AllOptions; }
        }

        internal static bool IsAllowed(int virtualKey)
        {
            if (virtualKey <= 0)
            {
                return false;
            }

            for (int index = 0; index < AllOptions.Length; index++)
            {
                if (AllOptions[index].VirtualKey == virtualKey)
                {
                    return true;
                }
            }
            return false;
        }

        internal static bool IsAllowedSwapSource(int virtualKey)
        {
            return virtualKey == 0xA2 ||
                   virtualKey == 0xA4 ||
                   virtualKey == CapsLockVirtualKey ||
                   virtualKey == 0x09 ||
                   virtualKey == 0xA0;
        }

        internal static bool IsAllowedSwapTarget(int virtualKey)
        {
            return virtualKey == CapsLockVirtualKey || IsAllowed(virtualKey);
        }

        internal static string GetDisplayName(int virtualKey)
        {
            if (virtualKey == CapsLockVirtualKey)
            {
                return "CapsLk";
            }

            for (int index = 0; index < AllOptions.Length; index++)
            {
                if (AllOptions[index].VirtualKey == virtualKey)
                {
                    return AllOptions[index].DisplayName;
                }
            }
            return "VK 0x" + virtualKey.ToString("X2");
        }

        private static SwapKeyOption[] CreateOptions()
        {
            List<SwapKeyOption> options = new List<SwapKeyOption>();
            options.Add(new SwapKeyOption(DisabledVirtualKey, "CapsLk"));
            options.Add(new SwapKeyOption(0xA4, "Alt"));
            options.Add(new SwapKeyOption(0xA2, "Ctrl"));
            options.Add(new SwapKeyOption(0xA0, "Shift"));
            options.Add(new SwapKeyOption(0x09, "Tab"));
            options.Add(new SwapKeyOption(0x1B, "Esc"));
            options.Add(new SwapKeyOption(0x20, "Space"));
            options.Add(new SwapKeyOption(0x0D, "Enter"));
            options.Add(new SwapKeyOption(0x08, "Backspace"));
            options.Add(new SwapKeyOption(0x2D, "Insert"));
            options.Add(new SwapKeyOption(0x2E, "Delete"));
            options.Add(new SwapKeyOption(0x24, "Home"));
            options.Add(new SwapKeyOption(0x23, "End"));
            options.Add(new SwapKeyOption(0x21, "Page Up"));
            options.Add(new SwapKeyOption(0x22, "Page Down"));
            options.Add(new SwapKeyOption(0x26, "Up"));
            options.Add(new SwapKeyOption(0x28, "Down"));
            options.Add(new SwapKeyOption(0x25, "Left"));
            options.Add(new SwapKeyOption(0x27, "Right"));
            for (int key = 0x41; key <= 0x5A; key++)
            {
                options.Add(new SwapKeyOption(key, ((char)key).ToString()));
            }
            for (int key = 0x30; key <= 0x39; key++)
            {
                options.Add(new SwapKeyOption(key, ((char)key).ToString()));
            }
            for (int key = 0x70; key <= 0x7B; key++)
            {
                options.Add(new SwapKeyOption(key, "F" + (key - 0x70 + 1)));
            }
            return options.ToArray();
        }
    }
}
