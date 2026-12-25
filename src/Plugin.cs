using System;
using System.Runtime.InteropServices;
using BepInEx;
using UnityEngine;
using Rewired;
using Setup = Options.ControlSetup;

namespace SOCDforPad
{
    [BepInPlugin("rw.socdforpad", "SOCD for Pad", "0.1.0")]
    public sealed class Plugin : BaseUnityPlugin
    {
        public enum Source { VirtualKeys, PadButtons }
        internal const int Hangul = -21;
        private static readonly Func<int, bool> Held = IsKeyDown;
        private Source source;
        private int slot;
        private bool show, installed, failed;
        private readonly bool[] enabledAxis = new bool[2];
        private readonly bool[] recovering = new bool[2];
        private readonly KeyAxis[] axes = new KeyAxis[2];
        private readonly Pair[] seen = new Pair[2];
        private readonly float[] raw = new float[2], result = new float[2];
        private int sampled = -1, observed = -1;
        private Joystick device;
        private RainWorldGame game;
        private Setup target;

        private const string Id = "rw.socdforpad";
        private PadOptions options;
        private bool dirty;

        private void OnEnable()
        {
            if (installed) return;
            On.RainWorld.OnModsInit += ModsInit;
            On.RainWorld.PostModsInit += PostInit;
            On.RainWorld.OnModsDisabled += ModsDisabled;
            On.RWInput.PlayerInputLogic_int_int += ReadInput;
            On.Options.ControlSetup.GetAxis += ReadAxis;
            installed = true;
        }

        private void ModsInit(On.RainWorld.orig_OnModsInit orig, RainWorld self)
        {
            orig(self);
            Detach();
            if (!ModManager.ActiveMods.Exists(m => m.id == Id)) return;
            try
            {
                PadOptions next = new PadOptions();
                if (!MachineConnector.SetRegisteredOI(Id, next))
                {
                    Logger.LogWarning("Remix did not register SOCD for Pad.");
                    return;
                }
                options = next;
                options.OnConfigChanged += MarkDirty;
                dirty = true;
            }
            catch (Exception ex) { Fail(ex); }
        }

        private void PostInit(On.RainWorld.orig_PostModsInit orig, RainWorld self)
        {
            orig(self);
            if (options != null) Configure();
        }

        private void MarkDirty() { dirty = true; }

        private void Configure()
        {
            ResetInput();
            failed = dirty = false;
            try
            {
                source = options.VirtualStick.Value ? Source.VirtualKeys : Source.PadButtons;
                slot = options.Slot.Value - 1;
                show = options.Overlay.Value;
                enabledAxis[0] = options.Horizontal.Value;
                enabledAxis[1] = options.Vertical.Value;
                for (int a = 0; a < 2; a++)
                    axes[a] = source == Source.VirtualKeys && enabledAxis[a]
                        ? options.Axis(a) : new KeyAxis(new int[0], new int[0]);
                Logger.LogInfo("Ready for P" + (slot + 1) + " / " + source);
            }
            catch (Exception ex) { Fail(ex); }
        }

        private void Detach()
        {
            if (options != null) options.OnConfigChanged -= MarkDirty;
            options = null;
            ResetInput();
            dirty = failed = false;
            target = null;
        }

        private void ModsDisabled(On.RainWorld.orig_OnModsDisabled orig, RainWorld self, ModManager.Mod[] mods)
        {
            if (mods != null && Array.Exists(mods, m => m.id == Id)) Detach();
            orig(self, mods);
        }

        // Unity 2020 has no KeyCode for VK_HANGUL. Read only the down bit,
        // never the IME toggle. Only reached for a configured Hangul direction.
        [DllImport("user32.dll")]
        private static extern short GetKeyState(int virtualKey);
        private static bool IsKeyDown(int key)
        {
            if (key == Hangul)
                return Application.platform == RuntimePlatform.WindowsPlayer && GetKeyState(0x15) < 0;
            return Input.GetKey((KeyCode)key);
        }

        private void OnDisable()
        {
            if (!installed) return;
            On.RainWorld.OnModsInit -= ModsInit;
            On.RainWorld.PostModsInit -= PostInit;
            On.RainWorld.OnModsDisabled -= ModsDisabled;
            On.Options.ControlSetup.GetAxis -= ReadAxis;
            On.RWInput.PlayerInputLogic_int_int -= ReadInput;
            installed = false;
            Detach();
        }

        private void Fail(Exception ex)
        {
            if (!failed) Logger.LogError("Using original input until settings change or restart. " + ex);
            failed = true;
        }

