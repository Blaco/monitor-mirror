using ProtoBuf;

namespace BorderlessGaming.Logic.Models
{
    [ProtoContract]
    public class AppSettings
    {
        // Tags 3 and 7–13 were used by standalone settings. Keep them reserved.

        [ProtoMember(1)]
        public bool SlowWindowDetection { get; set; }

        [ProtoMember(2)]
        public bool ViewAllProcessDetails { get; set; }

        [ProtoMember(4)]
        public bool UseGlobalHotkey { get; set; }

        [ProtoMember(5)]
        public bool UseMouseLockHotkey { get; set; }

        [ProtoMember(6)]
        public bool UseMouseHideHotkey { get; set; }
    }
}