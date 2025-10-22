using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System.Runtime.InteropServices;
using static SafeKeyboard.Helpers.NativeInterop;

namespace SafeKeyboard.Tests.KeyboardHookServiceTesting.Helpers;

/// <summary>
/// Simulates keyboard events for testing the keyboard hook.
/// </summary>
public class KeyboardEventSimulator
{
    /// <summary>
    /// Creates a KBDLLHOOKSTRUCT for testing.
    /// </summary>
    public static nint CreateKeyEventStruct(uint vkCode, uint scanCode = 0, uint flags = 0)
    {
        var keyStruct = new KBDLLHOOKSTRUCT
        {
            VkCode = vkCode,
            ScanCode = scanCode,
            Flags = flags,
            Time = (uint)Environment.TickCount,
            DwExtraInfo = nint.Zero
        };

        nint ptr = Marshal.AllocHGlobal(Marshal.SizeOf(keyStruct));
        Marshal.StructureToPtr(keyStruct, ptr, false);
        return ptr;
    }

    /// <summary>
    /// Frees memory allocated for key event struct.
    /// </summary>
    public static void FreeKeyEventStruct(nint ptr)
    {
        if (ptr != nint.Zero)
        {
            Marshal.FreeHGlobal(ptr);
        }
    }

    /// <summary>
    /// Simulates a key down event.
    /// </summary>
    public static KeyEventData KeyDown(uint vkCode)
    {
        return new KeyEventData
        {
            NCode = 0,
            WParam = WM_KEYDOWN,
            LParam = CreateKeyEventStruct(vkCode)
        };
    }

    /// <summary>
    /// Simulates a key up event.
    /// </summary>
    public static KeyEventData KeyUp(uint vkCode)
    {
        return new KeyEventData
        {
            NCode = 0,
            WParam = WM_KEYUP,
            LParam = CreateKeyEventStruct(vkCode)
        };
    }

    /// <summary>
    /// Simulates a system key down event (used for Alt key).
    /// </summary>
    public static KeyEventData SysKeyDown(uint vkCode)
    {
        return new KeyEventData
        {
            NCode = 0,
            WParam = WM_SYSKEYDOWN,
            LParam = CreateKeyEventStruct(vkCode)
        };
    }

    /// <summary>
    /// Simulates a system key up event.
    /// </summary>
    public static KeyEventData SysKeyUp(uint vkCode)
    {
        return new KeyEventData
        {
            NCode = 0,
            WParam = WM_SYSKEYUP,
            LParam = CreateKeyEventStruct(vkCode)
        };
    }

    public class KeyEventData : IDisposable
    {
        public int NCode { get; set; }
        public nint WParam { get; set; }
        public nint LParam { get; set; }

        public void Dispose()
        {
            FreeKeyEventStruct(LParam);
        }
    }

    // Virtual Key Codes
    public const uint VK_LCONTROL = 0xA2;
    public const uint VK_RCONTROL = 0xA3;
    public const uint VK_LMENU = 0xA4; // Alt
    public const uint VK_RMENU = 0xA5; // Alt
    public const uint VK_F4 = 0x73;
    public const uint VK_A = 0x41;
    public const uint VK_ESCAPE = 0x1B;

    // Window Messages
    public const nint WM_KEYDOWN = 0x0100;
    public const nint WM_KEYUP = 0x0101;
    public const nint WM_SYSKEYDOWN = 0x0104;
    public const nint WM_SYSKEYUP = 0x0105;
}
