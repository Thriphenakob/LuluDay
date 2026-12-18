using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;

namespace LuluLife {
    public static partial class Test {
        static void VerifyOwn(Art art,double t,string folder){
            double start=(DateTime.Today.AddHours(10).ToUniversalTime()-Life.Epoch).TotalSeconds;
            int before=n;
            Func<Life> fresh=()=>new Life(new Memory{Food=64,Rest=89,LastMeal=start-901},art,start,278);
            Action<Life> finish=l=>l.Tick(l.Until+.01,false);
            var a=fresh();
            a.StartEpisode("cone",false);
            Check(a.Pose=="glance" && a.M.Cones==1,"checks surroundings first");
            finish(a); Check(a.Pose=="stash" && a.Part==2,"checks if watched");
            finish(a); Check((a.Pose=="lick" || a.Pose=="nibble") && a.Part==3,"sneaks a taste");
            finish(a); Check(a.Episode=="" && a.M.LastIce==a.Now && a.M.Food>=71.5,"secret taste");
            Check(a.M.HandFed.Count==0 && a.M.Shared.Count==0,"own snack never treated as a gift");
            for(int i=0;i<2;i++){
                a=fresh();a.StartEpisode("cone",false);if(i==1)finish(a);
                a.Tick(a.Now+1.15,false);a.Tap(false);a.Tap(true);
                finish(a);
                Check(a.Pose==(i==0?"guilty":"bash") && a.M.LastIce==0 && a.M.Food<=64,"caught "+i);
                if(i==0)finish(a);
                Check(a.Pose=="bash" && a.Episode=="","caught, then shy");
            }
            a=fresh();a.StartEpisode("cone",false);finish(a);finish(a);a.Tick(a.Now+2.1,false);a.Tap(true);
            finish(a);Check(a.Pose=="fold" && a.M.LastIce==a.Now && a.M.Food>66 && a.M.Food<68,"caught mid-lick");
            a=fresh();a.Do("trycone");finish(a);finish(a);finish(a);
            Check(a.M.Cones==0 && a.M.LastIce==0 && a.M.Food<=64,"demo is not a snack");
            a=fresh();a.M.Strain=56;
            a.StartEpisode("sulk",false);finish(a);finish(a);
            Check(a.Pose=="peep" && a.Episode=="sulk","watches for attention");
            a.Tick(a.Now+2.25,false);
            int peekFrame=a.FrameIndex(a.Now);
            a.Tap(true);a.Tap(true);
            Check(a.Pose=="peep" && a.FrameIndex(a.Now)==peekFrame && a.FrameIndex(a.Until-.005)>=art.Clips["peep"].Offsets.Length-2,"touch preserves the pose and finishes turn");
            finish(a);Check(a.Pose=="arms" && a.M.Strain<44 && a.After=="heart","comforted on peek");
            a=fresh();a.StartEpisode("sulk",false);finish(a);finish(a);finish(a);finish(a);
            Check(a.Pose=="phew" && a.After=="calm" && a.M.LastComfort==0,"settles without a tap");
            a=fresh();a.Launch("grump");a.Tick(start+2.1,false);a.Tick(start+9,false);finish(a);finish(a);
            Check(a.Episode=="sulk" && a.Pose=="peep","unanswered sulk continues");
            a=fresh();a.StartEpisode("toys",false);a.Tick(start+2,true);Check(a.Part==1,"paused");finish(a);
            Check(a.Part==2 && a.Offer=="" && a.Scene=="","no invitation needed");
            finish(a);finish(a);Check(a.Episode=="" && a.M.LastPlayTime==a.Now,"plays to completion");
            a=fresh();a.StartEpisode("cone",false);a.BeginWork(5);a.Tick(start+32,false);
            Check(a.Busy && a.Episode=="" && a.M.LastIce==0,"work cancels snack");
            a=fresh();a.StartEpisode("cone",false);a.BeginCarry(start+1);a.ReleaseCarry();a.Tick(start+12,false);
            Check(a.Episode=="" && a.M.LastIce==0,"drag cancels snack");
            a=fresh();a.StartEpisode("sulk",false);a.SetAway(300,true);
            Check(a.Away && a.Episode=="","away interrupts mood");
            a=fresh();a.M.Quiet=true;a.StartEpisode("toys",false);Check(a.Episode=="","quiet");
            a=fresh();a.StartEpisode("toys",false);a.Tick(start+150,false);
            Check(a.Part<2,"skip expired toy after suspend");
            foreach(int mode in new[]{0,1,2,3}){
                var m=new Memory{Voice=0,Invitations=false,DailyRhythm=false,PowerNaps=false,Food=80,
                    SelfPlay=mode!=0,AutoMeal=mode!=1,SweetTooth=mode!=2,Quiet=mode==3};
                a=new Life(m,art,start,320);
                bool played=false;
                for(int i=1;i<=2100;i++){
                    a.Tick(start+i,false);
                    if(a.Episode=="toys")played=true;
                }
                Check(played==(mode==1||mode==2),"self play switch "+mode);
                Check((m.Cones>0)==(mode==0),"independent dessert switch "+mode);
            }
            var bed=new Life(new Memory(),art,start+14*3600+5,99);
            foreach(var action in new[]{"trycone","trysulk","trytoys"})bed.Do(action);
            Check(bed.DeepSleep && bed.Episode=="","night wins");
            a=fresh();
            for(int day=0;day<3;day++){
                a=new Life(a.M,art,start+day*86400,161);a.M.Food=35;a.Do("eat/apple");a.Tap(true);a.Tap(true);
                Check(a.M.VisitsBySlot.Count==day+1,"count daily slot once");
            }
            Check(a.FamiliarSlot==3 && a.FamiliarFood=="apple","recognises regular visits and snacks");
            string path=Path.Combine(folder,"habits","test.json");Store.Save(path,a.M);
            a=new Life(Store.Load(path),art,start+3*86400,888);Check(a.FamiliarSlot==3 && a.FamiliarFood=="apple","preferences saved");
            a.M.LearnHabits=false;a.M.Food=20;a.Eat("rice");a.Tap(false);
            Check(a.M.HandFed.Count==3 && a.M.VisitsBySlot.Count==3,"disabled memory");
            a=new Life(a.M,art,start+21*86400,777);Check(a.FamiliarSlot<0 && a.M.VisitsBySlot.Count==0,"expired time slots");
            a.ForgetHabits();Check(a.FamiliarFood=="" && a.M.HandFed.Count==0,"forget");

            var seen=new HashSet<string>();
            int snacks=0,sulks=0,play=0,meal=0,washed=0,brush=0;
            for(int seed=0;seed<8;seed++){
                var m=new Memory{Voice=0,Invitations=false};
                double dawn=start-9000;
                a=new Life(m,art,dawn,830+seed);
                string prev="",last="";
                for(int i=1;i<=57660;i++){
                    a.Tick(dawn+i,false);
                    if(i%2==0){a.ObserveDesk(1);a.SetAway(1,true);}
                    if(prev!=a.Episode){
                        if(a.Episode=="toys")play++;
                        if(a.Episode=="sulk")sulks++;
                        if(a.Episode=="cone")snacks++;
                        prev=a.Episode;
                    }
                    if(a.Pose!=last){
                        if(a.Pose=="towel")washed++;
                        if(a.Pose=="brushteeth")brush++;
                        if(a.Pose=="rice"||a.Pose=="noodle")meal++;
                        last=a.Pose;
                    }
                    if(a.Episode=="toys" && a.Part==2)seen.Add(a.Pose);
                    if(a.Episode!="" && (a.Offer!=""||a.SpeechEnd>a.Now))throw new Exception("unexpected request during independent play");
                }
                Check(m.Cones<=2 && m.Cones>0 && m.FruitBreaks<=1,"treat quota");
                Check(m.HandFed.Count==0 && m.VisitsBySlot.Count==0 && m.Shared.Count==0,"no imagined interactions");
                Check(a.DeepSleep,"bedtime after hands-off day");
            }
            Check(snacks>0 && play>=8 && sulks>=8 && meal>=8 && seen.Count>=6,"independent days");
            File.WriteAllText(Path.Combine(folder,"independent.txt"),"PASS "+(n-before)+" checks, 8 days with zero taps and voices off: cones="+snacks+", moods="+sulks+", play="+play+", distinct toys="+seen.Count+", meals="+meal+", morning="+washed+", evening="+brush);
        }
    }
}
