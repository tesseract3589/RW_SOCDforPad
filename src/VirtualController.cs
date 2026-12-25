using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Microsoft.Win32;

namespace SOCDforPad
{
    // Both output families may be present in one profile, even with the same number.
    internal sealed class ControllerProfiles
    {
        internal readonly StickProfile Xbox, Joy;

        internal ControllerProfiles(StickProfile xbox, StickProfile joy)
        {
            Xbox = xbox;
            Joy = joy;
        }

        internal bool SameAs(ControllerProfiles other)
        {
            return other != null && Xbox.SameAs(other.Xbox) && Joy.SameAs(other.Joy);
        }

        internal StickProfile Select(string preference, string name, string hardwareName, bool xboxPreset)
        {
            if (preference == "vJoy") return Joy;
            if (preference == "vXbox") return Xbox;
            string label = (name + " " + hardwareName).Replace(" ", "").Replace("-", "");
            // A generic DirectInput joystick can also be assigned the Xbox preset.
            if (label.IndexOf("vJoy", StringComparison.OrdinalIgnoreCase) >= 0) return Joy;
            if (xboxPreset || label.IndexOf("Xbox", StringComparison.OrdinalIgnoreCase) >= 0 ||
                label.IndexOf("XInput", StringComparison.OrdinalIgnoreCase) >= 0) return Xbox;
            return null;
        }
    }

    // Virtual Controller 1.0.7.2 .vcd files store Windows virtual keys. Imported
    // codes are negative to keep them distinct from manually bound Unity KeyCodes.
    internal sealed class StickProfile
    {
        internal int Output { get; private set; }
        internal bool IsJoy { get; private set; }
        internal string Label { get { return (IsJoy ? "vJoy" : "vXbox") + Output + "  " + Summary; } }
        private readonly List<int>[] directions = {
            new List<int>(), new List<int>(), new List<int>(), new List<int>()
        }; // left, right, down, up

        internal KeyAxis Axis(int index)
        {
            int start = 2 * index;
            return new KeyAxis(directions[start].ToArray(), directions[start + 1].ToArray());
        }

        internal string Summary
        {
            get
            {
                return string.Format("L{0} R{1} D{2} U{3}", directions[0].Count, directions[1].Count,
                    directions[2].Count, directions[3].Count);
            }
        }

        internal bool SameAs(StickProfile other)
        {
            if (other == null || Output != other.Output) return false;
            for (int d = 0; d < directions.Length; d++)
            {
                if (directions[d].Count != other.directions[d].Count) return false;
                for (int i = 0; i < directions[d].Count; i++)
                    if (directions[d][i] != other.directions[d][i]) return false;
            }
            return true;
        }

        private static int Number(Dictionary<string, string> data, string field)
        {
            string value;
            int result;
            if (!data.TryGetValue(field, out value) ||
                !int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out result))
                throw new InvalidDataException("Missing or invalid " + field);
            return result;
        }

        private static bool Disabled(Dictionary<string, string> data, string field)
        {
            string value;
            return data.TryGetValue(field, out value) && value.Equals("FALSE", StringComparison.OrdinalIgnoreCase);
        }

