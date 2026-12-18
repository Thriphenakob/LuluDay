using System;
using System.Linq;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Globalization;
using System.IO;
using System.Text;

namespace LuluLife
{
    public class Memo
    {
        public int Id;
        public string Name = "";
        public double Due;
        public bool Done;
    }

    public partial class Memory
    {
        public double Start, Last, Food = 60, Rest = 80, Mood = 76, Plant, LastPat, LastSnack, LastOuting;
        public double X = -99999, Y = -99999;
        public bool Sleeping, Roaming = true, Pin = true, Quiet = false, ThrowEnabled, Welcome = true, DeskBreak = true, PinTime;
        public int Pace = 1, Zoom = 1, Friends, Flowers, Treasures, FocusCount, Rounds, Visits, PlantNotice, Duration = 25, Gap = 5;
        public string Day = "", LastChoice = "", RecentPlay = "", Nick = "";
        public int[] Pocket = new int[8];
        public List<string> Diary = new List<string>();
        public List<Memo> Notes = new List<Memo>();
        public int Sequence = 0, ActiveMemo = 0, TodayCount, TodayDone, Streak = 1, LastReward;
        public string Mode = "home";
        public double End, Left, Length, TodaySeconds, LastAway, NextBreak, Elapsed;
        public bool Paused;
        public int PaperCranes;
        public string LastStory = "";
        public bool DailyRhythm = true, PowerNaps = true;
        public int BedMinute = 1410, RiseMinute = 450, BedStyle;
        public double SleepEnd, RestAfter;
        // Only an explicit wake in the context panel can begin a night visit.
        public double KeptAwakeUntil, NightCall, StandAt;
        public string SleepKind = "", LastNapDay = "", Bedding="";
    }

    public static class Store
    {
        public static readonly string Root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        public static readonly string Folder = Path.Combine(Root, Distribution.IsPreview ? "LuluLife-16-GuidePreview" : "LuluLife");
        public static string FileName = Path.Combine(Folder, "companion.json");
        static JavaScriptSerializer json = new JavaScriptSerializer();
        internal static List<string> Candidates(string path,string root,bool preview)
        {
            var paths = new List<string>
            {
                path,
                path + ".bak"
            };
            if (!File.Exists(path) && !File.Exists(path + ".bak"))
            {
                var folders=preview ? new[]{"LuluLife-16-PlayPreview","LuluLife-15-DragFixPreview","LuluLife-15-StepPreview","LuluLife-15-HandPreview","LuluLife-15-VisitPreview","LuluLife-15-PocketPreview","LuluLife-15-HomePreview","LuluLife-15-PlayDemo","LuluLife-15-Preview","LuluLife-14-Preview","LuluLife-13-Preview","LuluLife","LuluLife-NightPreview"} : new[]{"LuluLife-16-GuidePreview","LuluLife-16-PlayPreview","LuluLife-15-DragFixPreview","LuluLife-15-StepPreview","LuluLife-16-Preview","LuluLife-15-Preview","LuluLife-14-Preview","LuluLife-13-Preview","LuluLife-NightPreview"};
                var candidates=folders.SelectMany(dir=>new[]{Path.Combine(root,dir,"companion.json"),Path.Combine(root,dir,"companion.json.bak")});
                paths.AddRange(candidates.Where(File.Exists).OrderByDescending(File.GetLastWriteTimeUtc));
                paths.Add(Path.Combine(root,"LuluLife","days.json"));
                paths.Add(Path.Combine(root,"LuluLife","days.json.bak"));
            }
            return paths;
        }
        public static Memory Load(string path)
        {
            // Keep tests and exports away from all real user profiles.
            return Read(path==Path.Combine(Folder,"companion.json") ? Candidates(path,Root,Distribution.IsPreview) : new List<string>{path,path+".bak"});
        }
        internal static Memory Read(List<string> paths)
        {

            foreach (string f in paths)
                try
                {
                    if (!File.Exists(f))
                        continue;
                    Memory m = json.Deserialize<Memory>(File.ReadAllText(f, Encoding.UTF8));
                    if (m == null || m.Diary == null || m.Notes == null || m.Zoom < 0 || m.Zoom > 2 || m.Pace < 0 || m.Pace > 2)
                        continue;
                    if (m.Pocket == null || m.Pocket.Length != 8)
                        m.Pocket = new int[8];
                    if (m.Mode != "work" && m.Mode != "break")
                        m.Mode = "home";
                    if (m.Duration < 1 || m.Duration > 180)
                        m.Duration = 25;
                    if (m.Gap < 1 || m.Gap > 60)
                        m.Gap = 5;
                    if (m.Mode != "home" && m.End <= 0 && !m.Paused)
                        m.Mode = "home";
                    if (m.Mode == "home")
                        m.Paused = false;
                    return m;
                }
                catch (Exception)
                {
                }

            return new Memory();
        }

