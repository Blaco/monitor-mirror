using System;

namespace BorderlessGaming.Logic.System
{
    public class AppEnvironment
    {
        public static string Path = Environment.GetEnvironmentVariable("AMM_HOST_EXE");
        public static string LanguagePath = global::System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Languages");
        public static string ConfigPath = global::System.IO.Path.Combine(DataPath, "config.bin");
        public static string DataPath => global::System.IO.Path.Combine(Environment.GetEnvironmentVariable("APPDATA") ?? Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Active Monitor Mirror", "Borderless Gaming");
    }
}
