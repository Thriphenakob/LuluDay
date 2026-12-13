using System;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Diagnostics;

namespace LuluLife
{
    public static class Test
    {
        static int n;
        static void Check(bool ok, string why)
        {
            if (!ok)
                throw new Exception("Failed: " + why);
            n++;
        }

        public static void Export(UIElement e, int w, int h, string path)
        {
            e.Measure(new Size(w, h));
            e.Arrange(new Rect(0, 0, w, h));
            e.UpdateLayout();
            var b = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
            b.Render(e);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(b));
            using (var f = File.Create(path))
                png.Save(f);
        }

        public static void Run(string folder)
        {
            Directory.CreateDirectory(folder);
            Store.FileName = Path.Combine(folder, "test.json");
            Check(PanelWindow.CodeLicense().Contains("MIT License"), "embedded source license");
            var art = new Art();
            // Run the simulated day from local noon, independent of midnight on the test machine.
            double t = (DateTime.Today.AddHours(12).ToUniversalTime() - Life.Epoch).TotalSeconds;
            Func<Life> create = () => new Life(new Memory(), art, t, 3145);
            var l = create();
            var timer = Stopwatch.StartNew();
            foreach (Clip c in art.Items)
            {
                Check(art.Get(c.Name) != null, "thumbnail");
                for (int i = 0; i < c.Offsets.Length; i++)
                {
                    art.Show(c.Name, i);
                    var px = art.Pixels();
                    int area = 0;
                    for (int a = 3; a < px.Length; a += 4)
                        if (px[a] > 90)
                            area++;
                    Check(area >= 1400 && area < 30000, c.Name + " frame " + i);
                }

                l = create();
                l.Do("play/" + c.Name);
                Check(l.Pose == c.Name, "launch " + c.Name);
                bool offer = false;
                for (int i = 0; i < 75; i++)
                {
                    l.Tick(t + i * .1, false);
                    art.Frame(l, l.Now, false);
                    if (l.ReactionHold)
                    {
                        offer = true;
                        l.Tap(false);
                    }
                }

                if (c.At > 0)
                    Check(offer, "cue " + c.Name);
                Check(!l.ReactionHold, "response " + c.Name);
                l = create();
                l.Launch(c.Name);
                for (int i = 0; i < 140; i++)
                    l.Tick(t + i * .12, false);
                Check(!l.ReactionHold, "timeout " + c.Name);
            }

            File.WriteAllText(Path.Combine(folder, "film.txt"), art.Items.Count + " video clips, " + art.TotalFrames + " frames. All decoded. Per-clip triggers, interaction and timeout tests " + timer.Elapsed.TotalSeconds.ToString("0.00") + "s");
            l = create();
            l.Add("先写摘要");
            int k = l.Active.Id;
            l.BeginWork(25);
            l.Tick(t + 60, false);
            Check(l.Busy && Math.Abs(l.Remaining - 1440) < .1, "running");
            l.Pause();
            l.Tick(t + 300, false);
            Check(l.M.Paused && l.Remaining == 1440, "pause");
            l.Add("去接水");
            Check(l.Active.Id == k, "keep working task");
            Store.Save(Store.FileName, l.M);
            l = new Life(Store.Load(Store.FileName), art, t + 700, 23);
            Check(l.M.Paused && l.Remaining == 1440 && l.Active.Id == k, "paused restore");
            l.Pause();
            l.Tick(t + 2141, false);
            Check(!l.Timed && l.M.TodayCount == 1 && !l.Note(k).Done && l.Offer == "rest", "time up");
            l.Tap(true);
            Check(l.Break && l.Remaining == 300, "break");
            l.Tick(t + 2442, false);
            Check(l.Offer == "resume", "return");
            l.Tap(true);
            Check(l.Busy && l.Active.Id == k && l.Remaining == 1500, "resume same");
            l.Tick(t + 2500, false);
            l.Complete(k);
            Check(l.Note(k).Done && !l.Busy, "completion");
            l.Complete(k);
            Check(!l.Note(k).Done, "undo");
            l = create();
            l.Add("检查图例");
            l.Remind(l.Active.Id, 10);
            l.Tick(t + 603, false);
            Check(l.Offer == "due", "reminder");
            l.Tap(true);
            Check(l.Busy, "due start");
            l = create();
            l.Do("stuck");
            l.Tap(true);
            Check(l.Remaining == 300 && l.M.Duration == 25, "5 min");
            l.Tick(t + 306, false);
            l.Tick(t + 352, false);
            Check(!l.Timed && l.Offer == "", "missed");
            l = create();
            l.Do("sleep");
            l.Tick(t + 201, false);
            Check(l.M.Sleeping, "nap");
            l.Tap(true);
            Check(!l.M.Sleeping, "wake");
            l = create();
            l.SetAway(245, true);
            Check(l.Away, "away");
            l.Tick(t + 80, false);
            l.SetAway(.45, true);
            Check(!l.Away && l.Pose == "wave", "return");
            l.M.Quiet = true;
            l.Tick(t + 2300, false);
            Check(l.Offer == "", "quiet");
            l.Do("plant");
            l.Tick(t + 2700, false);
            l.Do("plant");
            Check(l.M.Flowers == 1, "garden");
            l = create();
            l.BeginWork(15);
            Store.Save(Store.FileName, l.M);
            l = new Life(Store.Load(Store.FileName), art, t + 901, 85);
            Check(!l.Timed && l.M.TodayCount == 1, "expired offline");
            Store.Save(Store.FileName, l.M);
            File.WriteAllText(Store.FileName, "{");
            Check(Store.Load(Store.FileName).Mode == "work", "backup");
            l = create();
            l.Do("event");
            for (int i = 1; i < 250; i++)
            {
                l.Tick(t + i * 16, false);
                l.Surprise(true);
                Check(art.Clips.ContainsKey(l.Pose), "pick");
            }

            var g = new Grab();
            Vector v;
            g.Begin(new Point(100, 110), new Point(122, 135), 0);
            Check(!g.SampleAt(new Point(102, 115), .01) && !g.Moved, "ignore jitter");
            for (int i = 1; i < 62; i++)
            {
                Point p = new Point(100 + i * 15, 110 + i % 3);
                g.SampleAt(p, i * .016);
                Check(g.X - p.X == 22 && g.Y - p.Y == 25, "anchor");
            }

            Check(!g.End(new Point(1060, 111), 1.01, false, out v), "no accidental throw");
            g.Begin(new Point(), new Point(), 0);
            for (int i = 1; i <= 9; i++)
                g.SampleAt(new Point(i * 20, 0), .01 * i);
            Check(g.End(new Point(200, 0), .1, true, out v) && v.X > 1000, "throw");
            File.WriteAllText(Path.Combine(folder, "passed.txt"), "PASS " + n + " checks");
        }
    }
}