        public static void Save(string path, Memory m)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string next = path + ".new";
            File.WriteAllText(next, json.Serialize(m), new UTF8Encoding(false));
            if (File.Exists(path))
                File.Replace(next, path, path + ".bak");
            else
                File.Move(next, path);
        }
    }

    public partial class Life
    {
        public static readonly DateTime Epoch = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        public static double Clock
        {
            get
            {
                return (DateTime.UtcNow - Epoch).TotalSeconds;
            }
        }

        public readonly Memory M;
        public readonly Random R;
        public readonly Art Art;
        public double Now, Since, Until, Hold, SpeechEnd, LiftTime;
        public string Pose = "", Speech = "", Offer = "", Lift, Scene = "", After = "", LastRandom = "";
        public int WalkCode, Score;
        public bool Dirty, Away, ReactionHold;
        double nextEvent, nextSolo, awayStart, offerUntil, nextReminder;
        string previousStudy = "", lastIdle = "", follow = "", deadlineAction = "";
        public bool Busy
        {
            get
            {
                return M.Mode == "work";
            }
        }

        public bool Break
        {
            get
            {
                return M.Mode == "break";
            }
        }

        public bool Timed
        {
            get
            {
                return Busy || Break;
            }
        }

        public double Remaining
        {
            get
            {
                return Timed ? Math.Max(0, M.Paused ? M.Left : M.End - Now) : 0;
            }
        }

        public DateTime Local
        {
            get
            {
                return Epoch.AddSeconds(Now).ToLocalTime();
            }
        }

        public int Days
        {
            get
            {
                return 1 + Math.Max(0, (Local.Date - Epoch.AddSeconds(M.Start).ToLocalTime().Date).Days);
            }
        }

        public int Stage
        {
            get
            {
                if (M.Plant <= 0)
                    return -1;
                double d = Now - M.Plant;
                return d < 60 ? 0 : d < 180 ? 1 : d < 360 ? 2 : 3;
            }
        }

        public string State
        {
            get
            {
                return M.Sleeping ? (StandingAsleep ? "站着睡着了" : M.SleepKind == "nap" ? "打个小盹" : "睡着了") : M.Paused ? "歇一会儿" : Busy ? "陪你专注" : Break ? "一起休息" : Away ? "在等你回来" : Offer != "" ? "在等你回应" : Feeling;
            }
        }

        public string Name
        {
            get
            {
                return String.IsNullOrWhiteSpace(M.Nick) ? "" : M.Nick + "，";
            }
        }

        public string Rank
        {
            get
            {
                return M.Friends < 8 ? "刚认识" : M.Friends < 25 ? "熟面孔" : M.Friends < 60 ? "好朋友" : M.Friends < 140 ? "老搭档" : "最好的家人";
            }
        }

        public static readonly string[] Items =
        {
            "鹅卵石",
            "白贝壳",
            "银杏叶",
            "玻璃珠",
            "橘子邮票",
            "松果船",
            "小雏菊",
            "金铃铛"
        };
        public static double Clamp(double n)
        {
            return Math.Max(0, Math.Min(100, n));
        }

        public static string Short(string s, int limit = 12)
        {
            if (s == null)
                return "";
            return new StringInfo(s).LengthInTextElements <= limit ? s : new StringInfo(s).SubstringByTextElements(0, limit) + "…";
        }

        public static string ClockText(double seconds)
        {
            int n = (int)Math.Max(0, Math.Ceiling(seconds));
            return (n / 60).ToString("00") + ":" + (n % 60).ToString("00");
        }

        public static string Clean(string s, int n)
        {
            return Short((s ?? "").Replace("\r", " ").Replace("\n", " ").Trim(), n);
        }

        public string Pick(params string[] s)
        {
            return s[R.Next(s.Length)];
        }

        public string First(params string[] names)
        {
            foreach (string id in names)
                if (Art.Clips.ContainsKey(id))
                    return id;
            return "blink";
        }

        public string Any(string avoid, params string[] names)
        {
            string[] a = names.Where(s => s != avoid && Art.Clips.ContainsKey(s)).ToArray();
            return a.Length == 0 ? First(names) : a[R.Next(a.Length)];
        }

        public void Log(string s)
        {
            M.Diary.Insert(0, Local.ToString("MM/dd  HH:mm") + "   " + s);
            if (M.Diary.Count > 96)
                M.Diary.RemoveRange(96, M.Diary.Count - 96);
            Dirty = true;
        }

        public void Bond(int k)
        {
            M.Friends += k;
            M.Mood = Clamp(M.Mood + 2 * k);
            Dirty = true;
        }

        public Life(Memory m, Art a, double t, int seed)
        {
            M = m;
            Art = a;
            R = new Random(seed);
            Now = t;
            InitRhythm();
            InitDaily();
            InitOwn();
            bool first = M.Start <= 0;
            double off = Now - M.Last;
            if (first)
            {
                M.Start = M.Last = Now;
                Log("带着一颗小橘子，搬进了你的桌面。");
            }

            Lift = First("lift", "invite");
            NewDay();
            TrimHabits();
            Age();
            starting=false;
            Schedule();
            nextSolo = Now + R.Next(15, 35);
            if (M.NextBreak < Now || off > 300)
                M.NextBreak = Now + 45 * 60;
            if (Timed)
            {
                M.Sleeping = false;
                if (!M.Paused && Remaining <= 0)
                    TimeUp();
                else
                    Study();
                return;
            }

            if (M.Sleeping)
            {
                if(NightOffDuty && (M.SleepKind=="nap" || M.SleepKind=="demo")){M.SleepKind="night";M.SleepEnd=0;}
                if(StandingAsleep && NightOffDuty && M.SleepEnd<=Now){SettleOnPillow();return;}
                if (SleepDueToEnd()) { WakeNaturally(); return; }
                NapLoop();
                Since -= Art.Clips[Pose].A / 24.0;
                return;
            }

            if (NightOffDuty)
            {
                NightRoutine(true);
                return;
            }
            Play("wave");
            if(first&&!M.Quiet&&M.Voice>0)Speak("你好呀！右键打开小屋，看看今天吃什么。");
            else if(CanChat()){
                if(Active!=null) AutoAsk("resume","resume",13);
                else Chat(off>14400 ? "return" : Local.Hour<6?"late":Local.Hour<11?"morning":"hello");
            }
        }

        void NewDay()
        {
            string id = Local.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
            if (M.Day == id)
                return;
            M.Streak = M.Day == Local.AddDays(-1).ToString("yyyyMMdd", CultureInfo.InvariantCulture) ? M.Streak + 1 : 1;
            M.Day = id;
            TrimHabits();
            M.TodayCount = 0;
            M.TodaySeconds = 0;
            M.TodayDone = 0;
            M.Visits++;
            Dirty = true;
        }

        void Age()
        {
            double elapsed = Now - M.Last;
            if (elapsed < 0)
            {
                M.Last = Now;
                return;
            }

            if (elapsed < 1)
                return;
            LiveFor(elapsed);
            M.Last = Now;
        }

        public void Schedule()
        {
            nextEvent = Now + (M.Pace == 0 ? R.Next(620, 1020) : M.Pace == 2 ? R.Next(96, 210) : R.Next(270, 504));
            nextSolo = Now + SoloGap();
        }

        public void Cancel()
        {
            StopShowingOff();
            ResetEpisode();
            settling = "";
            pendingPet = 0;
            handlingPet = false;
            ReactionHold = false;
            Offer = "";
            offerUntil = 0;
            WalkCode = 0;
            Speech = "";
            SpeechEnd = 0;
            Scene = "";
            Score = 0;
            After = "";
            follow = "";
            deadlineAction = "";
            Schedule();
        }

        public void Speak(string s, double seconds = 4.3)
        {
            Speech = s;
            SpeechEnd = String.IsNullOrEmpty(s) ? 0 : Now + seconds;
        }

        public void Ask(string action, string msg, double sec = 11)
        {
            Offer = action;
            offerUntil = Now + sec;
            Speak(msg, sec);
        }

        public void Play(string id, string msg = "", double hold = 0, string after = "")
        {
            StopShowingOff();ResetEpisode();
            retracting=false;
            Pose = First(id);
            Since = Now;
            Hold = Math.Max(0, hold);
            Until = Now + Art.Clips[Pose].Duration + Hold;
            After = after;
            Scene = "";
            WalkCode = Pose == "walk" && M.Roaming ? (R.Next(2) == 0 ? 1 : -1) : 0;
            ReactionHold = false;
            if (!String.IsNullOrEmpty(msg))
                Speak(msg);
        }

        public void Idle()
        {
            if (M.Sleeping || Away)
            {
                NapLoop();
                return;
            }

            if (Timed && Offer == "")
            {
                Study();
                return;
            }

            if(NightOffDuty){NightRoutine(false);return;}
            string id = Any(lastIdle, "resting", "blink", "companion", "calm");
            lastIdle = id;
            if (M.Quiet || Busy)
                id = First("resting", "blink");
            Play(id, "", id == "companion" ? R.Next(6, 15) : R.Next(3, 7));
        }

        public int FrameIndex(double at)
        {
            Clip c = Art.Clips[Pose];
            int special=ReactionFrame(at);if(special>=0)return special;
            if(retracting)return Math.Max(0,c.At-(int)(Math.Max(0,at-Since)*24));
            if (ReactionHold)
            {
                int n = Pose == "sorry" ? 1 : Pose == "peek" ? 2 : Pose == "yam" ? 3 : 0;
                if(Moments.ContainsKey(Pose))n=2;
                return c.At + (int)Math.Round(n * Math.Sin((at - Since - c.At / 24.0) * 1.35));
            }

            double elapsed=at-Since;
            if(respondingAt>0 && at>respondingAt)elapsed+=(at-respondingAt)*.6;
            return c.Frame(elapsed, Hold);
        }

        public void SetAway(double inactive, bool visible)
        {
            if(NightOffDuty)return;
            if (!visible || M.Sleeping || M.Quiet || !M.Welcome)
            {
                if (Away)
                {
                    Away = false;
                    Cancel();
                    Idle();
                }

                return;
            }

            if (inactive >= 185 && !Away && !Timed && settling == "" && Now >= ignoreIdleUntil)
            {
                Away = true;
                awayStart = Now;
                Cancel();
                NapLoop();
                return;
            }

            if (inactive < 3 && Away)
            {
                Away = false;
                M.NextBreak = Now + 2700;
                Cancel();
                if (Now - awayStart >= 25 && Now - M.LastAway > 540)
                {
                    M.LastAway = Now;
                    Dirty = true;
                    RiseFromPose(First("rub","wave"), "");
                    Chat("return");
                }
                else
                    RiseFromPose("resting", "");
            }

            if (inactive > 145 && !Timed)
                M.NextBreak = Now + 2700;
        }

        public void Tick(double time, bool pause)
        {
            Now = time;
            NewDay();
            Age();
            if (Timed && !M.Paused && Remaining <= 0)
            {
                TimeUp();
                return;
            }

            if (pause)
                return;
            if (ProcessRest())
                return;
            if (Away || M.Sleeping)
            {
                if (Now >= Until)
                    NapLoop();
                return;
            }

            if (Offer != "" && Now >= offerUntil)
            {
                Expire();
                return;
            }

            if (!M.Quiet && !Timed && Offer == "" && Now >= nextReminder)
            {
                nextReminder = Now + 7;
                var reminder = M.Notes.FirstOrDefault(x => !x.Done && x.Due > 0 && x.Due <= Now);
                if (reminder != null)
                {
                    reminder.Due = 0;
                    Dirty = true;
                    deadlineAction = reminder.Id.ToString();
                    Play(First("clock", "paper"));
                    Ask("due", "你让我记的「" + Short(reminder.Name) + "」，要开始吗？", 18);
                    return;
                }
            }

            if (ReactionHold)
                return;
            if (Scene != "" && Art.Clips[Pose].At > 0 && Now - Since >= Art.Clips[Pose].At / 24.0 && Now < Until && follow != "")
            {
                ReactionHold = true;
                Ask("scene", follow, 6.5);
                return;
            }

            if (Now < Until)
                return;
            if(StepOwn())return;
            if (pendingPet != 0 && handlingPet && !Timed && Offer == "")
            {
                bool head = pendingPet != 2;
                bool orange = pendingPet == 3;
                pendingPet = 0;
                PetResponse(head, true,orange);
                return;
            }
            handlingPet = false;
            if (Offer != "")
            {
                if (After != "")
                {
                    var p = After;
                    After = "";
                    Play(p);
                }
                else if(NightOffDuty)
                    Play(First("droop","doze"),"",6);
                else
                    Play("blink");
                return;
            }

            if (After != "")
            {
                string next = After;
                After = "";
                if(next=="pout" && M.PoutUntil>Now)Play(next,"花瓣呢……只剩下这根小棍了。",1.4);
                else Play(next);
                return;
            }

            if (Timed)
            {
                Study();
                return;
            }

            if (TryRest()) return;
            if (FollowWork()) return;
            if (!M.Quiet)
            {
                if(TryDaily())return;
                if(TryOwn())return;
                if (M.DeskBreak && Now >= M.NextBreak)
                {
                    M.NextBreak = Now + 45 * 60;
                    Play(First("tea", "drink"));
                    AutoAsk("rest","deskbreak",16);
                    return;
                }

                if (Stage > M.PlantNotice && M.Plant > 0 && (Stage == 1 || Stage == 3))
                {
                    M.PlantNotice = Stage;
                    Dirty = true;
                    Play(Stage == 1 ? First("leaf", "think") : First("offer", "leaf"));
                    if (Stage == 3)
                        AutoAsk("bloom","bloom",12);
                    else
                        Chat("leaf");
                    return;
                }

                if (Now >= nextEvent)
                {
                    Surprise(false);
                    return;
                }

                if (Now >= nextSolo)
                {
                    DailyIdle();
                    return;
                }
            }

            Idle();
        }
    }
}
