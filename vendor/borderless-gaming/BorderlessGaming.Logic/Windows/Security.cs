using System;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using BorderlessGaming.Logic.Models;
using BorderlessGaming.Logic.System;
using ProtoBuf;

namespace BorderlessGaming.Logic.Windows
{
    public static class Security
    {
        private static readonly byte[] Salt = {0x33, 0x92, 0x91, 0x12, 0x28, 0x19};

        public static byte[] Encrypt(byte[] plainText)
        {
            return ProtectedData.Protect(plainText, Salt, DataProtectionScope.CurrentUser);
        }

        public static byte[] Decrypt(byte[] cipher)
        {
            return ProtectedData.Unprotect(cipher, Salt, DataProtectionScope.CurrentUser);
        }

        // Preserve the original on the first successful save after a failed load.
        private static bool _preserveUnreadableConfig;

        public static void SaveConfig(Config instance)
        {
            var path = AppEnvironment.ConfigPath;
            var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    Serializer.Serialize(stream, instance);
                    stream.Flush(flushToDisk: true);
                }
                if (File.Exists(path))
                {
                    var backup = _preserveUnreadableConfig
                        ? path + ".recovery-" + Guid.NewGuid().ToString("N") + ".bak"
                        : null;
                    File.Replace(temporary, path, backup);
                }
                else
                {
                    File.Move(temporary, path);
                }
                _preserveUnreadableConfig = false;
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }

        public static Config LoadConfigFile()
        {
            try
            {
                using (var stream = File.OpenRead(AppEnvironment.ConfigPath))
                    return Serializer.Deserialize<Config>(stream);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException ||
                                          error is ProtoException || error is ArgumentException ||
                                          error is InvalidOperationException || error is OverflowException)
            {
                _preserveUnreadableConfig = true;
                Trace.TraceWarning("Could not read Borderless settings. The original file was preserved. " + error.Message);
                return new Config();
            }
        }
    }
}
