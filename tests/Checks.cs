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
    public static partial class Test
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

        internal static void DragChecks(Art art,string folder)
        {
            double noon=(DateTime.Today.AddHours(12).ToUniversalTime()-Life.Epoch).TotalSeconds;
            var log=new System.Text.StringBuilder();
            foreach(int zoom in new[]{0,1,2})
            foreach(var area in new[]{new Rect(0,0,1920,1040),new Rect(-1536,-480,1536,926),new Rect(0,32,1280,928)}){
                var l=new Life(new Memory{Zoom=zoom,DailyRhythm=false,ThrowEnabled=true},art,noon,617);
                var b=new PlayBridge(l);b.Begin();var c=b.C;
                var w=new PlayDeck(b,area,area.Left+area.Width*.43,area.Bottom+54,true);
                double u=w.CharacterWidth/236.16;
                double h=c.Y-105,home=w.Base,mid=c.X;
                Action layout=()=>{
                   w.Draw();w.Measure(new Size(w.Width,w.Height));w.Arrange(new Rect(0,0,w.Width,w.Height));w.UpdateLayout();
                };
                Func<double,double,bool> target=(a,y)=>VisualTreeHelper.HitTest(w,new Point(w.OriginX-w.Left+a*u,w.OriginY-w.Top+y*u))!=null;
                layout();
                Check(w.Top>=area.Top&&w.Top+w.Height<=area.Bottom+.01&&w.Base<=area.Bottom-2.99,"clamp game to usable work area");
                Check(VisualTreeHelper.HitTest(w,new Point(22,24))==null,"empty desktop stays transparent");
                Check(target(c.Bx,c.By)&&target(mid,h),"both objects can be grabbed at the bottom");
                Check(w.Press(new Point(mid,h),true,noon),"pickup at bottom");
                w.MovePointer(new Point(mid,h-650/u),noon+.9);
                c.Advance(.016);layout();
                Check(c.Drag==2&&Math.Abs((Court.Floor-c.Y)*u-650)<.01&&target(mid,c.Y-105),"lift above old cutoff");
                w.FinishDrag(false,noon+1.2);c.Advance(.05);layout();
                Check(c.Drag==0&&c.Air==0&&Math.Abs(w.Base-home+650)<.01&&c.Pose!="lift","gentle drop preserves height");
                Check(target(c.Bx,c.By)&&target(c.X,c.Y-105)&&Math.Abs(c.By+Court.Radius-c.Y)<.01,"ball and pet at new height");
                double head=c.Y-154;
                w.Press(new Point(c.X,head),true,noon+2);
                w.MovePointer(new Point(mid+16,head),noon+2.04);
                Check(c.Drag==3,"still a stroke");
                w.MovePointer(new Point(mid+17,head+1540/u),noon+3);
                Check(c.Drag==2&&Math.Abs(c.Y-c.DropLimit)<.01,"stroke turns into pickup, lower bound");
                w.CheckPointer(false,true,noon+3.01);c.Advance(.04);layout();
                Check(c.Drag==0&&c.Air==0&&Math.Abs(w.Base-home)<.01&&target(c.Bx,c.By),"lost capture at taskbar recovers");
                var ball=new Point(c.Bx,c.By);
                Check(w.Press(ball,false,noon+4)&&c.Drag==1,"ball after cancelled drag");
                w.MovePointer(new Point(ball.X,ball.Y-640/u),noon+4.5);layout();
                Check(Math.Abs((ball.Y-c.By)*u-640)<.01&&target(c.Bx,c.By),"ball follows long vertical pull");
                w.MovePointer(new Point(c.FieldLeft-70,c.Ceiling-100),noon+5);layout();
                Check(target(c.Bx,c.By)&&c.Bx>=c.FieldLeft+Court.Radius&&c.By>=c.Ceiling+Court.Radius,"ball top left remains hittable");
                w.CheckPointer(true,false,noon+5.1);
                Check(c.Drag==0&&c.Ball!=Court.BallState.Held,"missed release clears ball grip");
                w.Press(new Point(c.Bx,c.By),false,noon+6);
                w.MovePointer(new Point(c.FieldRight+900,c.DropLimit+600),noon+6.4);
                w.FinishDrag(false,noon+6.8);c.Advance(.02);layout();
                Check(target(c.Bx,c.By)&&w.OriginY+(c.By+Court.Radius)*u<area.Bottom,"ball bottom right remains hittable");
                c.FreeThrow=false;
                w.Press(new Point(c.X,c.Y-105),true,noon+6.82);
                for(int i=1;i<=6;i++){
                   w.MovePointer(new Point(mid,h-i*22/u),noon+6.82+i*.014);
                   c.Advance(.014);
                }
                w.FinishDrag(false,noon+6.91);
                Check(c.Air==0&&Math.Abs(w.Base-home+132)<.01,"disabled toss respects new height even on fast movement");
                w.Press(new Point(c.Bx,c.By),false,noon+6.92);
                w.MovePointer(new Point(c.Bx,c.DropLimit+200),noon+6.95);
                w.FinishDrag(true,noon+6.99);
                Check(c.Air==1&&Math.Abs(home-w.Base)<.01,"pulling ball down restores lower play height");
                for(int j=0;j<80;j++)c.Advance(.016);
                Check(c.Air==0&&c.Y==Court.Floor,"returns from higher level");
                c.FreeThrow=true;
                mid=c.X;
                w.Press(new Point(c.X,c.Y-105),true,noon+7);
                for(int i=1;i<=7;i++){
                    w.MovePointer(new Point(mid,h-i*27/u),noon+7+i*.014);
                    c.Advance(.014);
                }
                w.FinishDrag(false,noon+7.1);Check(c.Air==2,"fast toss is still a throw");
                for(int i=0;i<180;i++)c.Advance(.016);
                Check(c.Air==0&&c.Y==Court.Floor,"lands after intentional throw");
                w.Press(new Point(c.X+82,c.Y-100),true,noon+8);
                Check(c.Drag==3,"outstretched arm can be held");
                w.Select(2);Check(c.Drag==0,"switch clears old drag");
                foreach(int id in new[]{2,5}){
                    w.Select(id);var a=new Point(c.HX,c.HY);
                    w.Press(a,false,noon+9);
                    w.MovePointer(new Point(a.X,a.Y-620/u),noon+9.7);
                    Check(c.Drag==4&&Math.Abs((a.Y-c.HY)*u-620)<.01,"food / ice can be pulled up");
                    w.CheckPointer(false,true,noon+9.8);Check(c.Drag==0,"release food on cancellation");
                }
                w.Close();b.Finish();
                log.AppendLine("PASS zoom="+zoom+" area="+area+" lift=650 ball=640 stroke/drop/recapture/throw/food");
            }
            File.WriteAllText(Path.Combine(folder,"drag-checks.txt"),log.ToString());
        }

        public static void Run(string folder)
        {
            Directory.CreateDirectory(folder);
            Store.FileName = Path.Combine(folder, "test.json");
            Check(PanelWindow.CodeLicense().Contains("MIT License"), "embedded source license");
            var art = new Art();
            GuideChecks(folder);DragChecks(art,folder);PlayChecks(art,folder);SuiteChecks(art,folder);PocketChecks(art,folder);VisitChecks(art,folder);HandTests(art,folder);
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
            Check(!l.Away && l.Pose == "sleep" && l.After==l.First("rub","wave"), "finish sleeping clip on return");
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
            VerifyRhythm(art,t,folder);
            VerifyNightRules(art,folder);
            VerifyDaily(art,t,folder);
            VerifyMoments(art,t,folder);
            VerifyOwn(art,t,folder);
            File.WriteAllText(Path.Combine(folder, "passed.txt"), "PASS " + n + " checks");
        }

        static void VerifyRhythm(Art art,double noon,string folder)
        {
            var sample = new System.Text.StringBuilder();
            double night = (DateTime.Today.AddHours(23).AddMinutes(29).ToUniversalTime()-Life.Epoch).TotalSeconds;
            double dawn = (DateTime.Today.AddDays(1).AddHours(7).AddMinutes(30).ToUniversalTime()-Life.Epoch).TotalSeconds;
            var l = new Life(new Memory(),art,night,9001);
            l.Tick(night+61,false);
            Check(l.Night && (l.Pose=="doze"||l.M.Sleeping), "bedtime either nod or sleep");
            l.Tick(night+66,false);
            Check(l.M.Sleeping||l.Pose=="stretch","yawn before bed");
            l.Tick(night+71,false);
            Check(l.M.Sleeping && l.M.SleepKind=="night" && l.Pose=="pillow","go to bed");
            l.Tick(night+1500,false);
            Check(l.M.Sleeping && l.Night,"midnight");
            var restored=new Life(l.M,art,dawn+1,52);
            Check(!restored.M.Sleeping && !restored.Night, "restored after dawn");
            l=new Life(new Memory(),art,night,81);
            l.Tick(night+65,false);l.Tick(night+70,false);l.Tick(night+76,false);
            l.Tick(dawn,false);
            Check(!l.M.Sleeping && l.M.Rest>=85,"alarm-free dawn");
            l=new Life(new Memory{DailyRhythm=false},art,night,69);
            l.Tick(night+71,false);
            Check(!l.M.Sleeping && l.Pose!="stretch","bedtime off");
            l=new Life(new Memory{BedMinute=30,RiseMinute=540},art,night,33);
            Check(!l.Night,"after-midnight bedtime not active at 23:29");
            l.Tick(night+3900,false);Check(l.Night,"after-midnight bedtime");
            l=new Life(new Memory(),art,night,13);
            l.BeginWork(25);l.Tick(night+90,false);
            Check(!l.M.Sleeping && l.Busy,"night work");
            l.Pause();l.Tick(night+2700,false);Check(l.M.Paused&&!l.M.Sleeping,"paused work protected");
            l=new Life(new Memory(),art,noon,42);
            l.Do("dream");l.Tick(noon+5,false);l.Tick(noon+10,false);
            Check(l.M.Sleeping && l.M.SleepKind=="demo","demo sleep");
            l.Tick(noon+23,false);Check(!l.M.Sleeping,"demo returns");
            l=new Life(new Memory(),art,noon,41);
            l.Tick(noon+3601,false);l.Tick(noon+3606,false);l.Tick(noon+3611,false);
            Check(l.M.Sleeping && l.M.SleepKind=="nap" && l.Pose=="sleep","midday nap");
            l.Tick(noon+4092,false);Check(!l.M.Sleeping,"end nap");
            l.Tick(noon+4400,false);l.Tick(noon+4410,false);l.Tick(noon+4420,false);
            Check(!l.M.Sleeping, "no double nap");
            l=new Life(new Memory{Rest=5},art,noon,109);l.Tick(noon+200,false);l.Tick(noon+205,false);l.Tick(noon+210,false);
            Check(l.M.Sleeping,"tired nap");
            l=new Life(new Memory(),art,night,512);
            l.Do("sleep");l.Tick(night+204,false);
            Check(l.Pose=="sleep" && l.BedPose==l.Pose,"hold original bedding across clock change");
            l=new Life(new Memory{DailyRhythm=false,BedStyle=2},art,night+70,518);
            l.Do("sleep");l.Tick(night+204,false);
            int prior=l.FrameIndex(l.Now);
            l.BeginCarry(night+204);
            Check(l.SleepyCarry, "asleep when picked up");
            string name;
            Check(l.CarryFrame(l.Now,out name)==prior && name=="pillow","do not pop upright on grab");
            for(int i=0;i<250;i++){
                int frame=l.CarryFrame(night+204+i/24.0,out name);
                Check(frame>=0 && frame<art.Clips[name].Offsets.Length,"valid sleepy carry frame");
            }
            l.Tick(night+212,true);l.ReleaseCarry();
            Check(!l.M.Sleeping && !l.SleepyCarry && l.Pose=="droop" && l.After=="rub","sleepy release");
            l.Tick(night+220,false);
            Check(l.Pose==l.First("rub","doze"),"rub eyes after carry");
            l.Tick(night+245,false);Check(!l.M.Sleeping,"awake grace");
            l=new Life(new Memory(),art,night,11);
            l.Do("sleep");l.Tick(night+700,false);l.Tap(false);
            Check(l.DeepSleep,"no left-click at night");
            l.Do("wake");
            Check(!l.M.Sleeping&&l.M.KeptAwakeUntil>l.Now,"explicit wake");
            l.M.StandAt=0;
            l.Tick(night+1300,false);Check(!l.M.Sleeping,"clock respects deliberate wake");
            l=new Life(new Memory(),art,noon,40);
            l.Tap(true,false,true);Check(l.Pose=="tangerine","touch fruit");
            l.Tick(noon+.2,false);l.Tap(true,false,true);l.Tap(true,false,true);
            Check(l.Pose=="tangerine","fruit does not restart");
            l.Tick(noon+4,false);Check(l.Pose!="tangerine" && l.Pose!="grin","one queued reply and fruit cooldown");
            l=new Life(new Memory(),art,noon,40);
            l.Tap(true);string first=l.Pose;
            l.Tick(noon+.25,false);l.Tap(true);l.Tap(false);
            Check(l.Pose==first,"fast taps do not cut ongoing movie");
            l=new Life(new Memory(),art,noon,810);
            l.Tap(false,true);Check(l.Pose=="arms","long hold still hugs");
            foreach(bool head in new[]{true,false}){
                var counts=new System.Collections.Generic.Dictionary<string,int>();
                l=new Life(new Memory(),art,noon,678);
                string previous="";
                for(int i=0;i<300;i++){
                    l.Now=noon+i*7;l.Cancel();l.Tap(head);
                    Check(l.Pose!=previous && l.Pose!="grin","no repeated response / old grin");
                    previous=l.Pose;
                    if(!counts.ContainsKey(l.Pose))counts[l.Pose]=0;
                    counts[l.Pose]++;
                }
                Check(counts.Count>=7,"varied replies");
                Check(counts.ContainsKey("beam") && counts.ContainsKey("bashful") && counts.ContainsKey("heart"),"three different smiles");
                Check(!counts.ContainsKey("grin") && !counts.ContainsKey("soft"),"old smiles only on request");
                Check(head?counts.ContainsKey("tangerine") && counts.ContainsKey("listen"):counts.ContainsKey("belly"),"location matters");
                sample.AppendLine((head?"head":"body")+" "+String.Join(", ",counts.Select(k=>k.Key+"="+k.Value)));
            }
            File.WriteAllText(Path.Combine(folder,"reactions.txt"),sample.ToString());
        }
        static void VerifyNightRules(Art art,string folder)
        {
            double t=(DateTime.Today.AddHours(1.5).ToUniversalTime()-Life.Epoch).TotalSeconds;
            int carried=0,standing=0,full=0;
            var nightClips=new System.Collections.Generic.HashSet<string>(new[]{"pillow","sleep","doze","droop","stretch","snooze","slump","rub"});
            for(int i=1;i<=160;i++){
                var m=new Memory{Rest=88,Food=10,Mood=27,RestAfter=t+180,KeptAwakeUntil=t+900,DailyRhythm=true,
                    Attention=99,BedStyle=i%3,Quiet=i%7==0,RecentPlay="offer",CheckForUpdates=false};
                var l=new Life(m,art,t,i);
                Check(l.DeepSleep&&m.SleepKind=="night"&&m.KeptAwakeUntil==0,"a past tap cannot grant night wake");
                string initial=l.Pose;
                for(int k=0;k<=48;k++){
                    l.Tick(t+k*.25,false);
                    l.Tap(k%2==0,k%3==0,k%5==0);
                    if(k%2==1)l.SetAway(k*30,true);
                    Check(l.DeepSleep && l.Pose==initial && l.Offer=="" && l.Speech=="","sleep through all touches");
                }
                l.BeginCarry(t+12);
                Check(l.CarryingAsleep,"no exceptions when moved");
                double duration=i%2==0?.15:5.5;
                for(double q=0;q<duration;q+=.1){
                    string id;
                    int f=l.CarryFrame(t+12+q,out id);
                    Check(id==initial && f==l.FrameIndex(t+12+q),"breathing while dragged");
                }
                double up=t+12+duration;
                l.Tick(up,true);l.ReleaseCarry();
                if(m.Sleeping && !l.CarryingAsleep && l.Pose==initial)carried++;
                foreach(string action in new[]{"feed","go","event","play/grin","nap","break","stop","pause","dream"})l.Do(action);
                l.BeginWork(5);l.StartBreak(5);
                Check(l.DeepSleep&&l.Pose==initial&&m.KeptAwakeUntil==0&&l.After=="","no backdoor wake");
                l.Do("wake");
                Check(!m.Sleeping&&m.KeptAwakeUntil==up+900&&l.After=="rub","context menu wakes");
                bool willDoze=m.StandAt>0;
                bool wasStanding=false;
                for(int k=1;k<=905;k++){
                    l.Tick(up+k,false);
                    if(k==20)l=new Life(m,art,l.Now,4000+i);
                    if(k==30)l.SetAway(220,true);
                    if(l.StandingAsleep && !wasStanding){
                        Check(willDoze&&k>=45&&k<=115&&l.Pose=="droop","timed standing sleep");
                        wasStanding=true;standing++;
                        var restored=new Life(m,art,l.Now+.1,5000+i);
                        Check(restored.StandingAsleep && restored.Pose=="droop","restore upright");
                        l.Tap(true,true);l.Tap(false);l.BeginCarry(l.Now);
                        string id;l.CarryFrame(l.Now+.1,out id);l.ReleaseCarry();
                        Check(id=="droop" && l.StandingAsleep,"moving a standing sleeper");
                    }
                    if(!willDoze&&k<900&&l.M.Sleeping)throw new Exception("awake time shortened");
                    if(!nightClips.Contains(l.Pose)||l.Offer!="")throw new Exception("lively night move: "+l.Pose);
                }
                Check(willDoze==wasStanding&&m.Sleeping&&m.SleepKind=="night"&&l.Pose==initial,"return to bed");
                if(!willDoze)full++;
            }
            Check(carried==160 && standing>=35 && standing<=125 && standing+full==160,"variation only after deliberate waking");
            var stand=new Memory{Sleeping=true,SleepKind="standing",SleepEnd=t+50};
            var s=new Life(stand,art,t,70);
            s.Do("wake");Check(!stand.Sleeping&&s.After=="rub","explicit wake from standing sleep");
            var sleeper=new Life(new Memory(),art,t,471);
            sleeper.M.DailyRhythm=false;sleeper.RhythmChanged();
            Check(!sleeper.M.Sleeping&&!sleeper.NightOffDuty,"disabled schedule releases night sleep");
            var late=new Life(new Memory{BedMinute=120,RiseMinute=570},art,t,98);
            Check(!late.DeepSleep,"custom bedtime, still daylight rules");
            late.Tick(t+1800,false);Check(late.DeepSleep,"02:00 exact boundary");
            late.Tick(t+28800,false);Check(!late.DeepSleep&&!late.M.Sleeping,"09:30 exact boundary");
            var napping=new Life(new Memory{Sleeping=true,SleepKind="nap",SleepEnd=t+1},art,t,67);
            napping.Tick(t+20,false);Check(napping.DeepSleep,"nap cannot auto-wake in deep sleep");
            File.WriteAllText(Path.Combine(folder,"night.txt"),"01:30, 160 seeds: undisturbed on move "+carried+", after wake: standing "+standing+", full visit "+full);
        }
    }
}
