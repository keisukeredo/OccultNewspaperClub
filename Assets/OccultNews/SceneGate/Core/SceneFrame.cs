using System;
using System.Collections.Generic;

namespace OccultNews.SceneGate
{
    /// <summary>
    /// One segmentation result resampled onto a grid over the visible screen.
    /// Grid coordinates are normalized with the origin at the bottom left, like Unity's viewport.
    /// </summary>
    public sealed class SceneFrame
    {
        readonly SceneChannel[] cells;
        readonly float[] coverage = new float[SceneChannels.Count];

        public int Columns { get; }
        public int Rows { get; }

        public SceneFrame(int columns, int rows)
        {
            if (columns <= 0 || rows <= 0) throw new ArgumentOutOfRangeException(nameof(columns));
            Columns = columns;
            Rows = rows;
            cells = new SceneChannel[columns * rows];
        }

        public SceneChannel Cell(int column, int row) => cells[row * Columns + column];

        /// <summary>Channels at a viewport point. Points outside the screen have none.</summary>
        public SceneChannel At(float x, float y)
        {
            if (!(x >= 0 && x <= 1 && y >= 0 && y <= 1)) return SceneChannel.None;
            return Cell(Math.Min(Columns - 1, (int)(x * Columns)), Math.Min(Rows - 1, (int)(y * Rows)));
        }

        /// <summary>Share of the screen, 0..1, covered by one channel.</summary>
        public float Coverage(SceneChannel channel)
        {
            var i = SceneChannels.IndexOf(channel);
            if (i < 0) throw new ArgumentOutOfRangeException(nameof(channel), channel, null);
            return coverage[i];
        }

        /// <summary>Fills the grid from a sampler that takes viewport coordinates.</summary>
        public void Fill(Func<float, float, SceneChannel> sample)
        {
            var counts = new int[SceneChannels.Count];
            for (var r = 0; r < Rows; r++)
            for (var c = 0; c < Columns; c++)
            {
                var v = sample((c + 0.5f) / Columns, (r + 0.5f) / Rows) & SceneChannels.Mask;
                cells[r * Columns + c] = v;
                for (var i = 0; i < SceneChannels.Count; i++)
                    if (((int)v & (1 << i)) != 0) counts[i]++;
            }
            for (var i = 0; i < SceneChannels.Count; i++) coverage[i] = counts[i] / (float)cells.Length;
        }

        /// <summary>The most specific ground in view, for choosing how traces look. None when no ground is in view.</summary>
        public SceneChannel DominantGround(float minimum = 0.05f)
        {
            var best = SceneChannel.None;
            var most = 0f;
            foreach (var c in new[] { SceneChannel.Grass, SceneChannel.NaturalGround, SceneChannel.ArtificialGround })
            {
                var v = Coverage(c);
                if (v >= minimum && v > most)
                {
                    best = c;
                    most = v;
                }
            }
            // Grass is also natural ground, so it wins when it makes up most of that ground.
            var grass = Coverage(SceneChannel.Grass);
            if (best == SceneChannel.NaturalGround && grass >= minimum && grass >= most * 0.5f) return SceneChannel.Grass;
            if (best == SceneChannel.None && Coverage(SceneChannel.Ground) >= minimum) return SceneChannel.Ground;
            return best;
        }
    }

    /// <summary>Decodes NSDK's packed buffer: one uint per pixel, channel index 0 in the most significant bit.</summary>
    public sealed class PackedChannels
    {
        readonly uint[] bits = new uint[SceneChannels.Count];

        /// <param name="order">Channels in the order the SDK reports them. Unknown entries are passed as None.</param>
        public PackedChannels(IReadOnlyList<SceneChannel> order)
        {
            for (var i = 0; i < order.Count && i < 32; i++)
            {
                var k = SceneChannels.IndexOf(order[i]);
                if (k >= 0) bits[k] = 1u << (31 - i);
            }
        }

        public SceneChannel Decode(uint packed)
        {
            var v = 0;
            for (var i = 0; i < SceneChannels.Count; i++)
                if ((packed & bits[i]) != 0) v |= 1 << i;
            return (SceneChannel)v;
        }
    }
}
