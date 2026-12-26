using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace Nuomi
{
    [DataContract]
    internal sealed class Settings
    {
        [DataMember] public int Minutes = 20;
        [DataMember] public int Seconds = 20;
        // Older releases used "Paused" for cancelling automatic reminders.
        [DataMember(Name = "Paused")] public bool RemindersOff;
        [DataMember(EmitDefaultValue = false)] public long PausedRemainingMs;
        [DataMember(EmitDefaultValue = false)] public long PausedDurationMs;
        // Missing in v0.3 settings. Old files default to the new theme without discarding any fields.
        [DataMember] public bool UseCalico;
        [DataMember] public bool West;
        [DataMember] public bool Hidden;
        [DataMember] public bool AvoidFullscreen = true;
        [DataMember] public string Monitor;
        [DataMember] public double Height = .68;
        [DataMember] public int LastScene = -1;
        [DataMember] public int[] SceneQueue;
        public static Settings Load(string file)
        {
            // Match the current Mac setup for a new Windows profile only. Keep
            // existing Windows settings (including the legacy import) authoritative.
            if (!File.Exists(file))
                return OperatingSystem.IsWindows()
                    ? new Settings { Minutes = 20, Seconds = 60, West = false, Height = .32, UseCalico = false }
                    : new Settings();
            using (var f = File.OpenRead(file))
            {
                if (f.Length > 16384)
                    throw new SerializationException("Unexpected settings size");
                var s = (Settings)new DataContractJsonSerializer(typeof(Settings)).ReadObject(f);
                if (s == null)
                    throw new SerializationException("Empty settings");
                if (s.Minutes < 1 || s.Minutes > 180)
                    s.Minutes = 20;
                if (s.Seconds < 5 || s.Seconds > 600)
                    s.Seconds = 20;
                if (!(s.Height >= 0 && s.Height <= 1))
                    s.Height = .68;
                return s;
            }
        }
        public void Store(string file)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            string temp = file + "." + Guid.NewGuid().ToString("N") + ".new";
            try
            {
                using (var f = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    new DataContractJsonSerializer(typeof(Settings)).WriteObject(f, this);
                    f.Flush(true);
                }
                if (File.Exists(file))
                    File.Replace(temp, file, null);
                else
                    File.Move(temp, file);
            }
            finally
            {
                if (File.Exists(temp))
                    File.Delete(temp);
            }
        }
    }
}
