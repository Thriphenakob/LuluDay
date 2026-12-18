using System;
using System.IO;
using System.Linq;
using System.IO.Compression;
using System.Diagnostics;
using System.Collections.Generic;

class Pack
{
    const int W = 192, H = 208, L = W * H * 4;
    static bool Read(Stream s, byte[] f)
    {
        int p = 0;
        while (p < L)
        {
            int r = s.Read(f, p, L - p);
            if (r == 0)
            {
                if (p != 0)
                    throw new Exception("truncated frame");
                return false;
            }

            p += r;
        }

        return true;
    }

    static void Encode(BinaryWriter wr, byte[] f)
    {
        // Lossless, horizontal prediction inside each BGRA row. Every frame is independently seekable.
        for (int i = L - 1; i >= 4; i--)
            if (i % (W * 4) >= 4)
                f[i] = unchecked((byte)(f[i] - f[i - 4]));
        using (var ms = new MemoryStream())
        {
            using (var z = new DeflateStream(ms, CompressionLevel.Fastest, true))
                z.Write(f, 0, f.Length);
            wr.Write((int)ms.Length);
            wr.Write(ms.GetBuffer(), 0, (int)ms.Length);
        }
    }

    static void Main()
    {
        var lines = File.ReadAllLines("assets/library.txt").Where(l => l.Trim().Length > 0 && !l.StartsWith("#")).ToArray();
        var names = new HashSet<string>();
        using (var wr = new BinaryWriter(File.Create("build/video.pack.tmp")))
        {
            wr.Write("LULU-VIDEO-4");
            wr.Write(lines.Length);
            foreach (string line in lines)
            {
                string[] row = line.Trim().Split('|');
                string id = row[0];
                if (row.Length < 7 || row.Length > 8 || !System.Text.RegularExpressions.Regex.IsMatch(id, "^[a-z][a-z0-9_-]*$"))
                    throw new InvalidDataException("Invalid action in library.txt: " + id);
                if (!names.Add(id))
                    throw new Exception("duplicate " + id);
                string path = "assets/clips/" + id + ".webm";
                if (!File.Exists(path))
                    throw new FileNotFoundException(path);
                var filter = "scale=224:224:flags=lanczos,crop=192:208:16:0";
                if (id == "pine")
                    filter = "crop=288:312:240:200,scale=192:208:flags=lanczos";
                if (id == "peek")
                    filter = "scale=216:216:flags=lanczos,crop=192:208:12:0,pad=192:214:0:6:color=black@0,crop=192:208:0:0";
                if (id == "grin")
                    filter = "select='between(n,9,26)+between(n,35,57)+between(n,104,119)',setpts=N/(24*TB)," + filter;
                if (id == "yam")
                    filter = "trim=start_frame=3:end_frame=76,setpts=PTS-STARTPTS," + filter;
                if (row.Length > 7 && row[7] != "")
                    filter = row[7];
                if (filter.Contains("\""))
                    throw new InvalidDataException("Unexpected quote in filter: " + id);
                var info = new ProcessStartInfo("ffmpeg", "-loglevel error -nostdin -vcodec libvpx-vp9 -i \"" + path + "\" -an -vf \"format=rgba," + filter + "\" -fps_mode passthrough -f rawvideo -pix_fmt bgra -");
                info.UseShellExecute = false;
                info.RedirectStandardOutput = true;
                info.CreateNoWindow = true;
                wr.Write(line);
                long pos = wr.BaseStream.Position;
                wr.Write(0);
                int frames = 0, min = L, max = 0, edges = 0;
                byte[] buf = new byte[L];
                using (var proc = Process.Start(info))
                {
                    while (Read(proc.StandardOutput.BaseStream, buf))
                    {
                        int area = 0;
                        bool edge = false;
                        for (int i = 0; i < L; i += 4)
                        {
                            if (buf[i + 3] < 10)
                            {
                                buf[i] = buf[i + 1] = buf[i + 2] = buf[i + 3] = 0;
                                continue;
                            }

                            if (buf[i + 3] < 80)
                                continue;
                            area++;
                            int p = i / 4;
                            if (p % W == 0 || p % W == W - 1 || p / W == H - 1 || p / W == 0)
                                edge = true;
                        }

                        if (edge)
                            edges++;
                        frames++;
                        min = Math.Min(area, min);
                        max = Math.Max(area, max);
                        Encode(wr, buf);
                    }

                    proc.WaitForExit();
                    if (proc.ExitCode != 0 || frames < 12 || min < 1400 || max > W * H * .88)
                        throw new Exception("Check alpha in " + id);
                }

                long p0 = wr.BaseStream.Position;
                wr.BaseStream.Position = pos;
                wr.Write(frames);
                wr.BaseStream.Position = p0;
                Console.WriteLine("{0} n={1} area={2}-{3} edges={4}", id, frames, min, max, edges);
            }
        }
    }
}
