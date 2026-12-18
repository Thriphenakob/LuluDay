using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;

namespace LuluLife {
    public static partial class Test {
        static void VerifyMoments(Art art,double t,string folder){
            int before=n;
            foreach(var p in Life.Moments){
                string id=p.Key;
                var c=art.Clips[id];
                Check(c.At>2 && c.At+2<c.Offsets.Length && art.Clips.ContainsKey(p.Value.End),"branch data "+id);
                var life=new Life(new Memory(),art,t,160);
                life.Do("play/"+id);
                double cue=t+(c.At+.3)/24;
                life.Tick(cue,false);
                Check(life.Offer=="scene" && life.ReactionHold && life.Scene==id,"waiting for "+id);
                life.Tap(false);
                Check(!life.ReactionHold && life.M.Shared.SequenceEqual(new[]{id}) &&
                    life.After==p.Value.End && life.M.Diary[0].Contains(p.Value.Note),"answer "+id);
                life.Tick(cue+4.5,false);
                Check(life.Pose==p.Value.End,"follow-through "+id);
                var dest=Path.Combine(folder,"stories",id+".json");
                Store.Save(dest,life.M);
                life=new Life(Store.Load(dest),art,cue+5,108);
                Check(life.M.Shared.Contains(id),"album survives restart "+id);
                life.Launch(id);life.Tick(cue+5+c.At/24.0+.1,false);life.Tap(false);
                Check(life.M.Shared.Count==1,"do not duplicate "+id);
                life=new Life(new Memory(),art,t,947);
                life.Launch(id);
                life.Tick(cue,false);life.Tick(cue+6.6,false);
                Check(life.M.Shared.Count==0 && !life.ReactionHold && life.Offer=="" && life.M.ReturnTo=="","missed "+id);
                life.Tick(cue+12,false);
                Check(life.After=="" && life.M.Shared.Count==0,"no follow after timeout "+id);
            }
            var a=new Life(new Memory{Food=85,LastMeal=t},art,t,376);
            a.Launch("boat");a.Tick(t+2.1,false);a.Tap(false);
            double due=a.M.ReturnAt;
            Check(a.M.ReturnTo=="boat" && due>=t+300 && due<=t+725,"later");
            a.Tick(t+4.7,false);Check(a.Pose=="wave","finish the paper boat before fast-forwarding");
            a.Tick(due+1,false);
            Check(a.Pose=="glance" && a.M.ReturnTo=="" && Phrases.Lines["boatLater"].Contains(a.Speech),"remember boat "+a.Pose+" "+a.M.ReturnTo+" "+a.Speech);
            a=new Life(new Memory{Food=24},art,t,376);
            a.Launch("boat");a.Tick(t+2.1,false);a.Tap(false);a.Tick(t+4.7,false);
            due=a.M.ReturnAt;a.Tick(due+1,false);
            Check(a.Offer=="food" && a.M.ReturnTo=="boat","mealtime before recall");
            a.Do("eat/rice");a.Tick(due+7,false);
            a.Tick(due+1005,false);
            Check(a.M.ReturnTo=="","discard stale memory");
            a=new Life(new Memory{Food=24,Voice=6},art,t,376);
            a.Launch("boat");a.Tick(t+2.1,false);a.Tap(false);a.Tick(t+4.7,false);
            due=a.M.ReturnAt;a.Tick(due+1,false);a.Do("eat/rice");a.Tick(due+7,false);
            a.Tick(due+50,false);Check(a.M.ReturnTo=="boat","wait for chat cooldown");
            a.Tick(due+510,false);
            Check(a.M.ReturnTo=="" && a.Pose=="glance","recall after meal");
            var offers=new HashSet<string>();
            var seen=new HashSet<string>();
            for(int i=0;i<1300;i++){
                var l=new Life(new Memory{DailyRhythm=false,Strain=i%2==1?50:0,Food=90,LastMeal=t},art,t,1081+i);
                l.Surprise(false);if(Life.Moments.ContainsKey(l.Scene))offers.Add(l.Scene);
                l.M.Invitations=false;l.M.LastTalk=0;l.Surprise(false);
                Check(!Life.Moments.ContainsKey(l.Scene),"disable spontaneous invitations");
                seen.Add(l.DailyChoice());
            }
            Check(offers.Count==Life.Moments.Count,"all invitations reachable");
            Check(seen.Count(Life.FreshClip)>=12,"enough new idles");
            foreach(string key in Life.FoodIDs){
                var l=new Life(new Memory{Food=20},art,t,2);
                l.Do("play/"+key);Check(l.M.Food==20,"preview only "+key);
                l.Do("eat/"+key);Check(l.M.Food>20 && l.M.LastFood==key,"food "+key);
            }
            string src=Path.Combine(folder,"legacy","LuluLife-14-Preview","companion.json");
            string dst=Path.Combine(folder,"legacy","LuluLife-15-Preview","companion.json");
            Store.Save(src,new Memory{Nick="团子",Friends=34,Flowers=7,DailyRhythm=true,BedMinute=1400});
            string unchanged=File.ReadAllText(src);
            var m=Store.Read(Store.Candidates(dst,Path.Combine(folder,"legacy"),true));
            Check(m.Nick=="团子"&&m.Friends==34&&m.Flowers==7&&m.BedMinute==1400,"import 1.4");
            m.Nick="小橘";Store.Save(dst,m);
            Check(File.ReadAllText(src)==unchanged && Store.Load(dst).Nick=="小橘","independent 1.5 profile");
            File.WriteAllText(Path.Combine(folder,"moments.txt"),"PASS "+(n-before)+" checks. Automatic invitations "+offers.Count+", unique new idle actions sampled "+seen.Count(Life.FreshClip)+"; food "+Life.FoodIDs.Length);
        }
    }
}
