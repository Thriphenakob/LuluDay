using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Reflection;

namespace LuluLife
{
    public class Clip
    {
        public string Name, Label, Kind;
        public int Thumb, A, B, At;
        public long[] Offsets;
        public double Duration
        {
            get
            {
                return Offsets.Length / 24.0;
            }
        }

        public Clip(string line, long[] offsets)
        {
            var args = line.Split('|');
            Name = args[0];
            Label = args[1];
            Kind = args[2];
            Thumb = int.Parse(args[3]);
            A = int.Parse(args[4]);
            B = int.Parse(args[5]);
            At = int.Parse(args[6]);
            Offsets = offsets;
            if (Thumb < 0 || Thumb >= offsets.Length || A < 0 || B < A || B >= offsets.Length || At < 0 || At >= offsets.Length)
                throw new Exception("Clip parameters " + Name);
        }

        public int Frame(double t, double hold)
        {
            double f = Math.Max(0, t) * 24;
            if (hold > 0 && f >= A)
            {
                if (f < A + hold * 24)
                {
                    double len = B - A;
                    if (len < 1)
                        return A;
                    double n = Math.Max(1, Math.Round(hold * 24 / (2 * len)));
                    double x = (f - A) * n / (hold * 24);
                    double tri = 1 - Math.Abs(2 * (x - Math.Floor(x)) - 1);
                    return Math.Min(B, A + (int)Math.Round(len * tri));
                }

                f -= hold * 24;
            }

            return Math.Max(0, Math.Min(Offsets.Length - 1, (int)(f + .000001)));
        }
    }

    public sealed class Art
    {
        public readonly List<Clip> Items = new List<Clip>();
        public readonly Dictionary<string, Clip> Clips = new Dictionary<string, Clip>();
        public readonly Dictionary<string, BitmapSource> Icons = new Dictionary<string, BitmapSource>();
        const int W = 192, H = 208;
        public int Decoded, TotalFrames, Number;
        public string Current;
        long previous = -1;
        readonly byte[] pixels = new byte[W * H * 4];
        readonly Stream data;
        readonly WriteableBitmap canvas = new WriteableBitmap(W, H, 96, 96, PixelFormats.Bgra32, null);
        public Art()
        {
            data = Assembly.GetExecutingAssembly().GetManifestResourceStream("video.pack");
            BinaryReader r = new BinaryReader(data);
            if (r.ReadString() != "LULU-VIDEO-4")
                throw new InvalidDataException();
            int n = r.ReadInt32();
            for (int i = 0; i < n; i++)
            {
                string line = r.ReadString();
                int count = r.ReadInt32();
                TotalFrames += count;
                long[] points = new long[count];
                for (int j = 0; j < count; j++)
                {
                    int size = r.ReadInt32();
                    points[j] = data.Position;
                    data.Seek(size, SeekOrigin.Current);
                }

                var c = new Clip(line, points);
                Clips.Add(c.Name, c);
                Items.Add(c);
            }

            if (data.Position != data.Length)
                throw new InvalidDataException("Video package length");
        }

        void Decode(long key)
        {
            data.Position = key;
            int len = 0;
            using (var z = new DeflateStream(data, CompressionMode.Decompress, true))
            {
                while (len < pixels.Length)
                {
                    int n = z.Read(pixels, len, pixels.Length - len);
                    if (n == 0)
                        throw new InvalidDataException("Truncated video");
                    len += n;
                }
            }

            for (int row = 0; row < pixels.Length; row += W * 4)
                for (int j = row + 4; j < row + W * 4; j++)
                    pixels[j] = unchecked((byte)(pixels[j] + pixels[j - 4]));
        }

        public BitmapSource Get(string name)
        {
            BitmapSource icon;
            if (Icons.TryGetValue(name, out icon))
                return icon;
            Clip c = Clips[name];
            Decode(c.Offsets[c.Thumb]);
            icon = BitmapSource.Create(W, H, 96, 96, PixelFormats.Bgra32, null, pixels, W * 4);
            icon.Freeze();
            Icons[name] = icon;
            return icon;
        }

        public BitmapSource Show(string name, int i)
        {
            var c = Clips[name];
            i = Math.Max(0, Math.Min(i, c.Offsets.Length - 1));
            long key = c.Offsets[i];
            if (previous != key)
            {
                Decode(key);
                canvas.WritePixels(new System.Windows.Int32Rect(0, 0, W, H), pixels, W * 4, 0);
                previous = key;
                Decoded++;
            }

            Current = name;
            Number = i;
            return canvas;
        }

        public byte[] Pixels()
        {
            return pixels;
        }

        public BitmapSource Frame(Life l, double time, bool carried)
        {
            if (carried && !l.M.Sleeping)
            {
                Clip c = Clips[l.Lift];
                int f = c.A;
                if (c.B > c.A)
                {
                    int q = (int)((time - l.LiftTime) * 24) % (2 * (c.B - c.A));
                    f = c.B - Math.Abs(q - (c.B - c.A));
                }

                return Show(c.Name, f);
            }

            return Show(l.Pose, l.FrameIndex(time));
        }
    }
}
