using System;
using System.IO;

namespace LuluLife
{
    public static class Demo
    {
        [STAThread]
        public static void Main(string[] names)
        {
            string directory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "preview");
            Directory.CreateDirectory(directory);
            var art = new Art();
            foreach (string name in names)
            {
                var clip = art.Clips[name];
                using (var f = File.Create(Path.Combine(directory, name + ".raw")))
                {
                    for (int frame = 0; frame < clip.Offsets.Length; frame++)
                    {
                        art.Show(name, frame);
                        f.Write(art.Pixels(), 0, art.Pixels().Length);
                    }
                }
            }

            Console.WriteLine("Video only: " + art.Items.Count + " clips / " + art.TotalFrames + " frames");
        }
    }
}
