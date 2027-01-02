using System;
using System.Collections.Generic;

namespace OccultNews.SceneGate
{
    /// <summary>The five kinds of place NSDK 4.5 SceneSegmentation can tell apart. Flags, so several can be combined.</summary>
    [Flags]
    public enum SceneChannel
    {
        None = 0,
        Sky = 1 << 0,
        Ground = 1 << 1,
        NaturalGround = 1 << 2,
        ArtificialGround = 1 << 3,
        Grass = 1 << 4
    }

    public static class SceneChannels
    {
        public const int Count = 5;

        public static readonly IReadOnlyList<SceneChannel> All = new[]
        {
            SceneChannel.Sky, SceneChannel.Ground, SceneChannel.NaturalGround,
            SceneChannel.ArtificialGround, SceneChannel.Grass
        };

        public const SceneChannel Mask = SceneChannel.Sky | SceneChannel.Ground | SceneChannel.NaturalGround |
                                         SceneChannel.ArtificialGround | SceneChannel.Grass;

        /// <summary>Index 0..4 of a single channel, or -1 for anything else.</summary>
        public static int IndexOf(SceneChannel channel)
        {
            for (var i = 0; i < Count; i++)
                if (All[i] == channel) return i;
            return -1;
        }

        /// <summary>The name NSDK uses for the channel.</summary>
        public static string Id(SceneChannel channel)
        {
            switch (channel)
            {
                case SceneChannel.Sky: return "sky";
                case SceneChannel.Ground: return "ground";
                case SceneChannel.NaturalGround: return "natural_ground";
                case SceneChannel.ArtificialGround: return "artificial_ground";
                case SceneChannel.Grass: return "grass";
                default: throw new ArgumentOutOfRangeException(nameof(channel), channel, null);
            }
        }

        public static bool TryParse(string id, out SceneChannel channel)
        {
            foreach (var c in All)
                if (Id(c) == id)
                {
                    channel = c;
                    return true;
                }
            channel = SceneChannel.None;
            return false;
        }

        public static IEnumerable<SceneChannel> Each(SceneChannel channels)
        {
            foreach (var c in All)
                if ((channels & c) != 0) yield return c;
        }
    }
}
