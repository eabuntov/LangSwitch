using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace LangSwitch
{
    /// <summary>Fail-closed input path for standard Windows Edit/RichEdit controls.</summary>
    internal sealed class KeyboardMonitor : IDisposable
    {
        private readonly KeyboardHook hook;

        public KeyboardMonitor(OfflineScorer scorer, PairProvider pairs, string[] exclusions, System.Windows.Forms.Keys[] bindings, Action<string> diagnostic)
        {
            hook = new KeyboardHook(new TokenProcessor(scorer, pairs, diagnostic), pairs, exclusions, bindings, diagnostic);
        }

        public void SetEnabled(bool enabled) { hook.SetEnabled(enabled); }
        public void ManualConvert() { hook.PostAction(HookEventKind.Manual); }
        public void Undo() { hook.PostAction(HookEventKind.Undo); }
        public void SetConfiguration(string[] exclusions, System.Windows.Forms.Keys[] bindings) { hook.SetConfiguration(exclusions, bindings); }
        public void Clear() { hook.Reset(); }
        public void Dispose() { hook.Dispose(); }
    }

    internal enum HookEventKind { Character, Backspace, Boundary, Reset, Manual, Undo }

    internal enum TargetKind { Edit, WordCanvas }

    internal sealed class TargetIdentity : IEquatable<TargetIdentity>
    {
        public IntPtr Foreground;
        public IntPtr Focus;
        public uint ProcessId;
        public IntPtr Layout;
        public string ProcessName;
        public TargetKind Kind;

        public bool Equals(TargetIdentity other)
        {
            return other != null && Foreground == other.Foreground && Focus == other.Focus
                && ProcessId == other.ProcessId && Layout == other.Layout && Kind == other.Kind;
        }
        public override bool Equals(object obj) { return Equals(obj as TargetIdentity); }
        public override int GetHashCode() { return Foreground.GetHashCode() ^ Focus.GetHashCode() ^ (int)ProcessId; }
    }

    internal sealed class HookEvent
    {
        public HookEventKind Kind;
        public char Character;
        public int VirtualKey;
        public TargetIdentity Target;
        public int Generation;
    }

    internal sealed class TokenProcessor
    {
        private const int MaxTokenLength = 64;
        private readonly OfflineScorer scorer;
        private readonly PairProvider pairs;
        private readonly StringBuilder token = new StringBuilder();
        private TargetIdentity target;
        private bool discardUntilBoundary;
        private UndoRecord undo;
        private readonly Action<string> diagnostic;

        public TokenProcessor(OfflineScorer languageScorer, PairProvider pairProvider, Action<string> status)
        {
            scorer = languageScorer;
            pairs = pairProvider;
            diagnostic = status;
        }

        public void Process(HookEvent item)
        {
            if (item.Kind == HookEventKind.Reset)
            {
                Clear();
                return;
            }
            if (item.Target == null || !WindowsTargetPolicy.IsSameActiveTarget(item.Target))
            {
                Report("target validation failed");
                // The hook swallowed this delimiter, so deliver it even
                // though the captured target no longer validates.
                if (item.Kind == HookEventKind.Boundary) WindowsTextInjection.ReemitSpace();
                Clear();
                return;
            }
            if (pairs.Select(item.Target.Layout) == null || WindowsTargetPolicy.IsImeInput(item.Target))
            {
                if (item.Kind == HookEventKind.Boundary) WindowsTextInjection.ReemitSpace();
                Clear();
                return;
            }
            if (target == null || !target.Equals(item.Target))
            {
                Clear();
                target = item.Target;
            }

            if (item.Kind == HookEventKind.Boundary)
            {
                ProcessBoundary(item);
                return;
            }
            if (item.Kind == HookEventKind.Manual)
            {
                ManualConvert(item.Target);
                return;
            }
            if (item.Kind == HookEventKind.Undo)
            {
                Undo(item.Target);
                return;
            }
            if (item.Kind == HookEventKind.Backspace)
            {
                undo = null;
                if (!discardUntilBoundary && token.Length > 0) token.Length--;
                return;
            }
            if (item.Kind == HookEventKind.Character)
            {
                undo = null;
                if (discardUntilBoundary) return;
                if (token.Length >= MaxTokenLength)
                {
                    token.Clear();
                    discardUntilBoundary = true;
                    return;
                }
                // First character of a canvas word: warm the read bridge so
                // the boundary decision does not pay the cold-start cost.
                if (item.Target.Kind == TargetKind.WordCanvas && token.Length == 0)
                    CanvasTextBridge.Prewarm(item.Target);
                token.Append(item.Character);
                Report("token length " + token.Length);
            }
        }

    private void ProcessBoundary(HookEvent item)
    {
        // Every path below delivers the space the hook withheld, exactly
        // once: after the replacement when correcting, on its own when
        // not. This keeps the caret at the token end and avoids a race
        // with the target control inserting the delimiter. On the canvas
        // ReemitSpace releases the hold, which appends the keystrokes held
        // during the decision to the same batch.
        if (discardUntilBoundary)
        {
            discardUntilBoundary = false;
            token.Clear();
            WindowsTextInjection.ReemitSpace();
            Report("space passed through");
            return;
        }
        if (token.Length == 0)
        {
            WindowsTextInjection.ReemitSpace();
            Report("space passed through");
            return;
        }
        string original = token.ToString();
        // The pair follows the layout active in the focused window; an
        // unsupported active layout leaves the text alone (design D4).
        KeymapPair pair = pairs.Select(item.Target.Layout);
        CandidateAssessment assessment = scorer.Assess(original, pair);
        Report("boundary; token length " + original.Length + "; candidate " + assessment.Direction);
        if (assessment.Direction.Length > 0 && WindowsTextInjection.ReplaceToken(item.Target, original, assessment.Candidate, false, true))
        {
            undo = new UndoRecord { Target = item.Target, Original = original, Replaced = assessment.Candidate, HasSpace = true };
            Report("replacement sent");
        }
        else
        {
            WindowsTextInjection.ReemitSpace();
            Report("space passed through");
            undo = null;
        }
        token.Clear();
        discardUntilBoundary = false;
    }

        private void ManualConvert(TargetIdentity current)
        {
            if (discardUntilBoundary) return;
            string original;
            int selectionStart = 0, selectionEnd = 0;
            bool selection = token.Length == 0;
            if (selection)
            {
                if (!WindowsTextInjection.TryReadSelection(current, out original, out selectionStart, out selectionEnd))
                { Report("manual selection unavailable or outside safe bounds"); return; }
            }
            else original = token.ToString();
            // The text is read in the active keymap; when it could not have
            // been typed in the active keymap, it is read in the paired one
            // (design D11).
            KeymapPair pair = pairs.Select(current.Layout);
            if (pair == null) { Report("manual conversion has no pair for the active layout"); return; }
            string converted;
            bool convertedOk = LayoutConverter.TryConvert(original, pair.Active, pair.Paired, out converted);
            if (!convertedOk && !ProducedBy(original, pair.Active))
                convertedOk = LayoutConverter.TryConvert(original, pair.Paired, pair.Active, out converted);
            if (!convertedOk || converted == original) { Report("manual text contains unsupported characters"); return; }
            bool sent = selection
                ? WindowsTextInjection.ReplaceSelection(current, selectionStart, selectionEnd, converted, Report)
                : WindowsTextInjection.ReplaceToken(current, original, converted, false, false);
            if (!sent) { if (!selection) Report("manual replacement failed target validation"); return; }
            token.Clear(); token.Append(converted);
            undo = new UndoRecord { Target = current, Original = original, Replaced = converted, HasSpace = false,
                FromSelection = selection, SelectionStart = selectionStart };
            if (selection) Report("selected text replacement sent");
        }

        private static bool ProducedBy(string text, Keymap keymap)
        {
            for (int i = 0; i < text.Length; i++)
                if (!keymap.CanProduce(text[i])) return false;
            return true;
        }

        private void Undo(TargetIdentity current)
        {
            if (undo == null || !undo.Target.Equals(current) || !WindowsTargetPolicy.IsSameActiveTarget(current)) return;
            Report("undo replacing " + undo.Replaced.Length + " characters with " + undo.Original.Length);
            // The canvas undo re-verifies the trailing replaced text instead
            // of a stored range, whether the correction was automatic or a
            // selection conversion.
            bool restored = undo.Target.Kind == TargetKind.WordCanvas
                ? WindowsTextInjection.ReplaceToken(current, undo.Replaced, undo.Original, undo.HasSpace, undo.HasSpace)
                : undo.FromSelection
                    ? WindowsTextInjection.ReplaceKnownRange(current, undo.SelectionStart, undo.SelectionStart + undo.Replaced.Length, undo.Original)
                    // With HasSpace the correction replaced the token plus the
                    // held delimiter, so undo restores both in one batch.
                    : WindowsTextInjection.ReplaceToken(current, undo.Replaced, undo.Original, undo.HasSpace, undo.HasSpace);
            if (restored)
            {
                token.Clear();
                undo = null;
                Report("undo injection sent");
            }
            else Report("undo injection failed");
        }

        public void Clear()
        {
            token.Clear(); target = null; undo = null; discardUntilBoundary = false;
        }

        private void Report(string message) { if (diagnostic != null) diagnostic(message); }

        private sealed class UndoRecord
        {
            public TargetIdentity Target;
            public string Original, Replaced;
            public bool HasSpace;
            public bool FromSelection;
            public int SelectionStart;
        }
    }

    internal sealed class KeyboardHook : IDisposable
    {
        private const int WhKeyboardLl = 13;
        private const int WhMouseLl = 14;
        private const uint MapvkVkToVsc = 0;
        private const int WmKeyDown = 0x0100, WmSysKeyDown = 0x0104, WmKeyUp = 0x0101, WmSysKeyUp = 0x0105;
        private const int WmLeftButtonDown = 0x0201, WmRightButtonDown = 0x0204, WmMiddleButtonDown = 0x0207,
            WmXButtonDown = 0x020B;
        private const uint LlkhfInjected = 0x10;
        private const int VkBack = 0x08, VkSpace = 0x20, VkReturn = 0x0D, VkTab = 0x09;
        private readonly BlockingCollection<HookEvent> queue = new BlockingCollection<HookEvent>(new ConcurrentQueue<HookEvent>(), 80);
        private readonly TokenProcessor processor;
        private readonly PairProvider pairs;
        private readonly LowLevelKeyboardProc callback;
        private readonly LowLevelMouseProc mouseCallback;
        private readonly Action<string> diagnostic;
        private readonly Thread worker;
        private readonly KeystrokeHold hold;
        private IntPtr hookHandle;
        private IntPtr mouseHookHandle;
        private volatile bool enabled = true;
        private volatile bool stopping;
        private int generation;
        private int boundaryKeyUpPending;
        private TargetIdentity bypassTarget;
        private volatile HashSet<string> excluded;
        private volatile HotkeyDefinition[] hotkeys = new HotkeyDefinition[0];
        private int heldModifiers;

        private sealed class HotkeyDefinition
        {
            public int Key, Modifiers;
            public HookEventKind Action;
        }

        public KeyboardHook(TokenProcessor tokenProcessor, PairProvider pairProvider, string[] exclusions, System.Windows.Forms.Keys[] bindings, Action<string> status)
        {
            processor = tokenProcessor;
            pairs = pairProvider;
            diagnostic = status;
            SetConfiguration(exclusions, bindings);
            callback = HookCallback;
            mouseCallback = MouseHookCallback;
            hold = new KeystrokeHold(InjectedInput.Send, null);
            KeystrokeHold.Current = hold;
            worker = new Thread(WorkLoop) { IsBackground = true, Name = "LangSwitch input worker" };
            worker.Start();
            hookHandle = SetWindowsHookEx(WhKeyboardLl, callback, GetModuleHandle(null), 0);
            if (hookHandle == IntPtr.Zero)
            {
                queue.CompleteAdding();
                throw new InvalidOperationException("Windows keyboard hook could not be installed.", Marshal.GetExceptionForHR(Marshal.GetHRForLastWin32Error()));
            }
            mouseHookHandle = SetWindowsHookEx(WhMouseLl, mouseCallback, GetModuleHandle(null), 0);
            if (mouseHookHandle == IntPtr.Zero)
            {
                UnhookWindowsHookEx(hookHandle);
                queue.CompleteAdding();
                throw new InvalidOperationException("Windows mouse reset hook could not be installed.", Marshal.GetExceptionForHR(Marshal.GetHRForLastWin32Error()));
            }
        }

        public void SetEnabled(bool value)
        {
            enabled = value;
            Reset();
        }

        public void SetConfiguration(string[] exclusions, System.Windows.Forms.Keys[] bindings)
        {
            excluded = new HashSet<string>(exclusions ?? new string[0], StringComparer.OrdinalIgnoreCase);
            List<HotkeyDefinition> values = new List<HotkeyDefinition>();
            if (bindings != null)
                for (int i = 0; i < bindings.Length; i++)
                    values.Add(new HotkeyDefinition { Key = (int)(bindings[i] & System.Windows.Forms.Keys.KeyCode),
                        Modifiers = ModifierFlags(bindings[i]), Action = i == 1 ? HookEventKind.Manual : i == 2 ? HookEventKind.Undo : HookEventKind.Reset });
            hotkeys = values.ToArray();
            Reset();
        }

        public void Reset()
        {
            int next = Interlocked.Increment(ref generation);
            queue.TryAdd(new HookEvent { Kind = HookEventKind.Reset, Generation = next });
        }

        public void PostAction(HookEventKind action)
        {
            if (!enabled && action != HookEventKind.Undo) return;
            TargetIdentity target;
            if (!WindowsTargetPolicy.TryCapture(excluded, out target)) return;
            if (pairs.Select(target.Layout) == null || WindowsTargetPolicy.IsImeInput(target)) return;
            queue.TryAdd(new HookEvent { Kind = action, Target = target, Generation = Volatile.Read(ref generation) });
        }

        private IntPtr HookCallback(int code, IntPtr wParam, IntPtr lParam)
        {
            if (code < 0 || stopping) return CallNextHookEx(hookHandle, code, wParam, lParam);
            try
            {
                return HookCallbackInner(code, wParam, lParam);
            }
            catch (Exception error)
            {
                Report("hook error: " + error.GetType().Name + ": " + error.Message);
                return CallNextHookEx(hookHandle, code, wParam, lParam);
            }
        }

        private IntPtr HookCallbackInner(int code, IntPtr wParam, IntPtr lParam)
        {
            {
                int message = wParam.ToInt32();
            KbdLlHookStruct data = (KbdLlHookStruct)Marshal.PtrToStructure(lParam, typeof(KbdLlHookStruct));
            if (data.ExtraInfo.ToUInt64() == InjectedInput.InjectionMarker)
                return CallNextHookEx(hookHandle, code, wParam, lParam);

            // While a canvas decision is pending its keystrokes are held for
            // the release batch. The capture check reads a volatile flag, so
            // during the release send the hook never queues behind the hold's
            // lock: SendInput waits for hook callbacks, and a hook blocked on
            // that lock would deadlock the release itself. The decision's own
            // chord key-ups are not captured: they pass through so the
            // modifiers clear before the batch is typed.
            if (hold.IsHolding)
            {
                RawKeyEvent candidate = RawKeyEvent.Capture((ushort)data.VirtualKey, (ushort)data.ScanCode, data.Flags);
                if (!hold.IsChordKeyUp(candidate) && hold.TryHold(candidate))
                    return new IntPtr(1);
            }

            if (message == WmKeyUp || message == WmSysKeyUp)
            {
                int modifier = ModifierForKey(data.VirtualKey);
                if (modifier != 0)
                {
                    heldModifiers &= ~modifier;
                    return CallNextHookEx(hookHandle, code, wParam, lParam);
                }
                if (data.VirtualKey == VkSpace && Interlocked.Exchange(ref boundaryKeyUpPending, 0) == 1)
                    return new IntPtr(1);
                return CallNextHookEx(hookHandle, code, wParam, lParam);
            }
            if (message != WmKeyDown && message != WmSysKeyDown)
                return CallNextHookEx(hookHandle, code, wParam, lParam);
            int modifierDown = ModifierForKey(data.VirtualKey);
            if (modifierDown != 0)
            {
                heldModifiers |= modifierDown;
                return CallNextHookEx(hookHandle, code, wParam, lParam);
            }
            if (!enabled) return CallNextHookEx(hookHandle, code, wParam, lParam);
            Report("keyboard event received");

            TargetIdentity target;
            if (!WindowsTargetPolicy.TryCapture(excluded, out target))
            {
                Report("target not eligible");
                Reset();
                return CallNextHookEx(hookHandle, code, wParam, lParam);
            }

            // A missing pair means this layout is unsupported. Do not reach
            // hotkey or delimiter handling in that case. Active IMEs also
            // bypass every mutating path, even when their language is not Chinese.
            if (pairs.Select(target.Layout) == null || WindowsTargetPolicy.IsImeInput(target))
            {
                if (bypassTarget == null || !bypassTarget.Equals(target))
                {
                    bypassTarget = target;
                    Reset();
                }
                return CallNextHookEx(hookHandle, code, wParam, lParam);
            }
            bypassTarget = null;

            HotkeyDefinition hotkey = MatchHotkey((int)data.VirtualKey, heldModifiers);
            if (hotkey != null)
            {
                Report("hotkey matched: " + hotkey.Action);
                if (hotkey.Action == HookEventKind.Manual || hotkey.Action == HookEventKind.Undo)
                {
                    HookEvent action = new HookEvent { Kind = hotkey.Action, Target = target, Generation = Volatile.Read(ref generation) };
                    // On the canvas the decision is slow: hold the typing that
                    // follows until the conversion is delivered. The hold
                    // starts before the event is queued, so the worker can
                    // never observe the decision before the hold is active.
                    // The swallowed chord itself is not replayed.
                    bool holdStarted = false;
                    if (target.Kind == TargetKind.WordCanvas)
                    {
                        hold.Start(RawKeyEvent.Capture((ushort)data.VirtualKey, (ushort)data.ScanCode, data.Flags), false, heldModifiers, (ushort)data.VirtualKey);
                        holdStarted = true;
                    }
                    if (queue.TryAdd(action)) return new IntPtr(1);
                    if (holdStarted) hold.Abort();
                    Reset();
                    return CallNextHookEx(hookHandle, code, wParam, lParam);
                }
                return CallNextHookEx(hookHandle, code, wParam, lParam);
            }

            HookEvent item = new HookEvent { Target = target, Generation = Volatile.Read(ref generation), VirtualKey = (int)data.VirtualKey };
            if (data.VirtualKey == VkSpace)
            {
                item.Kind = HookEventKind.Boundary;
                // The hold starts before the boundary is queued so the
                // worker always sees a release that covers the withheld
                // space; it is aborted if the queue refuses the event. The
                // swallowed keystroke is kept so an abandoned hold can still
                // deliver it.
                bool holdStarted = false;
                if (target.Kind == TargetKind.WordCanvas)
                {
                    hold.Start(RawKeyEvent.Capture(VkSpace, (ushort)data.ScanCode, data.Flags), true, heldModifiers, VkSpace);
                    holdStarted = true;
                }
                if (queue.TryAdd(item))
                {
                    Report("boundary queued vk " + item.VirtualKey + " gen " + item.Generation);
                    Interlocked.Exchange(ref boundaryKeyUpPending, 1);
                    return new IntPtr(1);
                }
                if (holdStarted) hold.Abort();
                Reset();
                return CallNextHookEx(hookHandle, code, wParam, lParam);
            }
            if (data.VirtualKey == VkBack) item.Kind = HookEventKind.Backspace;
            else if (IsNavigationOrModifier(data.VirtualKey) || heldModifiers != 0) item.Kind = HookEventKind.Reset;
            else
            {
                char typed;
                if (TryTranslate(data.VirtualKey, data.ScanCode, target, out typed))
                {
                    item.Kind = HookEventKind.Character;
                    item.Character = typed;
                }
                else item.Kind = HookEventKind.Reset;
            }
            if (!queue.TryAdd(item)) Reset();
            else if (item.Kind == HookEventKind.Character) Report("character queued");
            return CallNextHookEx(hookHandle, code, wParam, lParam);
            }
        }

        private IntPtr MouseHookCallback(int code, IntPtr wParam, IntPtr lParam)
        {
            if (code >= 0 && enabled)
            {
                int message = wParam.ToInt32();
                if (message == WmLeftButtonDown || message == WmRightButtonDown || message == WmMiddleButtonDown || message == WmXButtonDown)
                    Reset();
            }
            return CallNextHookEx(mouseHookHandle, code, wParam, lParam);
        }

        private void WorkLoop()
        {
            int seenGeneration = Volatile.Read(ref generation);
            foreach (HookEvent item in queue.GetConsumingEnumerable())
            {
                int currentGeneration = Volatile.Read(ref generation);
                if (item.Kind == HookEventKind.Reset)
                {
                    processor.Clear();
                    seenGeneration = currentGeneration;
                    continue;
                }
                if (item.Generation != currentGeneration)
                {
                    // Do not let queued text from the previous target/layout
                    // generation repopulate state after a bypass transition.
                    processor.Clear();
                    seenGeneration = currentGeneration;
                    if (item.Kind == HookEventKind.Boundary) WindowsTextInjection.ReemitSpace();
                    continue;
                }
                if (currentGeneration != seenGeneration)
                {
                    processor.Clear();
                    seenGeneration = currentGeneration;
                }
                if (item.Kind == HookEventKind.Boundary && !enabled)
                {
                    // The hook already swallowed this delimiter; deliver it
                    // even though correction is paused.
                    WindowsTextInjection.ReemitSpace();
                    continue;
                }
                if (!enabled && item.Kind != HookEventKind.Undo) continue;
                processor.Process(item);
                // Safety net: every decision path releases the hold itself;
                // release any hold that outlived them so typing continues.
                hold.ReleaseIfActive();
                seenGeneration = Volatile.Read(ref generation);
            }
            processor.Clear();
        }

        // Translates a keystroke under the active layout. Acceptance follows
        // the active pair (designs D7 and D8): the key must be a convertible
        // key of the pair in its unshifted state; a dead key produces no
        // character and discards the token. The synthetic 0xE7 packet path
        // used by the controlled test host accepts any character the two
        // keymaps of the pair can produce.
        private bool TryTranslate(uint virtualKey, uint scanCode, TargetIdentity target, out char character)
        {
            character = '\0';
            KeymapPair pair = pairs.Select(target.Layout);
            if (pair == null) { Report("translate: no pair for layout " + target.Layout.ToInt64().ToString("X")); return false; }
            if (virtualKey == 0xE7 && scanCode <= Char.MaxValue)
            {
                char packet = (char)scanCode;
                if (pair.Active.CanProduce(packet) || pair.Paired.CanProduce(packet)) { character = packet; return true; }
                return false;
            }
            // Injected virtual-key events can arrive without a scan code;
            // recover it from the active layout so membership still applies.
            if (scanCode == 0) scanCode = MapVirtualKeyEx(virtualKey, MapvkVkToVsc, target.Layout);
            if (scanCode > Keymap.MaxScanCode) { Report("translate: scan out of range " + scanCode); return false; }
            if (!pair.IsTokenKey((int)scanCode)) { Report("translate: key not a token key; pair " + pair.Active.DisplayName + "/" + pair.Paired.DisplayName + " scan " + scanCode.ToString("X")); return false; }
            byte[] keyboard = new byte[256];
            char[] output = new char[8];
            if (!GetKeyboardState(keyboard)) { Report("translate: keyboard state unavailable"); return false; }
            int length = ToUnicodeEx(virtualKey, scanCode, keyboard, output, output.Length, 0, target.Layout);
            if (length != 1) { Report("translate: length " + length + " char " + (output[0] != '\0' ? ((int)output[0]).ToString("X4") : "-")); return false; }
            character = output[0];
            return true;
        }

        private HotkeyDefinition MatchHotkey(int key, int modifiers)
        {
            HotkeyDefinition[] configured = hotkeys;
            for (int i = 0; i < configured.Length; i++)
                if (configured[i].Key == key && configured[i].Modifiers == modifiers) return configured[i];
            return null;
        }

        private static int ModifierFlags(System.Windows.Forms.Keys value)
        {
            int result = 0;
            if ((value & System.Windows.Forms.Keys.Control) != 0) result |= 1;
            if ((value & System.Windows.Forms.Keys.Alt) != 0) result |= 2;
            if ((value & System.Windows.Forms.Keys.Shift) != 0) result |= 4;
            return result;
        }

        private void Report(string message) { if (diagnostic != null) diagnostic(message); }

        private static bool IsNavigationOrModifier(uint key)
        {
            return key == 0x09 || key == 0x0D || key == 0x10 || key == 0x11 || key == 0x12 || key == 0x1B
                || key == 0x21 || key == 0x22 || key == 0x23 || key == 0x24 || key == 0x25 || key == 0x26
                || key == 0x27 || key == 0x28 || key == 0x2D || key == 0x2E;
        }

        private static int ModifierForKey(uint key)
        {
            if (key == 0x10 || key == 0xA0 || key == 0xA1) return 4;
            if (key == 0x11 || key == 0xA2 || key == 0xA3) return 1;
            if (key == 0x12 || key == 0xA4 || key == 0xA5) return 2;
            return 0;
        }

        public void Dispose()
        {
            stopping = true;
            if (hookHandle != IntPtr.Zero) UnhookWindowsHookEx(hookHandle);
            if (mouseHookHandle != IntPtr.Zero) UnhookWindowsHookEx(mouseHookHandle);
            // Flush keystrokes a pending decision still holds; the hook can
            // capture nothing new once it is unhooked.
            hold.ReleaseIfActive();
            if (KeystrokeHold.Current == hold) KeystrokeHold.Current = null;
            queue.CompleteAdding();
            if (Thread.CurrentThread != worker) worker.Join(1000);
            queue.Dispose();
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KbdLlHookStruct { public uint VirtualKey, ScanCode, Flags, Time; public UIntPtr ExtraInfo; }
        private delegate IntPtr LowLevelKeyboardProc(int code, IntPtr wParam, IntPtr lParam);
        private delegate IntPtr LowLevelMouseProc(int code, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)] private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc callback, IntPtr module, uint threadId);
        [DllImport("user32.dll", SetLastError = true)] private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc callback, IntPtr module, uint threadId);
        [DllImport("user32.dll", SetLastError = true)] private static extern bool UnhookWindowsHookEx(IntPtr hook);
        [DllImport("user32.dll")] private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr wParam, IntPtr lParam);
        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)] private static extern IntPtr GetModuleHandle(string moduleName);
        [DllImport("user32.dll", SetLastError = true)] private static extern bool GetKeyboardState(byte[] state);
        [DllImport("user32.dll")] private static extern uint MapVirtualKeyEx(uint virtualKey, uint mappingType, IntPtr layout);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int ToUnicodeEx(uint virtualKey, uint scanCode, byte[] state, [Out] char[] buffer, int bufferSize, uint flags, IntPtr layout);
        [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int key);
    }

    internal static class WindowsTargetPolicy
    {
        private const int EmGetPasswordChar = 0x00D2;
        private static readonly object CacheLock = new object();
        private static readonly Dictionary<uint, string> ProcessNames = new Dictionary<uint, string>();

        public static bool TryCapture(HashSet<string> exclusions, out TargetIdentity identity)
        {
            identity = null;
            IntPtr foreground = GetForegroundWindow();
            if (foreground == IntPtr.Zero) return false;
            uint processId;
            uint thread = GetWindowThreadProcessId(foreground, out processId);
            if (thread == 0 || processId == 0) return false;
            GuiThreadInfo gui = new GuiThreadInfo();
            gui.Size = Marshal.SizeOf(typeof(GuiThreadInfo));
            if (!GetGUIThreadInfo(thread, ref gui) || gui.Focus == IntPtr.Zero) return false;
            string controlClass = ClassName(gui.Focus);
            string processName = GetProcessName(processId);
            if (String.IsNullOrEmpty(processName) || exclusions.Contains(processName)) return false;
            bool supportedEdit = controlClass == "Edit" || controlClass == "RichEdit20W" || controlClass == "RICHEDIT50W"
                || controlClass == "RichEditD2DPT" || controlClass.StartsWith("WindowsForms10.EDIT", StringComparison.OrdinalIgnoreCase);
            bool wordCanvas = !supportedEdit && CanvasTargets.IsWordCanvas(controlClass, processName);
            if (!supportedEdit && !wordCanvas) return false;
            // While Word cannot be read in time the pane is an unsupported
            // target; the cooldown keeps a slow Word from being retried.
            if (wordCanvas && CanvasTextBridge.IsSuspended()) return false;
            // The password probe is edit-control specific and meaningless on
            // the Word canvas.
            if (supportedEdit && SendMessage(gui.Focus, EmGetPasswordChar, IntPtr.Zero, IntPtr.Zero) != IntPtr.Zero) return false;
            identity = new TargetIdentity { Foreground = foreground, Focus = gui.Focus, ProcessId = processId,
                Layout = GetKeyboardLayout(thread), ProcessName = processName,
                Kind = wordCanvas ? TargetKind.WordCanvas : TargetKind.Edit };
            return identity.Layout != IntPtr.Zero;
        }

        public static bool IsSameActiveTarget(TargetIdentity expected)
        {
            TargetIdentity current;
            return expected != null && TryCapture(new HashSet<string>(StringComparer.OrdinalIgnoreCase), out current)
                && expected.Equals(current);
        }

        public static bool IsImeInput(TargetIdentity target)
        {
            if (target == null) return true;
            // ImmIsIME is not used here: on modern Windows it reports TRUE
            // for every loaded layout, including plain US and Russian. The
            // caller has already established that the active layout has a
            // supported keyboard pair, so an open IMM context is the positive
            // signal that an input method is handling the target. No context
            // means that supported keyboard layout is ordinary direct input.
            IntPtr context;
            try { context = ImmGetContext(target.Focus); }
            catch { return KeymapPairs.ShouldBypassIme(false, false, InputMethodState.Unknown); }
            if (context == IntPtr.Zero) return false;
            try { return KeymapPairs.ShouldBypassIme(true, true, ImmGetOpenStatus(context) ? InputMethodState.Open : InputMethodState.Closed); }
            catch { return KeymapPairs.ShouldBypassIme(true, true, InputMethodState.Unknown); }
            finally { ImmReleaseContext(target.Focus, context); }
        }

        private static string GetProcessName(uint processId)
        {
            lock (CacheLock)
            {
                string cached;
                if (ProcessNames.TryGetValue(processId, out cached)) return cached;
                try
                {
                    using (Process process = Process.GetProcessById((int)processId))
                        cached = Path.GetFileName(process.MainModule.FileName);
                    if (!String.IsNullOrEmpty(cached)) ProcessNames[processId] = cached;
                    return cached;
                }
                catch { return null; }
            }
        }

        private static string ClassName(IntPtr hwnd)
        {
            StringBuilder name = new StringBuilder(128);
            return GetClassName(hwnd, name, name.Capacity) > 0 ? name.ToString() : String.Empty;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct GuiThreadInfo
        {
            public int Size;
            public uint Flags;
            public IntPtr Active, Focus, Capture, MenuOwner, MoveSize, Caret;
            public RECT CaretRect;
        }
        [StructLayout(LayoutKind.Sequential)] private struct RECT { public int Left, Top, Right, Bottom; }
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll", SetLastError = true)] private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint processId);
        [DllImport("user32.dll", SetLastError = true)] private static extern bool GetGUIThreadInfo(uint threadId, ref GuiThreadInfo info);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr hwnd, StringBuilder name, int maxCount);
        [DllImport("user32.dll", CharSet = CharSet.Auto)] private static extern IntPtr GetKeyboardLayout(uint threadId);
        [DllImport("user32.dll", CharSet = CharSet.Auto)] private static extern IntPtr SendMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam);
        [DllImport("imm32.dll", SetLastError = true)] private static extern IntPtr ImmGetContext(IntPtr hwnd);
        [DllImport("imm32.dll", SetLastError = true)] private static extern bool ImmGetOpenStatus(IntPtr context);
        [DllImport("imm32.dll", SetLastError = true)] private static extern bool ImmReleaseContext(IntPtr hwnd, IntPtr context);
    }

    internal static class WindowsTextInjection
    {
        // Temporary injection diagnostics for the test host; null in release use.
        internal static Action<string> Diagnostic;

    public static bool ReplaceToken(TargetIdentity target, string oldText, string newText, bool existingSpaceAfter, bool appendSpace)
    {
        if (!WindowsTargetPolicy.IsSameActiveTarget(target)) { Report("inject: target changed"); return false; }
        if (target.Kind == TargetKind.WordCanvas) return ReplaceCanvasToken(target, oldText, newText, existingSpaceAfter, appendSpace);
        int selectionStart, selectionEnd;
            if (!GetSelection(target.Focus, out selectionStart, out selectionEnd) || selectionStart != selectionEnd) { Report("inject: selection unavailable"); return false; }
            int caret = selectionEnd;
            if (existingSpaceAfter)
            {
                if (caret <= oldText.Length) { Report("inject: caret " + caret + " before token+space"); return false; }
                selectionStart = caret - oldText.Length - 1;
                selectionEnd = caret - 1;
            }
            else
            {
                if (caret < oldText.Length) { Report("inject: caret " + caret + " inside token"); return false; }
                selectionStart = caret - oldText.Length;
                selectionEnd = caret;
            }
            // Unlike a user selection, the token range is derived from the
            // caret and is not selected yet; select it so the replacement's
            // unchanged-selection check compares against the intended range.
            SetSelection(target.Focus, selectionStart, selectionEnd);
            bool sent = ReplaceSelection(target, selectionStart, selectionEnd, newText, appendSpace, null);
            if (!sent) Report("inject: replacement input rejected");
            return sent;
        }

        // The canvas replacement verifies content instead of trusting
        // offsets: the trailing characters are read back and only on a match
        // deleted with Backspace keystrokes and typed over, together with the
        // withheld delimiter, in one release batch. Word then treats the
        // corrected word as typed text, AutoCorrect included.
        private static bool ReplaceCanvasToken(TargetIdentity target, string oldText, string newText, bool existingSpaceAfter, bool appendSpace)
        {
            int erase = oldText.Length + (existingSpaceAfter ? 1 : 0);
            string read = CanvasTextBridge.ReadTrailing(target, erase);
            bool matched = existingSpaceAfter
                ? CanvasTargets.TrailingMatchesWithSpace(read, oldText)
                : CanvasTargets.TrailingMatches(read, oldText);
            if (!matched) { Report("inject: canvas trailing text does not match"); return false; }
            List<InjectedInput.Input> inputs = new List<InjectedInput.Input>();
            InjectedInput.AddBackspaces(inputs, erase);
            InjectedInput.AddUnicode(inputs, newText);
            if (appendSpace) InjectedInput.AddKey(inputs, InjectedInput.VkSpace, 0);
            return ReleaseOrSend(inputs);
        }

        // A canvas selection is deleted with one Backspace and typed over;
        // the selection is re-read right before the batch so it must still be
        // there, unchanged.
        private static bool ReplaceCanvasSelection(TargetIdentity target, string newText, Action<string> diagnostic)
        {
            string read = CanvasTextBridge.ReadSelection(target);
            if (!CanvasTargets.IsSafeSelectionText(read))
            {
                Report("inject: canvas selection unavailable");
                if (diagnostic != null) diagnostic("canvas selection changed");
                return false;
            }
            List<InjectedInput.Input> inputs = new List<InjectedInput.Input>();
            InjectedInput.AddBackspaces(inputs, 1);
            InjectedInput.AddUnicode(inputs, newText);
            if (!ReleaseOrSend(inputs))
            {
                if (diagnostic != null) diagnostic("canvas replacement input failed");
                return false;
            }
            return true;
        }

        // The hold releases the decision's own input ahead of the keystrokes
        // it captured; without a pending hold the batch goes out on its own.
        // AlreadyReleased means a watchdog release ended the decision: the
        // replacement must not go out, the text moved on without it. The
        // release waits, bounded, for the swallowed chord's modifiers so the
        // batch is not typed under them.
        internal static bool ReleaseOrSend(List<InjectedInput.Input> inputs)
        {
            KeystrokeHold hold = KeystrokeHold.Current;
            if (hold != null && hold.IsActive)
            {
                InjectedInput.WaitModifiersReleased(hold.ModifiersHeld, 400);
                return hold.Release(inputs, false) == HoldReleaseOutcome.Delivered;
            }
            return InjectedInput.Send(inputs);
        }

        public static bool TryReadSelection(TargetIdentity target, out string selectedText, out int start, out int end)
        {
            selectedText = null;
            start = end = 0;
            if (target == null || !WindowsTargetPolicy.IsSameActiveTarget(target)) return false;
            if (target.Kind == TargetKind.WordCanvas)
            {
                string read = CanvasTextBridge.ReadSelection(target);
                if (!CanvasTargets.IsSafeSelectionText(read)) return false;
                selectedText = read;
                return true;
            }
            if (!GetSelection(target.Focus, out start, out end)
                || start >= end || end > 256 || end - start > 64) return false;
            char[] buffer = new char[end + 1];
            try
            {
                IntPtr read = SendMessageGetText(target.Focus, 0x000D, new IntPtr(buffer.Length), buffer);
                int length = read.ToInt32();
                if (length < end || !WindowsTargetPolicy.IsSameActiveTarget(target)) return false;
                selectedText = new string(buffer, start, end - start);
                return true;
            }
            finally { Array.Clear(buffer, 0, buffer.Length); }
        }

        public static bool ReplaceSelection(TargetIdentity target, int start, int end, string newText)
        {
            if (target != null && target.Kind == TargetKind.WordCanvas) return ReplaceCanvasSelection(target, newText, null);
            return ReplaceSelection(target, start, end, newText, false, null);
        }

        public static bool ReplaceSelection(TargetIdentity target, int start, int end, string newText, Action<string> diagnostic)
        {
            if (target != null && target.Kind == TargetKind.WordCanvas) return ReplaceCanvasSelection(target, newText, diagnostic);
            return ReplaceSelection(target, start, end, newText, false, diagnostic);
        }

        public static bool ReplaceKnownRange(TargetIdentity target, int start, int end, string newText)
        {
            if (!WindowsTargetPolicy.IsSameActiveTarget(target)) return false;
            int currentStart, currentEnd;
            if (!GetSelection(target.Focus, out currentStart, out currentEnd)) return false;
            bool caretAtExpectedEnd = currentStart == currentEnd && currentEnd == end;
            bool stillSelectedRange = currentStart == start && currentEnd == end;
            if (!caretAtExpectedEnd && !stillSelectedRange) return false;
            SetSelection(target.Focus, start, end);
            int verifiedStart, verifiedEnd;
            if (!GetSelection(target.Focus, out verifiedStart, out verifiedEnd)
                || verifiedStart != start || verifiedEnd != end) return false;
            List<InjectedInput.Input> inputs = new List<InjectedInput.Input>();
            InjectedInput.AddUnicode(inputs, newText);
            return InjectedInput.Send(inputs);
        }

        private static bool ReplaceSelection(TargetIdentity target, int start, int end, string newText, bool appendSpace, Action<string> diagnostic)
        {
            if (!WindowsTargetPolicy.IsSameActiveTarget(target)) { Report("inject: selection target changed"); if (diagnostic != null) diagnostic("selection target changed"); return false; }
            int actualStart, actualEnd;
            if (!GetSelection(target.Focus, out actualStart, out actualEnd)
                || actualStart != start || actualEnd != end) { Report("inject: selection range changed at " + actualStart + "-" + actualEnd + " expected " + start + "-" + end); if (diagnostic != null) diagnostic("selection range changed"); return false; }
            SetSelection(target.Focus, start, end);
            int selectedStart, selectedEnd;
            if (!GetSelection(target.Focus, out selectedStart, out selectedEnd)
                || selectedStart != start || selectedEnd != end) { Report("inject: selection could not be set, got " + selectedStart + "-" + selectedEnd); if (diagnostic != null) diagnostic("selection range could not be set"); return false; }
            List<InjectedInput.Input> inputs = new List<InjectedInput.Input>();
            InjectedInput.AddUnicode(inputs, newText);
            if (appendSpace) InjectedInput.AddKey(inputs, InjectedInput.VkSpace, 0);
            bool sent = InjectedInput.Send(inputs);
            if (!sent) Report("inject: replacement input rejected");
            if (!sent && diagnostic != null) diagnostic("selected text input injection failed");
            return sent;
        }

        // A withheld delimiter is a re-emission of the user's own keystroke,
        // not a replacement, so it goes to whatever is focused now without
        // target validation. When a canvas decision is pending, releasing the
        // hold sends the space ahead of the keystrokes captured after it, in
        // one batch. AlreadyReleased means a watchdog release already
        // delivered the space and the held keystrokes: send nothing.
        public static bool ReemitSpace()
        {
            List<InjectedInput.Input> inputs = new List<InjectedInput.Input>();
            InjectedInput.AddKey(inputs, InjectedInput.VkSpace, 0);
            KeystrokeHold hold = KeystrokeHold.Current;
            if (hold != null && hold.IsActive)
            {
                InjectedInput.WaitModifiersReleased(hold.ModifiersHeld, 400);
                return hold.Release(inputs, false) != HoldReleaseOutcome.AlreadyReleased;
            }
            return InjectedInput.Send(inputs);
        }

        public static bool SendSpace(TargetIdentity target)
        {
            if (!WindowsTargetPolicy.IsSameActiveTarget(target)) return false;
            return ReemitSpace();
        }

        private static void Report(string message) { if (Diagnostic != null) Diagnostic(message); }

        private static bool GetSelection(IntPtr hwnd, out int start, out int end)
        {
            // EM_GETSEL returns the selection end in LRESULT, so zero is a
            // valid result when the caret is at the start of the control.
            SendMessageGetSelection(hwnd, 0x00B0, out start, out end);
            return start >= 0 && end >= start;
        }

        private static void SetSelection(IntPtr hwnd, int start, int end)
        {
            SendMessage(hwnd, 0x00B1, new IntPtr(start), new IntPtr(end));
        }

        [DllImport("user32.dll", EntryPoint = "SendMessageW", SetLastError = true)] private static extern IntPtr SendMessageGetSelection(IntPtr hwnd, int message, out int wParam, out int lParam);
        [DllImport("user32.dll", EntryPoint = "SendMessageW", CharSet = CharSet.Unicode, SetLastError = true)] private static extern IntPtr SendMessageGetText(IntPtr hwnd, int message, IntPtr wParam, [Out] char[] lParam);
        [DllImport("user32.dll", EntryPoint = "SendMessageW", SetLastError = true)] private static extern IntPtr SendMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam);
    }
}
