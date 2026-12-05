using Core;
namespace Audio
{
    public static partial class AudioChannelType
    {
        public sealed class Player
        {
            private Player(){}
            public static readonly int DEFAULT=GenerateChannelName<Player>("DEFAULT");
            public static readonly int FOOTSTEP=GenerateChannelName<Player>("FOOTSTEP");
        }
        public sealed class Weapon
        {
            private Weapon(){}
            public static readonly int DEFAULT=GenerateChannelName<Weapon>("DEFAULT");
            public static readonly int FIRE=GenerateChannelName<Weapon>("FIRE");
            public static readonly int RELOAD=GenerateChannelName<Weapon>("RELOAD");

        }

    }

}
