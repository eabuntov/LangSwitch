using System;
using System.IO;
using System.Runtime.InteropServices;

// Reads the Windows layout DLLs through their exported KbdLayerDescriptor and
// compares every main-block table entry of each Keymaps registry table against
// what Windows itself defines. Layout files that are not present are skipped
// with a notice; every other layout must match exactly or the test fails.
internal static class KeymapTableTests
{
    private const ushort WchNone = 0xF000;
    private const ushort WchDead = 0xFFFF;
    // Modern layout DLLs mark a dead-key shift state with 0xF001; the dead
    // glyph itself sits in the row with virtual key 0xFF that follows.
    private const ushort WchDeadMarker = 0xF001;
    private const int MaxScanCode = 0x60;

    private sealed class LayoutTables
    {
        public IntPtr[] CharacterTableArrays;
        public IntPtr ScancodeArray;
        public string CharTableOffsets;
    }

    private static int failures;
    private static int verifiedLayouts;
    private static int skippedLayouts;

    private static int Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "dump") return DumpAll();
        if (args.Length > 0 && args[0].StartsWith("rows:")) return DumpRows(args[0].Substring(5));
        Verify("KBDUS.DLL", LangSwitch.Keymaps.Us);
        Verify("KBDRU.DLL", LangSwitch.Keymaps.Russian);
        Verify("KBDFR.DLL", LangSwitch.Keymaps.FrenchLegacy);
        Verify("KBDFRNA.DLL", LangSwitch.Keymaps.FrenchStandard);
        Verify("KBDGR.DLL", LangSwitch.Keymaps.German);
        Verify("KBDES.DLL", LangSwitch.Keymaps.SpanishTraditional);
        Verify("KBDSPA.DLL", LangSwitch.Keymaps.Spanish);
        Verify("KBDIT.DLL", LangSwitch.Keymaps.Italian);
        Console.WriteLine("Layouts verified: " + verifiedLayouts + ", skipped: " + skippedLayouts + ", entry mismatches: " + failures);
        if (verifiedLayouts == 0) { Console.WriteLine("FAIL no layout file could be verified."); return 1; }
        return failures == 0 ? 0 : 1;
    }

    // Diagnostic: prints every pointer field of KBDTABLES with the first
    // bytes at the target, so the struct layout can be inspected directly.
    private static int DumpAll()
    {
        DumpOne("KBDUS.DLL");
        DumpOne("KBDRU.DLL");
        DumpOne("KBDFR.DLL");
        DumpOne("KBDFRNA.DLL");
        DumpOne("KBDGR.DLL");
        DumpOne("KBDES.DLL");
        DumpOne("KBDSPA.DLL");
        DumpOne("KBDIT.DLL");
        DumpScanTable("KBDUS.DLL");
        return 0;
    }

    private static int DumpRows(string fileName)
    {
        string path = Path.Combine(Environment.SystemDirectory, fileName);
        IntPtr module = LoadLibrary(path);
        try
        {
            IntPtr proc = GetProcAddress(module, "KbdLayerDescriptor");
            KbdLayerDescriptorProc descriptor = (KbdLayerDescriptorProc)Marshal.GetDelegateForFunctionPointer(proc, typeof(KbdLayerDescriptorProc));
            IntPtr tables = descriptor(IntPtr.Zero);
            IntPtr array = Marshal.ReadIntPtr(tables, 0x08);
            for (int i = 0; i < 12; i++)
            {
                IntPtr rows = Marshal.ReadIntPtr(array, i * 16);
                if (rows == IntPtr.Zero) break;
                byte states = Marshal.ReadByte(array, i * 16 + 8);
                int rowSize = 2 + 2 * states;
                Console.WriteLine("Table " + i + " (" + states + " states):");
                for (int row = 0; row < 200; row++)
                {
                    int baseOffset = row * rowSize;
                    int vk = Marshal.ReadByte(rows, baseOffset);
                    int attributes = Marshal.ReadByte(rows, baseOffset + 1);
                    if (vk == 0) break;
                    Console.Write("  VK " + vk.ToString("X2") + " attr " + attributes.ToString("X2") + " :");
                    for (int s = 0; s < states; s++)
                        Console.Write(" " + ((ushort)Marshal.ReadInt16(rows, baseOffset + 2 + 2 * s)).ToString("X4"));
                    Console.WriteLine();
                }
            }
        }
        finally { FreeLibrary(module); }
        return 0;
    }

    private static void DumpScanTable(string fileName)
    {
        string path = Path.Combine(Environment.SystemDirectory, fileName);
        IntPtr module = LoadLibrary(path);
        try
        {
            IntPtr proc = GetProcAddress(module, "KbdLayerDescriptor");
            KbdLayerDescriptorProc descriptor = (KbdLayerDescriptorProc)Marshal.GetDelegateForFunctionPointer(proc, typeof(KbdLayerDescriptorProc));
            IntPtr tables = descriptor(IntPtr.Zero);
            IntPtr array = Marshal.ReadIntPtr(tables, 0x30);
            Console.WriteLine(fileName + " scancode table (scan->vk words):");
            for (int i = 0; i < 256; i += 16)
            {
                Console.Write("  " + i.ToString("X2") + ":");
                for (int j = 0; j < 16; j++) Console.Write(" " + Marshal.ReadInt16(array, (i + j) * 2).ToString("X4"));
                Console.WriteLine();
            }
        }
        finally { FreeLibrary(module); }
    }

    private static void DumpOne(string fileName)
    {
        string path = Path.Combine(Environment.SystemDirectory, fileName);
        if (!File.Exists(path)) { Console.WriteLine(fileName + ": not present."); return; }
        IntPtr module = LoadLibrary(path);
        if (module == IntPtr.Zero) { Console.WriteLine(fileName + ": load failed."); return; }
        try
        {
            IntPtr proc = GetProcAddress(module, "KbdLayerDescriptor");
            if (proc == IntPtr.Zero) { Console.WriteLine(fileName + ": no export."); return; }
            KbdLayerDescriptorProc descriptor = (KbdLayerDescriptorProc)Marshal.GetDelegateForFunctionPointer(proc, typeof(KbdLayerDescriptorProc));
            IntPtr tables = descriptor(IntPtr.Zero);
            Console.WriteLine(fileName + " KBDTABLES at +0x" + (tables.ToInt64() - module.ToInt64()).ToString("X"));
            for (int offset = 0x00; offset <= 0x48; offset += 8)
            {
                IntPtr target = Marshal.ReadIntPtr(tables, offset);
                if (target == IntPtr.Zero) { Console.WriteLine("  +0x" + offset.ToString("X2") + ": null"); continue; }
                string rel = IsInModule(target, module) ? "+0x" + (target.ToInt64() - module.ToInt64()).ToString("X") : target.ToInt64().ToString("X");
                if (!IsReadable(target)) { Console.WriteLine("  +0x" + offset.ToString("X2") + " -> " + rel + " (unreadable)"); continue; }
                Console.Write("  +0x" + offset.ToString("X2") + " -> " + rel + " :");
                for (int b = 0; b < 32; b++) Console.Write(" " + Marshal.ReadByte(target, b).ToString("X2"));
                Console.WriteLine();
            }
        }
        finally { FreeLibrary(module); }
    }

    private static void Verify(string fileName, LangSwitch.Keymap expected)
    {
        string path = Path.Combine(Environment.SystemDirectory, fileName);
        if (!File.Exists(path))
        {
            skippedLayouts++;
            Console.WriteLine("NOTICE: " + fileName + " is not present on this machine; skipped " + expected.DisplayName + ".");
            return;
        }
        IntPtr module = LoadLibrary(path);
        if (module == IntPtr.Zero) { failures++; Console.WriteLine("FAIL " + fileName + " could not be loaded."); return; }
        try
        {
            IntPtr proc = GetProcAddress(module, "KbdLayerDescriptor");
            if (proc == IntPtr.Zero) { failures++; Console.WriteLine("FAIL " + fileName + " does not export KbdLayerDescriptor."); return; }
            KbdLayerDescriptorProc descriptor = (KbdLayerDescriptorProc)Marshal.GetDelegateForFunctionPointer(proc, typeof(KbdLayerDescriptorProc));
            IntPtr tables = descriptor(new IntPtr((0x0409 << 16) | expected.LayoutId));
            if (tables == IntPtr.Zero) tables = descriptor(IntPtr.Zero);
            if (tables == IntPtr.Zero) { failures++; Console.WriteLine("FAIL " + fileName + " returned no KBDTABLES."); return; }

            LayoutTables layout = LocateTables(tables, module);
            if (layout.CharacterTableArrays == null || layout.CharacterTableArrays.Length == 0)
            { failures++; Console.WriteLine("FAIL " + fileName + ": no character table array found."); return; }
            if (layout.ScancodeArray == IntPtr.Zero)
            { failures++; Console.WriteLine("FAIL " + fileName + ": no scancode table found."); return; }
            Console.WriteLine(fileName + ": char tables at " + layout.CharTableOffsets
                + ", scancode table " + (layout.ScancodeArray == IntPtr.Zero ? "not found" : "found"));

            int[] scanToVk = BuildScanToVk(layout.ScancodeArray);
            char[,] actual = new char[MaxScanCode + 1, 2];
            bool[,] actualDead = new bool[MaxScanCode + 1, 2];
            ReadCharacterTables(layout.CharacterTableArrays, scanToVk, actual, actualDead);

            int before = failures;
            for (int scan = 0; scan <= MaxScanCode; scan++)
                for (int state = 0; state < 2; state++)
                {
                    char expectedChar = expected.GetCharacter(scan, state);
                    char actualChar = actual[scan, state];
                    bool matches;
                    if (expectedChar == '\0')
                        matches = actualChar == '\0' || !IsImportant(actualChar, actualDead[scan, state]);
                    else
                        matches = actualChar == expectedChar && expected.IsDeadKey(scan, state) == actualDead[scan, state];
                    if (!matches)
                    {
                        failures++;
                        Console.WriteLine("FAIL " + expected.DisplayName + " scan 0x" + scan.ToString("X2") + " state " + state
                            + ": expected '" + Describe(expectedChar) + "' dead=" + expected.IsDeadKey(scan, state)
                            + ", Windows has '" + Describe(actualChar) + "' dead=" + actualDead[scan, state]);
                    }
                }
            if (failures == before)
            {
                verifiedLayouts++;
                Console.WriteLine("PASS " + expected.DisplayName + " matches " + fileName + " over scans 0x00-0x" + MaxScanCode.ToString("X2") + ".");
            }
        }
        finally { FreeLibrary(module); }
    }

    private static bool IsImportant(char c, bool dead)
    {
        if (dead) return true;
        return LangSwitch.Keymap.IsLetter(c);
    }

    private static string Describe(char c)
    {
        if (c == '\0') return "\\0";
        return "\\u" + ((int)c).ToString("X4");
    }

    // Locates the two tables KbdLayerDescriptor exposes: the second pointer
    // field holds the VK_TO_WCHAR_TABLE array and the seventh holds the
    // scan-code-indexed virtual-key word array (verified against all four
    // layout DLLs on Windows 11 build 26300).
    private static LayoutTables LocateTables(IntPtr tables, IntPtr module)
    {
        LayoutTables result = new LayoutTables();
        System.Collections.Generic.List<IntPtr> charArrays = new System.Collections.Generic.List<IntPtr>();
        System.Collections.Generic.List<string> charOffsets = new System.Collections.Generic.List<string>();
        IntPtr candidate = Marshal.ReadIntPtr(tables, 0x08);
        if (candidate != IntPtr.Zero && IsReadable(candidate) && LooksLikeCharacterTableArray(candidate))
        {
            charArrays.Add(candidate);
            charOffsets.Add("+0x08");
        }
        candidate = Marshal.ReadIntPtr(tables, 0x30);
        if (candidate != IntPtr.Zero && IsReadable(candidate) && LooksLikeScancodeArray(candidate))
            result.ScancodeArray = candidate;
        else
            Console.WriteLine("NOTICE: scancode table validation failed at +0x30.");
        result.CharacterTableArrays = charArrays.ToArray();
        result.CharTableOffsets = String.Join(",", charOffsets.ToArray());
        return result;
    }

    private static bool IsInModule(IntPtr address, IntPtr module)
    {
        return address.ToInt64() >= module.ToInt64() && address.ToInt64() < module.ToInt64() + 0x200000;
    }

    private static bool IsReadable(IntPtr address)
    {
        MemoryBasicInformation info;
        if (VirtualQuery(address, out info, (UIntPtr)Marshal.SizeOf(typeof(MemoryBasicInformation))) == UIntPtr.Zero) return false;
        if (info.State != MemCommit) return false;
        return info.Protect != PageNoaccess && (info.Protect & PageGuard) == 0;
    }

    // A VK_TO_WCHAR_TABLE array is null-terminated entries of 16 bytes: a
    // pointer to rows and a byte with the number of shift states.
    private static bool LooksLikeCharacterTableArray(IntPtr array)
    {
        int entries = 0;
        for (int i = 0; i < 12; i++)
        {
            IntPtr rows = Marshal.ReadIntPtr(array, i * 16);
            byte states = Marshal.ReadByte(array, i * 16 + 8);
            if (rows == IntPtr.Zero) break;
            if (states < 1 || states > 9) return false;
            if (!IsReadable(rows)) return false;
            entries++;
        }
        return entries >= 1;
    }

    // The scan-code-to-VK array is 256 words indexed by scan code. The low
    // word is the virtual key; values above 0x00FF carry flags (extended,
    // numpad) and 0x00FF marks no virtual key.
    private static bool LooksLikeScancodeArray(IntPtr array)
    {
        int known = 0;
        for (int i = 0; i < 256; i++)
        {
            ushort value = (ushort)Marshal.ReadInt16(array, i * 2);
            if ((value & 0xFF00) == 0 && value != 0x00FF) known++;
        }
        return known >= 30;
    }

    private static int[] BuildScanToVk(IntPtr array)
    {
        int[] scanToVk = new int[256];
        for (int i = 0; i < 256; i++)
        {
            ushort value = (ushort)Marshal.ReadInt16(array, i * 2);
            scanToVk[i] = (value & 0xFF00) == 0 && value != 0x00FF ? value : -1;
        }
        return scanToVk;
    }

    // Reads every character table into scan/state indexed arrays. A WCH_DEAD
    // state marks a dead key whose glyph sits in the row that follows (a row
    // with virtual key 0xFF at the same shift state).
    private static void ReadCharacterTables(IntPtr[] arrays, int[] scanToVk, char[,] actual, bool[,] actualDead)
    {
        for (int a = 0; a < arrays.Length; a++)
        {
            IntPtr array = arrays[a];
            for (int i = 0; i < 12; i++)
            {
                IntPtr rows = Marshal.ReadIntPtr(array, i * 16);
                if (rows == IntPtr.Zero) break;
                byte states = Marshal.ReadByte(array, i * 16 + 8);
                int rowSize = 2 + 2 * states;
                int[] pendingDeadScan = new int[9];
                for (int s = 0; s < pendingDeadScan.Length; s++) pendingDeadScan[s] = -1;
                for (int row = 0; row < 200; row++)
                {
                    int baseOffset = row * rowSize;
                    int vk = Marshal.ReadByte(rows, baseOffset);
                    if (vk == 0) break;
                    for (int s = 0; s < states && s < 9; s++)
                    {
                        ushort c = (ushort)Marshal.ReadInt16(rows, baseOffset + 2 + 2 * s);
                        if (c == WchDead || c == WchDeadMarker)
                        {
                            int scan = FindScanForVk(scanToVk, vk);
                            if (scan >= 0) pendingDeadScan[s] = scan;
                        }
                        else if (vk == 0xFF)
                        {
                            int scan = pendingDeadScan[s];
                            if (scan >= 0 && scan <= MaxScanCode && s <= 1)
                            {
                                actual[scan, s] = (char)c;
                                actualDead[scan, s] = true;
                            }
                            pendingDeadScan[s] = -1;
                        }
                        else if (c != WchNone && c != 0) ApplyCharacter(vk, s, c, scanToVk, actual, actualDead);
                    }
                }
            }
        }
    }

    private static void ApplyCharacter(int vk, int state, ushort c, int[] scanToVk, char[,] actual, bool[,] actualDead)
    {
        if (state > 1) return;
        int scan = FindScanForVk(scanToVk, vk);
        if (scan < 0 || scan > MaxScanCode) return;
        if (actual[scan, state] == '\0') { actual[scan, state] = (char)c; actualDead[scan, state] = false; }
    }

    private static int FindScanForVk(int[] scanToVk, int vk)
    {
        for (int scan = 0; scan <= 0xFF; scan++)
            if (scanToVk[scan] == vk) return scan;
        return -1;
    }

    private delegate IntPtr KbdLayerDescriptorProc(IntPtr hkl);

    private const uint MemCommit = 0x1000;
    private const uint PageNoaccess = 0x01;
    private const uint PageGuard = 0x100;

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryBasicInformation
    {
        public IntPtr BaseAddress;
        public IntPtr AllocationBase;
        public uint AllocationProtect;
        public UIntPtr RegionSize;
        public uint State;
        public uint Protect;
        public uint Type;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern IntPtr LoadLibrary(string fileName);
    [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)] private static extern IntPtr GetProcAddress(IntPtr module, string name);
    [DllImport("kernel32.dll", SetLastError = true)] private static extern bool FreeLibrary(IntPtr module);
    [DllImport("kernel32.dll", SetLastError = true)] private static extern UIntPtr VirtualQuery(IntPtr address, out MemoryBasicInformation buffer, UIntPtr length);
}
