using System.ComponentModel;
using System.Runtime.InteropServices;

namespace ColdWatersModWebApp.Services;

internal static partial class NativeMethods
{
    public const uint INPUT_KEYBOARD = 1;

    public const uint KEYEVENTF_EXTENDEDKEY = 0x0001;
    public const uint KEYEVENTF_KEYUP = 0x0002;
    public const uint KEYEVENTF_SCANCODE = 0x0008;

    private const ushort ExtendedScanCodePrefix = 0xE000;

    [StructLayout(LayoutKind.Sequential)]
    public struct INPUT
    {
        public uint type;
        public InputUnion data;
    }

    [StructLayout(LayoutKind.Explicit)]
    public struct InputUnion
    {
        [FieldOffset(0)]
        public MOUSEINPUT mi;

        [FieldOffset(0)]
        public KEYBDINPUT ki;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct MOUSEINPUT
    {
        public int dx;
        public int dy;
        public uint mouseData;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct KEYBDINPUT
    {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [LibraryImport("user32.dll", SetLastError = true)]
    public static partial uint SendInput(uint nInputs, Span<INPUT> pInputs, int cbSize);

    public static void SendKey(NativeKeyCode keyCode, bool keyUp)
    {
        ushort scanCode = (ushort)keyCode;
        bool extended = (scanCode & 0xFF00) == ExtendedScanCodePrefix;
        if (extended)
        {
            scanCode &= 0x00FF;
        }

        Span<INPUT> inputs = stackalloc INPUT[1];
        inputs[0].type = INPUT_KEYBOARD;
        inputs[0].data = new InputUnion
        {
            ki = new KEYBDINPUT
            {
                wVk = 0,
                wScan = scanCode,
                dwFlags = KEYEVENTF_SCANCODE
                    | (extended ? KEYEVENTF_EXTENDEDKEY : 0)
                    | (keyUp ? KEYEVENTF_KEYUP : 0)
            }
        };
        
        uint result = SendInput(
            1,
            inputs,
            Marshal.SizeOf<INPUT>());

        if (result != 1)
        {
            throw new Win32Exception(
                Marshal.GetLastWin32Error());
        }
    }
}
