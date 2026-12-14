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
                if(name.StartsWith("own-")){
                    OwnScene(directory,art,name);continue;
                }
                if(name.StartsWith("share-")||name.StartsWith("skip-")){
                    Encounter(directory,art,name);
                    continue;
                }
                if(name=="flowers" || name=="flowerpause" || name=="lunch" || name=="overtime" || name=="treat")
                {
                    DailyScene(directory,art,name);
                    continue;
                }
                if (name=="bedtime" || name=="sleepcarry" || name=="daynap" || name=="evening")
                {
                    Scene(directory,art,name);
                    continue;
                }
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

        static void OwnScene(string directory,Art art,string name){
            string kind=name.Split('-')[1];
            bool reply=name.EndsWith("-tap");
            double t=(DateTime.Today.AddHours(10).ToUniversalTime()-Life.Epoch).TotalSeconds;
            int seed=1;
            Life l;
            do{
                l=new Life(new Memory{Food=60,Voice=0,Rest=49},art,t,seed++);
                l.StartEpisode(kind,false);
            }while(kind=="toys" && l.M.LastToy!="blocks" && seed<100);
            using(var outFile=File.Create(Path.Combine(directory,name+".raw")))
            using(var log=new StreamWriter(Path.Combine(directory,name+".txt"))){
                string old="";bool did=false;
                for(int i=0;i<800;i++){
                    double time=t+i/24.0;
                    l.Tick(time,false);
                    if(reply && !did && ((kind=="cone" && l.Part==2 && time-l.Since>=1.6) ||
                            (kind=="sulk" && l.Part==3 && time-l.Since>=2.4))){
                        log.WriteLine(i+" tap");
                        l.Tap(true);did=true;
                    }
                    if(old!=l.Pose){old=l.Pose;log.WriteLine(i+" "+old);}
                    art.Frame(l,time,false);outFile.Write(art.Pixels(),0,art.Pixels().Length);
                    if(l.Episode=="" && l.After=="" && time+1/24.0>=l.Until-.0001)break;
                }
                if(reply!=did)throw new Exception("Missing tap "+name);
            }
        }

        static void Encounter(string directory,Art art,string name){
            string id=name.Split('-')[1];
            bool reply=name.StartsWith("share-");
            double t=(DateTime.Today.AddHours(12).ToUniversalTime()-Life.Epoch).TotalSeconds;
            var l=new Life(new Memory(),art,t,290);
            l.Launch(id);
            bool responded=false;
            double cue=art.Clips[id].At/24.0;
            using(var file=File.Create(Path.Combine(directory,name+".raw"))){
                for(int i=0;i<(reply?238:132);i++){
                    double time=i/24.0;
                    if(!reply && time>=cue+1.1)time+=5.5;
                    l.Tick(t+time,false);
                    if(reply && l.ReactionHold && !responded && time>=cue+1.05){
                        l.Tap(false);responded=true;
                    }
                    art.Frame(l,l.Now,false);
                    file.Write(art.Pixels(),0,art.Pixels().Length);
                }
            }
            if(l.M.Shared.Contains(id)!=reply)throw new Exception("branch "+name);
        }

        // Exact frames from the application. Preset situations only fast-forward the waiting time.
        static void DailyScene(string directory,Art art,string name)
        {
            double t=(DateTime.Today.AddHours(12).ToUniversalTime()-Life.Epoch).TotalSeconds;
            var life=new Life(new Memory{DailyRhythm=false,PowerNaps=false,DeskBreak=false},art,t,249);
            life.Cancel();
            int length=10;
            if(name=="flowers" || name=="flowerpause"){life.Launch("daisy");length=14;}
            if(name=="lunch"){life.M.Food=18;t+=75;life.Tick(t,false);length=11;}
            if(name=="overtime"){
                life.BeginWork(90);t+=3600;life.Tick(t,false);life.StopWork(false);
                t+=20;life.Tick(t,false);length=11;
            }
            if(name=="treat"){
                life.M.Food=59;life.M.Strain=46;life.Eat("ice");length=13;
            }
            using(var raw=File.Create(Path.Combine(directory,name+".raw")))
            using(var trace=new StreamWriter(Path.Combine(directory,name+".txt")))
            {
                string last="";
                for(int i=0;i<length*24;i++)
                {
                    if(name=="treat" && i==24*8)t=life.M.NextFollow-8+.01;
                    life.Tick(t+i/24.0,false);
                    if(name=="flowers" && i==24*4)life.Tap(true);
                    if(name=="flowers" && i==24*9)life.Tap(true,true);
                    if(name=="lunch" && i==24*4){life.Tap(true);life.Do("eat/rice");}
                    if(name=="overtime" && i==24*5)life.Tap(true,true);
                    art.Frame(life,life.Now,false);
                    raw.Write(art.Pixels(),0,art.Pixels().Length);
                    if(art.Current!=last){last=art.Current;trace.WriteLine("{0:F2}s {1} {2} {3}",i/24.0,last,life.Feeling,life.Speech);}
                }
            }
        }

        // Render the real state machine at 24 Hz without opening a window or touching user saves.
        static void Scene(string directory,Art art,string name)
        {
            double t=(DateTime.Today.AddHours(name=="daynap"?12:23).AddMinutes(name=="daynap"?0:40).ToUniversalTime()-Life.Epoch).TotalSeconds;
            var life=new Life(new Memory(),art,t,2718);
            bool up=false;
            life.Do(name=="bedtime" || name=="evening"?"dream":"sleep");
            int length=name=="bedtime"?30:name=="sleepcarry"?17:name=="evening"?27:13;
            using(var raw=File.Create(Path.Combine(directory,name+".raw")))
            using(var trace=new StreamWriter(Path.Combine(directory,name+".txt")))
            {
                string last="";
                for(int i=0;i<24*length;i++)
                {
                    double now=t+i/24.0;
                    life.Tick(now,up);
                    if(name=="daynap" && i==24*6)life.Tap(true);
                    if(name=="sleepcarry" && i==24*4){up=true;life.BeginCarry(now);}
                    if(name=="sleepcarry" && i==24*10){up=false;life.ReleaseCarry();}
                    if(name=="evening" && i==24*14){up=true;life.BeginCarry(now);}
                    if(name=="evening" && i==24*20){up=false;life.ReleaseCarry();}
                    art.Frame(life,now,up);
                    raw.Write(art.Pixels(),0,art.Pixels().Length);
                    string action=(up?"carry/":"")+art.Current;
                    if(action!=last)trace.WriteLine("{0:F3} {1} {2}",now-t,action,art.Number);
                    last=action;
                }
            }
        }
    }
}