        internal static ControllerProfiles Parse(TextReader reader, int xboxOutput, int joyOutput)
        {
            var data = new Dictionary<string, string>(StringComparer.Ordinal);
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                int split = line.IndexOf('=');
                if (split <= 0) continue;
                string key = line.Substring(0, split).Trim();
                if (key.StartsWith("Binding.", StringComparison.Ordinal) ||
                    key.StartsWith("IO.Virtual.vXbox360.", StringComparison.Ordinal) ||
                    key.StartsWith("IO.Virtual.vJoy.", StringComparison.Ordinal) ||
                    key == "IO.Physical.Keyboard.Enabled" || key == "System.Version")
                    data[key] = line.Substring(split + 1).Trim();
            }
            if (Number(data, "System.Version") <= 0) throw new InvalidDataException("Invalid profile version.");
            int count = Number(data, "Binding.Count");
            if (count < 0 || count > 8192) throw new InvalidDataException("Invalid binding count.");
            // Id terminates each row. Ignore incomplete saves even on unused devices.
            for (int i = 0; i < count; i++) Number(data, "Binding.Bind" + i + ".Id");
            return new ControllerProfiles(ReadDevice(data, count, xboxOutput, false),
                ReadDevice(data, count, joyOutput, true));
        }

        private static StickProfile ReadDevice(Dictionary<string, string> data, int count, int output, bool joy)
        {
            if (!joy && output == 0)
            {
                // A Virtual Controller slot is not the Rain World player number.
                output = 1;
                for (int n = 1; n <= 4; n++)
                {
                    string enabled;
                    if (data.TryGetValue("IO.Virtual.vXbox360.Device" + n + ".Enabled", out enabled)
                        && enabled.Equals("TRUE", StringComparison.OrdinalIgnoreCase))
                    {
                        output = n;
                        break;
                    }
                }
            }
            var profile = new StickProfile { Output = output, IsJoy = joy };
            string prefix = joy ? "IO.Virtual.vJoy." : "IO.Virtual.vXbox360.";
            if (Disabled(data, "IO.Physical.Keyboard.Enabled") || Disabled(data, prefix + "Enabled"))
                return profile;
            int model = joy ? 4 : 5;
            // vJoy stores only a global Enabled flag. In Auto choose the lowest
            // numbered output with actual movement bindings, not an unrelated button.
            var rows = new List<int[]>();
            for (int i = 0; i < count; i++)
            {
                string row = "Binding.Bind" + i + ".";
                if (Disabled(data, row + "Enabled")) continue;
                string input = row + "Input.", target = row + "Output.";
                // Keyboard button press only. Release rows normally contain the
                // opposite operation and must not become duplicate directions.
                if (Number(data, input + "Device.DeviceType") != 1 || Number(data, input + "Control") != 1 ||
                    Number(data, input + "Modifier") != 1 || Number(data, target + "Device.DeviceType") != model ||
                    Number(data, target + "Control") != 2)
                    continue;
                int number = Number(data, target + "Device.Number");
                if (number < 1 || number > (joy ? 16 : 4) || (output != 0 && output != number) ||
                    Disabled(data, prefix + "Device" + number + ".Enabled")) continue;
                int axis = Number(data, target + "Number");
                int op = Number(data, target + "Modifier");
                if (axis != 48 && axis != 49) continue; // left stick X/Y only
                // Increase / Decrease and SetIncrease / SetDecrease
                if (op != 22 && op != 23 && op != 24 && op != 25) continue;
                int vk = Number(data, input + "Number");
                if (vk < 8 || vk > 254) continue;
                int dir = 2 * (axis - 48) + ((op == 22 || op == 24) ? 1 : 0);
                if (profile.Output == 0 || number < profile.Output) profile.Output = number;
                rows.Add(new int[] { number, dir, vk });
            }
            foreach (var entry in rows)
            {
                if (entry[0] != profile.Output) continue;
                int dir = entry[1], vk = entry[2];
                if (profile.directions[dir ^ 1].Contains(-vk))
                    throw new InvalidDataException("Conflicting directions on one axis.");
                if (!profile.directions[dir].Contains(-vk)) profile.directions[dir].Add(-vk);
            }
            foreach (var list in profile.directions) list.Sort();
            // A valid profile with zero bindings explicitly clears the previous keys.
            return profile;
        }
    }

    internal sealed class ProfileMonitor
    {
        private readonly string[] paths;
        private readonly int xboxOutput, joyOutput;
        private string loadedPath;
        private DateTime modified;
        private long length;
        private float nextCheck;
        private float missingSince = -1f;
        internal ControllerProfiles Current { get; private set; }
        internal string Error { get; private set; }

        internal ProfileMonitor(int xboxOutput, int joyOutput, params string[] paths)
        {
            this.paths = paths;
            this.xboxOutput = xboxOutput;
            this.joyOutput = joyOutput;
        }

        internal static string[] DefaultPaths()
        {
            var paths = new List<string>();
            // Read only Virtual Controller's own installer key, including custom installs.
            const string key = @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\{95eade20-dfac-442c-b723-f7f6cdbc87cd}_is1";
            try
            {
                string location = Registry.GetValue(key, "InstallLocation", null) as string;
                if (!string.IsNullOrEmpty(location) && location.Length >= 3 && location[1] == ':' &&
                    location[2] == '\\' && location.IndexOfAny(Path.GetInvalidPathChars()) < 0)
                    paths.Add(Path.Combine(location, "Profiles", "Autosave.vcd"));
            }
            catch (System.Security.SecurityException) { }
            catch (UnauthorizedAccessException) { }
            catch (IOException) { }
            catch (NotSupportedException) { }
            foreach (var root in new[] { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86 })
            {
                string folder = Environment.GetFolderPath(root);
                if (!string.IsNullOrEmpty(folder))
                {
                    string path = Path.Combine(folder, "Virtual Controller", "Profiles", "Autosave.vcd");
                    if (!paths.Contains(path)) paths.Add(path);
                }
            }
            return paths.ToArray();
        }

        // Poll on Unity's main thread. Unchanged files only need a metadata check.
        // A reconnect also re-reads profiles with identical timestamps and sizes.
        internal bool Refresh(float now, bool force)
        {
            if (!force && now < nextCheck) return false;
            nextCheck = now + 1f;
            try
            {
                foreach (string path in paths)
                {
                    var file = new FileInfo(path);
                    if (!file.Exists) continue;
                    missingSince = -1f;
                    DateTime stamp = file.LastWriteTimeUtc;
                    long size = file.Length;
                    if (!force && Error == null && path == loadedPath && stamp == modified && size == length)
                        return false;
                    if (size <= 0 || size > 4 * 1024 * 1024) throw new InvalidDataException("Invalid file size.");
                    ControllerProfiles next;
                    using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    using (var reader = new StreamReader(stream, Encoding.UTF8, true))
                        next = StickProfile.Parse(reader, xboxOutput, joyOutput);
                    file.Refresh();
                    if (!file.Exists || file.LastWriteTimeUtc != stamp || file.Length != size)
                        throw new IOException("Profile is being saved.");
                    loadedPath = path;
                    modified = stamp;
                    length = size;
                    Error = null;
                    if (next.SameAs(Current)) return false;
                    Current = next;
                    return true;
                }
                // Briefly tolerate a rename during save, then clear stale keys if removed.
                if (Current != null)
                {
                    if (missingSince < 0f) missingSince = now;
                    if (now - missingSince < 2f) return false;
                    Current = null;
                    loadedPath = null;
                    Error = null;
                    return true;
                }
                Error = null;
            }
            catch (InvalidDataException ex) { Error = ex.Message; }
            catch (IOException) { Error = "Profile is busy or unavailable."; }
            catch (UnauthorizedAccessException) { Error = "Cannot read profile."; }
            return false;
        }
    }
}