        private void ResetInput()
        {
            if (device == null && game == null) return;
            device = null;
            game = null;
            sampled = observed = -1;
            for (int i = 0; i < 2; i++)
            {
                axes[i].Reset();
                recovering[i] = false;
                seen[i] = new Pair();
                raw[i] = result[i] = 0f;
            }
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) ResetInput();
        }

        private static Setup FindSetup(int player)
        {
            RainWorld rw = RWCustom.Custom.rainWorld;
            if (rw == null || rw.options == null || rw.options.controls == null
                || player < 0 || player >= rw.options.controls.Length) return null;
            return rw.options.controls[player];
        }

        // Scope the axis hook to the game's gameplay package. UI uses category 1.
        private global::Player.InputPackage ReadInput(On.RWInput.orig_PlayerInputLogic_int_int orig,
            int category, int player)
        {
            Setup previous = target;
            target = null;
            try
            {
                if (options != null && !failed && !dirty && category == 0 && player == slot) target = FindSetup(player);
                return orig(category, player);
            }
            finally { target = previous; }
        }

        private bool Prepare(Setup setup)
        {
            RainWorld rw = RWCustom.Custom.rainWorld;
            RainWorldGame current = rw == null || rw.processManager == null ? null
                : rw.processManager.currentMainLoop as RainWorldGame;
            Joystick pad = setup == null ? null : setup.GetActiveController() as Joystick;
            if (current == null || current.GamePaused || !Application.isFocused || pad == null
                || !pad.isConnected || !pad.enabled || !setup.GetActive())
            {
                ResetInput();
                return false;
            }
            if (device != pad || game != current)
            {
                ResetInput();
                device = pad;
                game = current;
            }
            if (source == Source.VirtualKeys && sampled != Time.frameCount)
            {
                sampled = Time.frameCount;
                for (int a = 0; a < 2; a++)
                {
                    if (!enabledAxis[a]) continue;
                    axes[a].Sample(Held);
                    Pair pair = axes[a].Held;
                    if (!pair.HasNegative && !pair.HasPositive) recovering[a] = false;
                }
            }
            return true;
        }

        // Catch direction changes between Rain World simulation ticks.
        private void Update()
        {
            if (!installed || options == null) return;
            if (dirty) Configure();
            if (failed) return;
            try { Prepare(FindSetup(slot)); }
            catch (Exception ex) { Fail(ex); }
        }

        private static Pair ReadPad(Setup setup, Joystick pad, int action)
        {
            Pair pair = new Pair();
            ControllerMap map = setup.gameControlMap;
            if (map == null || !map.enabled || map.controllerType != ControllerType.Joystick
                || map.controllerId != pad.id || map.categoryId != 0) return pair;
            var bindings = map.AllMaps;
            for (int i = 0; i < bindings.Count; i++)
            {
                ActionElementMap binding = bindings[i];
                if (!binding.enabled || binding.actionId != action
                    || binding.elementType != ControllerElementType.Button) continue;
                int id = binding.elementIdentifierId;
                if (pad.GetButtonById(id))
                {
                    // A shorter held duration is the more recent press.
                    pair.Add(binding.axisContribution == Pole.Positive, -pad.GetButtonTimePressedById(id));
                }
            }
            return pair;
        }

        private float ReadAxis(On.Options.ControlSetup.orig_GetAxis orig, Setup self, int action)
        {
            float input = orig(self, action);
            if (failed || target == null || self != target || (action != 1 && action != 2)) return input;
            try
            {
                if (!Prepare(self)) return input;
                int a = action - 1;
                Pair pair = !enabledAxis[a] ? new Pair() : source == Source.VirtualKeys
                    ? axes[a].Held : ReadPad(self, device, action);
                float output = pair.Resolve(input, ref recovering[a]);
                seen[a] = pair;
                raw[a] = input;
                result[a] = output;
                observed = Time.frameCount;
                return output;
            }
            catch (Exception ex) { Fail(ex); return input; }
        }

        private void OnGUI()
        {
            if (!installed || failed || !show || game == null || game.GamePaused ||
                observed < 0 || Time.frameCount - observed > 5 || Event.current.type != EventType.Repaint) return;
            GUI.Box(new Rect(12, 12, 310, 74), "SOCD for Pad   P" + (slot + 1) + "   " + source);
            for (int a = 0; a < 2; a++)
            {
                string state = (seen[a].HasNegative ? (a == 0 ? "L" : "D") : "-")
                    + (seen[a].HasPositive ? (a == 0 ? "R" : "U") : "-");
                GUI.Label(new Rect(26, 35 + 21 * a, 290, 21), string.Format(
                    "{0}    [{1}]      raw {2,5:0.00}     ->     {3,5:0.00}", a == 0 ? "X" : "Y", state, raw[a], result[a]));
            }
        }
    }
}
