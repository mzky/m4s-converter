using System;
using System.IO;
using System.Text;

namespace M4SConverter
{
    internal static class AppSettings
    {
        private static string SettingsDirectory
        {
            get
            {
                string overridden = Environment.GetEnvironmentVariable("M4S_SETTINGS_DIR");
                if (!string.IsNullOrWhiteSpace(overridden))
                {
                    return overridden;
                }
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "M4SConverter");
            }
        }

        private static string SettingsFile
        {
            get { return Path.Combine(SettingsDirectory, "settings.ini"); }
        }

        public static string LoadCachePath()
        {
            try
            {
                if (!File.Exists(SettingsFile))
                {
                    return "";
                }
                foreach (string raw in File.ReadAllLines(SettingsFile, Encoding.UTF8))
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal))
                    {
                        continue;
                    }
                    int equals = line.IndexOf('=');
                    if (equals <= 0)
                    {
                        continue;
                    }
                    string key = line.Substring(0, equals).Trim();
                    if (!string.Equals(key, "cachePath", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    string value = line.Substring(equals + 1).Trim();
                    if (value.Length >= 2 && value[0] == '"' && value[value.Length - 1] == '"')
                    {
                        value = value.Substring(1, value.Length - 2);
                    }
                    return value;
                }
            }
            catch
            {
            }
            return "";
        }

        public static bool SaveCachePath(string cachePath)
        {
            try
            {
                Directory.CreateDirectory(SettingsDirectory);
                StringBuilder builder = new StringBuilder();
                builder.AppendLine("# M4S Converter GUI settings");
                builder.Append("cachePath=").AppendLine(cachePath ?? "");
                File.WriteAllText(SettingsFile, builder.ToString(), new UTF8Encoding(false));
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static string DefaultCachePath()
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "Videos", "bilibili");
        }
    }
}
