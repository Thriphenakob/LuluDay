using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Web.Script.Serialization;

namespace LuluLife
{
    public static partial class Test
    {
        public static string SampleRelease(string tag,bool prerelease,string filename)
        {
            return new JavaScriptSerializer().Serialize(new {
                tag_name=tag,draft=false,prerelease=prerelease,
                assets=new[]{new {name=filename,state="uploaded",size=140000000,
                browser_download_url=Distribution.Repo+"/releases/download/"+tag+"/"+filename}}
            });
        }
        static void VerifyDaily(Art art,double t,string path)
        {
            var start=n;
            string current="v"+Distribution.Current;
            string next=Distribution.ParseRelease(SampleRelease("v1.6.2",false,"LuluDay.exe"));
            Check(Distribution.Newer(next,false)&&Distribution.Newer(next,true),"recognise new release");
            Check(!Distribution.Newer("v1.5.0",true)&&!Distribution.Newer("v1.6.0",false)&&!Distribution.Newer(current,false),"no stale or same-version prompt");
            Check(System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.ToString(3)==Distribution.Current.ToString() ||
                  System.Reflection.Assembly.GetExecutingAssembly().GetName().Name=="Bench","file and update versions agree");
            Check(!Distribution.Newer("v1.1.0",true)&&!Distribution.Newer("v1.5.0",false)&&Distribution.Newer(current,true),"version rules");
            Check(Distribution.Newer("v1.10.0",false)&&Distribution.Newer("v2.0.0",false),"compare numerically");
            Check(Distribution.ParseRelease(SampleRelease("v1.5.0",false,"LuluDay-macOS-arm64.zip"))=="","ignore other platform");
            foreach(string invalid in new[]{"v1.2.0-test","v2.0","v1.3.0/../unknown","v3.0.0?x=2","x","v-1.2.0"}){
                Check(Distribution.ParseTag(invalid)==null,"bad tag");
                Check(Distribution.Page(invalid)==Distribution.Repo+"/releases","fixed browser destination");
            }
            foreach(string payload in new[]{SampleRelease("v3.0.0",true,"LuluDay.exe"),SampleRelease("v3.0.0",false,"LuluDay.exe").Replace("github.com","elsewhere.invalid"),SampleRelease("v2.0.0",false,"LuluDay.exe").Replace("\"draft\":false","\"draft\":true"),"{}","invalid"}){
                bool rejected=false;
                try{Distribution.ParseRelease(payload);}catch(Exception){rejected=true;}
                Check(rejected,"unsafe or incomplete release rejected");
            }
            Func<Life> fresh=()=>new Life(new Memory(),art,t,99);
            var l=fresh();
            Check(l.DueForCheck,"first check due");
            l.M.LastCheck=t;l.Now=t+80000;Check(!l.DueForCheck,"daily check throttled");
            l.Now=t+86400;Check(l.DueForCheck,"next day check");
            l.M.CheckForUpdates=false;Check(!l.DueForCheck,"disable update checks");
            l.GotRelease(next);Check(!l.NotifyUpgrade(),"suppress when disabled");
            l.M.CheckForUpdates=true;l.M.Quiet=true;Check(!l.NotifyUpgrade(),"quiet update");
            l.M.Quiet=false;l.BeginWork(5);Check(!l.NotifyUpgrade(),"no update interruption");
            l.StopWork(false);l.Do("sleep");Check(!l.NotifyUpgrade(),"no sleep interruption");
            l.Wake();l.Cancel();Check(l.NotifyUpgrade()&&l.Offer=="update","offer stable update");
            l.Tap(false);Check(l.OpenUpdates&&!l.NotifyUpgrade(),"open update panel and no nag");
            l.Defer(false);l.Now+=3600;Check(!l.NotifyUpgrade(),"remind later");
            l.Now+=86400;Check(l.NotifyUpgrade(),"remind tomorrow");l.Defer(true);
            l.Now+=2*86400;Check(!l.NotifyUpgrade(),"skip persists");
            l.GotRelease("v1.6.3");Check(l.NotifyUpgrade(),"notify after skipped tag");

            string root=Path.Combine(path,"simulated-profiles");
            string file=Path.Combine(root,"LuluLife","companion.json"),preview=Path.Combine(root,"LuluLife-15-Preview","companion.json");
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            string old="{\"Nick\":\"阿青\",\"Notes\":[{\"Id\":1,\"Name\":\"整理一页\",\"Done\":false}],\"Diary\":[\"上次一起工作\"],\"Flowers\":4,\"Friends\":27,\"ActiveMemo\":1}";
            File.WriteAllText(file,old);
            var migrated=Store.Read(Store.Candidates(preview,root,true));
            Check(migrated.Nick=="阿青"&&migrated.Flowers==4&&migrated.Friends==27&&migrated.Notes.Count==1&&migrated.Diary.Count==1,"read legacy");
            Check(migrated.DailyLife&&migrated.CheckForUpdates&&migrated.Voice==3&&migrated.BedMinute==1410,"defaults for old saves");
            migrated.Nick="小禾";Store.Save(preview,migrated);
            Check(File.ReadAllText(file)==old&&Store.Read(Store.Candidates(preview,root,true)).Nick=="小禾","independent preview");
            Check(Store.Read(Store.Candidates(file,root,false)).Nick=="阿青","stable save takes priority");
            string trial=Path.Combine(root,"LuluLife-15-DragFixPreview","companion.json");
            Store.Save(trial,new Memory{Nick="试穿",Outfit=5});
            File.SetLastWriteTimeUtc(trial,DateTime.UtcNow.AddSeconds(20));
            Check(Store.Read(Store.Candidates(file,root,false)).Nick=="阿青","newer interactive trial does not replace stable profile");
            Check(Store.Read(Store.Candidates(Path.Combine(root,"fresh-save.json"),root,false)).Outfit==5,"first install can inherit trial");
            string manual=Path.Combine(root,"LuluLife-16-GuidePreview","companion.json");
            Store.Save(manual,new Memory{Nick="教程",Outfit=3});
            File.SetLastWriteTimeUtc(manual,DateTime.UtcNow.AddSeconds(35));
            Check(Store.Read(Store.Candidates(file,root,false)).Nick=="阿青","preserve prior official progress over newer guide preview");
            Check(Store.Read(Store.Candidates(Path.Combine(root,"fresh-save.json"),root,false)).Nick=="教程","first install may read guide preview");
            string night=Path.Combine(root,"LuluLife-NightPreview","companion.json");
            Store.Save(night,new Memory{Nick="最新"});File.SetLastWriteTimeUtc(night,DateTime.UtcNow.AddMinutes(1));
            Check(Store.Read(Store.Candidates(Path.Combine(root,"fresh-copy.json"),root,true)).Nick=="最新","most recent profile");
            Check(Store.Read(Store.Candidates(preview,root,true)).Nick=="小禾","do not reimport");

            l=fresh();l.BeginWork(90);
            l.Tick(t+34*60,false);Check(l.M.Strain>=43&&l.M.Rest<=60,"long session tires");
            l.Tick(t+59*60,false);Check(l.M.Strain>=68&&l.Feeling=="忙得有点烦","irritable");
            double before=l.M.Strain,rest=l.M.Rest;
            l.StartBreak(10);l.Tick(t+68*60,false);
            Check(l.M.Strain<before-40&&l.M.Rest>rest+15,"rest helps");
            l=fresh();l.BeginWork(45);l.Pause();l.Tick(t+5400,false);Check(l.M.Strain==0,"paused work never builds tension");
            l=fresh();l.M.Food=63;
            for(int k=1;k<3700;k+=2){l.Now=t+k;l.ObserveDesk(1);l.Tick(l.Now,false);}
            Check(l.M.Strain>=50,"active desktop also tires");
            l.M.Strain=84;l.Comfort(true);Check(l.M.Strain<72&&l.Feeling!="忙得有点烦","hug calms");
            l=fresh();l.M.Food=15;l.M.Strain=75;l.M.Mood=45;l.Eat("ice");
            Check(l.M.Food<31&&l.M.Strain<65&&l.M.Mood>=65&&l.M.LastIce==t,"favourite is not a meal");
            double filled=l.M.Food;l.Now+=30;l.Eat("ice");Check(l.M.Food==filled,"no ice spam");
            l.Now+=1;l.Eat("rice");Check(l.M.Food>75&&l.M.LastMeal==l.Now,"actual meal");
            l.Now+=45;l.M.Food=99;l.Eat("noodle");Check(l.M.Food==99&&l.Pose=="puzzled","full");
            l=fresh();l.M.Food=16;l.Tick(t+70,false);Check(l.Offer=="food","asks for food");l.Tap(false);Check(l.OpenFood,"click opens menu");
            l=fresh();l.M.Food=40;l.Eat("melon");
            l.Tick(t+10,false);l.Tick(t+460,false);Check(l.Pose=="tea"&&l.M.FollowKind=="","shares tea");
            l=fresh();l.Do("play/daisy");l.Tick(t+2.45,false);
            Check(l.Offer=="scene"&&l.ReactionHold,"daisy holds at sniff");
            l.Tap(true);l.Tick(t+4.8,false);
            Check(l.Pose=="pout"&&l.Feeling=="有一点委屈","petals and pout");
            l.Tap(true,true);Check(l.Pose=="arms"&&l.M.PoutUntil==0,"hug restores");
            l=fresh();l.Launch("daisy");l.Tick(t+2.45,false);l.Tick(t+9.1,false);
            int first=l.FrameIndex(l.Now);
            Check(first==art.Clips["daisy"].At&&l.FrameIndex(l.Now+.6)<first&&!l.ReactionHold,"quietly put flower away");
            l.Tick(t+12,false);Check(l.Pose!="pout"&&l.M.PoutUntil==0,"no sneeze without tap");
            l=fresh();l.M.Food=26;l.M.Voice=0;l.Tick(t+70,false);Check(l.Pose=="rumble"&&l.Offer==""&&l.SpeechEnd<l.Now,"hunger without speech");
            l.Tick(t+980,false);Check(l.M.Food>60&&l.M.MealWait==0&&(l.Pose=="rice"||l.Pose=="noodle"),"self meal");
            l=fresh();l.M.Food=20;l.M.AutoMeal=false;l.Tick(t+70,false);l.Tick(t+980,false);Check(l.M.Food<25 && l.M.MealWait==0,"manual feeding only");
            l=fresh();l.M.Food=22;l.M.Voice=0;l.Tick(t+70,false);l.Do("eat/rice");double fed=l.M.Food;
            l.Tick(t+980,false);Check(l.M.Food<=fed && l.M.MealWait==0,"manual meal takes priority");
            l=fresh();l.M.PowerNaps=false;
            for(int i=0;i<5200;i+=2){l.ObserveDesk(2);l.Tick(t+i,false);}
            Check(l.M.Strain<60,"takes a breather independently");
            l=fresh();l.M.Quiet=true;Check(!l.Chat("think"),"quiet mute");
            l.M.Quiet=false;l.BeginWork(5);Check(!l.Chat("think"),"focus mute");
            for(int preset=0;preset<4;preset++){
                l=fresh();l.Preset(preset);l.M.DeskBreak=false;l.M.PowerNaps=false;l.M.DailyRhythm=false;
                var seen=new HashSet<string>();
                for(int i=0;i<120;i++){
                    l.Now=t+i*87;l.DailyIdle();seen.Add(l.Pose);
                    Check(art.Clips.ContainsKey(l.Pose)&&l.M.Motions.Distinct().Count()==l.M.Motions.Count,"weighted choices avoid last five");
                    Check(l.M.ChatTimes.Count(x=>x>l.Now-3600)<=l.M.Voice,"hourly chat cap");
                }
                Check(seen.Count>=12,"more than twelve idle actions");
            }
            l=fresh();l.M.Voice=0;
            for(int i=0;i<120;i++){l.Now=t+100+i*61;l.Surprise(false);Check(l.Offer==""&&l.Scene==""&&l.SpeechEnd<=l.Now,"muted events");}
            var all=Phrases.Lines.Values.SelectMany(a=>a).ToArray();
            Check(all.Distinct().Count()>=300 && all.All(s=>s.Length<50),"useful phrase count and length");
            l=fresh();
            foreach(string key in Phrases.Lines.Keys){
                var lines=new HashSet<string>();
                for(int j=0;j<Phrases.Lines[key].Length;j++)Check(lines.Add(l.Line(key)),"no repeated line in "+key);
            }
            File.WriteAllText(Path.Combine(path,"daily.txt"),"PASS "+(n-start)+" daily checks; "+Phrases.Lines.Count+" topics, "+all.Distinct().Count()+" distinct lines.");
        }
    }
}
