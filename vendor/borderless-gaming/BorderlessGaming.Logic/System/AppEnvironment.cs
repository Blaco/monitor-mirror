using System;
using System.IO;

namespace BorderlessGaming.Logic.System
{
    public static class AppEnvironment
    {
        public static string DataPath => Path.GetDirectoryName(Environment.GetEnvironmentVariable("AMM_HOST_EXE"));
        public static string LanguagePath => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Languages");
        public static string ConfigPath => Path.Combine(DataPath, "borderless.cfg");

        public static void MigrateConfig()
        {
            var roaming = Environment.GetEnvironmentVariable("APPDATA") ??
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var previous = Path.Combine(roaming, "Active Monitor Mirror", "Borderless Gaming", "config.bin");
            if (!File.Exists(ConfigPath) && File.Exists(previous))
                File.Copy(previous, ConfigPath);
        }
    }
}
