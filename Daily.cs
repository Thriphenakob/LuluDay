using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
using System.Reflection;

namespace LuluLife
{
    public partial class Memory
    {
        public int Activity=45, Affection=85, Voice=3;
        public bool DailyLife=true, AutoMeal=true;
        public double MealWait;
        public double Strain, Attention=45, Continuous, NextHunger, NextFatigue, LastMeal, LastIce, LastComfort;
        public double NextFollow, LastTalk, LastPlayTime, PoutUntil, UnwindUntil;
        public string FollowKind="", LastFood="";
        public List<string> RecentLines=new List<string>(), Motions=new List<string>();
        public List<double> ChatTimes=new List<double>();
    }

    public static class Phrases
    {
        public static readonly Dictionary<string,string[]> Lines=Read();
        static Dictionary<string,string[]> Read()
        {
            var result=new Dictionary<string,string[]>();
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("dialogue.txt"))
            using(var reader=new StreamReader(stream,Encoding.UTF8))
            {
                string line;
                while((line=reader.ReadLine())!=null)
                {
                    if(String.IsNullOrWhiteSpace(line)||line.StartsWith("#"))continue;
                    string[] parts=line.Trim().Split('|');
                    if(parts.Length<3 || parts.Any(String.IsNullOrWhiteSpace))throw new InvalidDataException(line);
                    result.Add(parts[0],parts.Skip(1).ToArray());
                }
            }
            return result;
        }
    }

    public partial class Life
    {
        public bool OpenFood;
        bool deskKnown,deskActive,starting;
        bool retracting;
        double lastObserved,nextDaily,lastChance;
        public string Style
        {
            get {
                if(M.Activity==15&&M.Affection==25&&M.Voice==1)return "安静搭子";
                if(M.Activity==45&&M.Affection==85&&M.Voice==3)return "软糯黏人";
                if(M.Activity==90&&M.Affection==55&&M.Voice==4)return "好奇贪玩";
                if(M.Activity==25&&M.Affection==50&&M.Voice==2)return "陪读伙伴";
                return "自定义";
            }
        }
        public void Preset(int index){
            int[,] styles={{15,25,1},{45,85,3},{90,55,4},{25,50,2}};
            if(index<0 || index>=4)return;
            M.Activity=styles[index,0];M.Affection=styles[index,1];M.Voice=styles[index,2];
            Schedule();Dirty=true;
        }
        public string Feeling
        {
            get {
                if(StandingAsleep)return "站着睡着了";
                if(M.Sleeping || Away)return "安心休息";
                if(NightOffDuty)return "困得睁不开眼";
                if(!M.DailyLife)return IsDrowsy?"有点困了":"悠闲自在";
                if(Episode=="sulk")return Part>=3?"偷偷看你":"有点小脾气";
                if(Episode=="cone")return "有点心虚";
                if(Episode=="toys")return "自己玩得正开心";
                if(M.PoutUntil>Now)return "有一点委屈";
                if(M.Rest<=19)return "困得睁不开眼";
                if(M.Food<=25)return "肚子咕噜叫";
                if(M.Strain>=68)return "忙得有点烦";
                if(M.UnwindUntil>Now&&!Timed)return "自己歇一会儿";
                if(M.Strain>=43||M.Rest<36)return "有点累了";
                if(Now-M.LastIce<440)return "冰淇淋好甜";
                if(Now-M.LastComfort<270)return "被哄好啦";
                if(M.Food>=83 && Now-M.LastSnack<900)return "吃得圆滚滚";
                if(IsDrowsy)return "有点困了";
                if(M.Attention>=76)return "想挨着你";
                if(M.Mood>=82)return "心里美滋滋";
                if(M.Activity>=65 && M.Rest>=65)return "想找你玩";
                return "悠闲自在";
            }
        }
        public string Thought
        {
            get {
                if(StandingAsleep)return "说好陪你一会儿，眼皮又不听话了。";
                if(M.Sleeping)return "正在睡觉，晚点再叫我吃饭吧。";
                if(NightOffDuty)return M.KeptAwakeUntil>Now?"被你叫醒啦，我再陪你一会儿。":"眼皮好重，想再趴一会儿。";
                if(M.PlayMemoryUntil>Now&&M.PlayMemoryUntil<=Now+301&&!String.IsNullOrWhiteSpace(M.PlayMemory))return M.PlayMemory;
                if(M.PoutUntil>Now)return "刚刚的小花只剩一根梗了。摸摸头，或者给我个抱抱吧。";
                if(Episode=="sulk")return Part>=3?"就看一眼……你还在呀。":"我先背过身去，等一下再理你。";
                if(Episode=="cone")return "我手里什么也没有。真的。";
                if(Episode=="toys")return "我自己玩一会儿，你忙你的。";
                if(M.Food<=30)return "想吃一碗热乎的饭，甜筒留到饭后。";
                if(M.Strain>=68)return "有点烦，想把事情放一放。抱抱或休息都好。";
                if(M.UnwindUntil>Now&&!Timed)return "我自己歇一小会儿，喝口水就好。";
                if(M.Strain>=43||M.Rest<=35)return "今天忙了好一阵，歇一会儿就有精神了。";
                if(Now-M.LastIce<440)return M.LastIce>=M.LastSecret && M.LastIce-M.LastSecret<30?"嗯……嘴角应该擦干净了吧。":"还在回味冰淇淋。过会儿想回请你一杯茶。";
                if(M.Attention>=76)return "把头凑过去一点，你就摸得到了。";
                if(M.Food>88)return "这会儿已经吃饱了，下一份先留着。";
                return M.Activity>65?"想找个好玩的东西。":"想在你旁边待一会儿。";
            }
        }
        void InitDaily(){
            starting=true;
            M.Activity=(int)Clamp(M.Activity);M.Affection=(int)Clamp(M.Affection);
            M.Voice=Math.Max(0,Math.Min(6,M.Voice));M.Strain=Clamp(M.Strain);M.Attention=Clamp(M.Attention);
            M.Food=Clamp(M.Food);M.Rest=Clamp(M.Rest);M.Mood=Clamp(M.Mood);
            if(M.ChatTimes==null)M.ChatTimes=new List<double>();
            if(M.Motions==null)M.Motions=new List<string>();
            InitMoments();
            if(M.RecentLines==null)M.RecentLines=new List<string>();
            if(M.LastTalk>Now)M.LastTalk=0;
            if(M.NextFollow>Now+3600 || M.NextFollow<Now-1800 || !new[]{"share","game","thank","paperReturn"}.Contains(M.FollowKind))M.FollowKind="";
            if(M.PoutUntil>Now+120)M.PoutUntil=0;
            if(M.UnwindUntil>Now+800)M.UnwindUntil=0;
            if(M.MealWait>Now+1200)M.MealWait=0;
            nextDaily=Now+40;lastChance=Now;
            TrimSpeech();
        }
        public void ObserveDesk(double seconds){
            deskKnown=true;deskActive=seconds>=0 && seconds<100;lastObserved=Now;
        }
        public int SoloGap(){
            return R.Next(25,53)+(100-M.Activity)*R.Next(2,6)/5;
        }
        void LiveFor(double seconds)
        {
            double minutes=Math.Min(120,seconds/60);
            double workMinutes=0;
            if(Busy&&!M.Paused){
                workMinutes=Math.Max(0,Math.Min(seconds,Math.Min(Now,M.End)-M.Last))/60;
                workMinutes=Math.Min(workMinutes,M.Length/60);
            }
            bool here=deskKnown && deskActive && Now-lastObserved<7 && !starting;
            bool ownBreak=!Timed&&M.DailyLife&&M.UnwindUntil>Now;
            bool resting=M.Sleeping || Away || Break || M.Paused || ownBreak;
            bool offline=(starting || seconds>150) && workMinutes<=0.01;
            bool atDesk=here && !Timed && !resting && !offline;
            double effort=workMinutes+(atDesk?minutes*(WorkingWithYou?1:M.SenseWork?.24:.75):0);
            M.Food=Clamp(Math.Max(7,M.Food-minutes*(M.Sleeping?.012:offline?.025:workMinutes>0?.172:atDesk?.147:.12)));
            if(!M.DailyLife){
                M.Rest=Clamp(M.Rest+minutes*(resting?3:offline?.9:-.17));
                M.Strain=0;M.Continuous=0;return;
            }
            if(effort>0){
                M.Continuous+=workMinutes>0?workMinutes:minutes;
                M.Rest=Clamp(M.Rest-(workMinutes>0 ? workMinutes*.62 : minutes*(WorkingWithYou?.62:.16)));
                M.Strain=Clamp(M.Strain+effort*(M.Food<=30?1.7:1.36));
            }else if(resting||offline||!here){
                M.Continuous=Math.Max(0,M.Continuous-minutes*(resting?12:5));
                M.Strain=Clamp(M.Strain-minutes*(ownBreak?6.4:resting?5.6:1.6));
                M.Rest=Clamp(M.Rest+minutes*(M.Sleeping?3.5:Away||Break?2.8:ownBreak?2.2:M.Paused?1.8:offline?.43:.17));
            }
            if(atDesk && (M.Strain>=68||M.Rest<25)){
                M.UnwindUntil=Now+R.Next(525,706);
                M.NextFatigue=Now;Dirty=true;
            }
            if(!resting&&!Timed&&!offline)
                M.Attention=Clamp(M.Attention+minutes*(.12+M.Affection*.009));
            if(M.Sleeping)M.Attention=Clamp(M.Attention-minutes*.3);
            double baseline=M.Food<28?48:M.Strain>=65?44:M.Rest<30?54:74;
            M.Mood=Clamp(M.Mood+(baseline-M.Mood)*(1-Math.Exp(-minutes/36)));
        }
        public string Line(string key){
            string[] lines;
            if(!Phrases.Lines.TryGetValue(key,out lines))throw new InvalidDataException("Missing dialogue: "+key);
            var choices=lines.Where(x=>!M.RecentLines.Contains(x)).ToArray();
            if(choices.Length==0){
                var recent=M.RecentLines.Take(Math.Max(1,lines.Length-1)).ToArray();
                choices=lines.Where(x=>!recent.Contains(x)).ToArray();
            }
            string text=choices[R.Next(choices.Length)];
            M.RecentLines.Insert(0,text);
            if(M.RecentLines.Count>40)M.RecentLines.RemoveRange(40,M.RecentLines.Count-40);
            Dirty=true;
            return text;
        }
        void TrimSpeech(){M.ChatTimes.RemoveAll(t=>t<=Now-3600||t>Now);}
        public bool CanChat(){
            TrimSpeech();
            return !M.Quiet && !M.Sleeping && !Away && !Timed && !NightOffDuty && M.Voice>0 &&
                M.ChatTimes.Count<M.Voice && Now-M.LastTalk>=Math.Max(150,3000/M.Voice);
        }
        void RegisterSpeech(){
            M.ChatTimes.Add(Now);M.LastTalk=Now;Dirty=true;
        }
        public bool Chat(string key){
            if(!CanChat())return false;
            RegisterSpeech();Speak(Line(key),5.8);return true;
        }
        bool AutoAsk(string id,string topic,int length){
            if(!CanChat())return false;
            RegisterSpeech();Ask(id,Line(topic),length);return true;
        }
        public void Comfort(bool hug){
            if(!M.DailyLife)return;
            double relief=Now-M.LastComfort>18? (hug?16:7) : 1;
            M.Attention=Clamp(M.Attention-(hug?50:22));M.Strain=Clamp(M.Strain-relief);
            M.PoutUntil=0;M.NeedsComfortUntil=0;M.Mood=Clamp(M.Mood+relief*.55);M.LastComfort=Now;Dirty=true;
        }
        void Follow(string kind,int seconds){
            M.FollowKind=kind;M.NextFollow=Now+seconds;Dirty=true;
        }

        public static readonly string[] FoodIDs={"rice","noodle","yam","melon","ice","milk","apple","biscuit"};
        public void Eat(string id){
            if(!FoodIDs.Contains(id)||!Art.Clips.ContainsKey(id)||M.Sleeping||Timed)return;
            Cancel();lastHands=Now;
            bool sweet=id=="ice",meal=id=="rice"||id=="noodle"||id=="yam";
            if(M.Food>=94 || Now-M.LastSnack<20 || sweet && Now-M.LastIce<240){
                Play(First("puzzled","belly"),Line(sweet&&Now-M.LastIce<240?"cold":"full"));
                return;
            }
            double before=M.Food;
            Company(id);
            M.Food=Clamp(M.Food+(id=="rice"?56:id=="noodle"?50:id=="yam"?35:id=="melon"?20:id=="milk"?17:id=="apple"?18:id=="biscuit"?13:11));
            M.LastSnack=Now;M.NeedsComfortUntil=0;M.LastFood=M.LastChoice=id;
            M.MealWait=0;
            M.PoutUntil=0;
            if(meal)M.LastMeal=Now;
            if(sweet)M.LastIce=Now;
            M.Attention=Clamp(M.Attention-18);
            M.Mood=Clamp(M.Mood+(sweet?24:meal&&before<35?18:7));
            M.Strain=Clamp(M.Strain-(sweet?19:meal?10:5));
            M.Rest=Clamp(M.Rest+(meal?6:2));Bond(sweet?3:1);
            string topic=sweet&&before<24?"dessert":id;
            string pose=sweet?Any(Pose,"ice","savor","iceoops"):id;
            if(pose=="iceoops" && before>=24)topic=pose;
            Play(pose,Line(topic),0,sweet?"heart":meal&&M.Food>76?"patbelly":meal?"beam":"bashful");
            M.NextHunger=Now+(M.Food<36?600:1800);
            if(M.ReturnTo=="")Follow(sweet?"thank":"share",R.Next(210,431));
            Log("一起吃了"+Art.Clips[id].Label+"。"+(sweet?"这是我最喜欢的。":""));
        }
        void Remember(string id){
            M.RecentPlay=id;
            M.Motions.Remove(id);
            M.Motions.Insert(0,id);
            if(M.Motions.Count>5)M.Motions.RemoveRange(5,M.Motions.Count-5);
        }
        public string DailyChoice(){
            if(NightOffDuty)return Any(Pose,"droop","doze","snooze","slump","rub");
            var bag=new List<string>();
            Action<string,int> add=(id,n)=>{
                if(!Art.Clips.ContainsKey(id) || id==Pose || M.Motions.Contains(id))return;
                for(int i=0;i<n;i++)bag.Add(id);
            };
            bool tired=IsDrowsy || M.Rest<38 || M.Strain>54 || M.UnwindUntil>Now;
            int active=M.Activity/10+1, still=12-active;
            IdleDetails(add,tired,active,still);
            foreach(string k in new[]{"read","paper","hmm","think","calm","tidy","brush","scratch"})add(k,still);
            foreach(string k in new[]{"listen","glance","leaf","light","focusbird","drink","pause","beam"})add(k,4);
            if(M.PoutUntil>Now)add("pout",25);
            if(!tired){
                foreach(string k in new[]{"jump","spin","tangerine","plane","ball","clap"})add(k,active);
                if(M.Roaming)add("walk",active+4);
            }else{
                foreach(string k in new[]{"slump","rub","droop","doze","stretch","snooze","belly"})add(k,10);
                if(M.Strain>=60)add("sulk",12);
                if(M.UnwindUntil>Now){add("drink",16);add("soak",17);add("hmm",14);}
            }
            if(M.DailyLife && M.Food<36){add("rumble",20);add("belly",10);}
            if(M.Attention>52&&Now-M.LastComfort>300){
                foreach(string k in new[]{"wave","arms","heart","bashful","glance"})add(k,2+M.Affection/5);
            }
            return bag.Count==0?"resting":bag[R.Next(bag.Count)];
        }
        public void DailyIdle(){
            nextSolo=Now+SoloGap();
            string id=DailyChoice(); Remember(id);
            if(id=="grump" && M.SelfPlay && M.DailyLife && EnabledOwn && Now-M.LastSulking>=7800){
                StartEpisode("sulk",false);return;
            }
            Play(id);
            if(R.Next(100)<42 && Now-lastChance>130){
                string topic=null;
                if(id=="rumble"||id=="belly")topic="hungry";
                else if(id=="slump"||id=="droop"||id=="doze"||id=="stretch"||id=="snooze"||id=="rub")topic="tired";
                else if(id=="sulk")topic="sulk";
                else if(Phrases.Lines.ContainsKey(id))topic=id;
                else topic=Local.Hour<11?"morning":Local.Hour<17?"afternoon":"evening";
                if(Chat(topic))lastChance=Now;
            }
        }
        bool TryDaily(){
            if(!M.DailyLife || Now<nextDaily || SpeechEnd>Now)return false;
            nextDaily=Now+16;
            if(M.FollowKind!="" && Now>=M.NextFollow){
                string f=M.FollowKind;M.FollowKind="";Dirty=true;
                if(Now-M.NextFollow<=1800){
                    Play(f=="game"?"drink":f=="paperReturn"?"paper":"tea");
                    Chat(f);return true;
                }
            }
            bool hungry=M.Food<=31;
            bool mealtime=(Local.Hour==8 || Local.Hour==12 || Local.Hour==18) && Now-M.LastMeal>3*3600 && M.Food<=61;
            if(M.AutoMeal && M.MealWait>0 && Now>=M.MealWait && hungry){
                M.MealWait=0;M.Food=Clamp(M.Food+48);M.LastSnack=M.LastMeal=Now;
                M.LastFood=Pick("rice","noodle");M.NextHunger=Now+1800;
                Play(M.LastFood,"",0,"beam");Log("自己盛了一碗"+Art.Clips[M.LastFood].Label+"。");
                return true;
            }
            if((hungry||mealtime)&&Now>=M.NextHunger){
                M.NextHunger=Now+2400;Dirty=true;
                if(hungry && M.AutoMeal)M.MealWait=Now+900;
                Play(First("rumble","belly")); AutoAsk("food",hungry?"hungry":"meal",15);return true;
            }
            if(Now>=M.NextFatigue && (M.Strain>=43 || M.Rest<=30)){
                M.NextFatigue=Now+1200;Dirty=true;
                bool fedUp=M.Strain>=68;
                Play(fedUp?First("sulk","puzzled"):First("slump","rub","pause"));
                if(M.DeskBreak){AutoAsk("rest",fedUp?"sulk":"tired",16);M.NextBreak=Now+2700;}
                else Chat(fedUp?"sulk":"tired");
                return true;
            }
            if(RecallMoment())return true;
            if(WashUp())return true;
            return false;
        }
    }
}
