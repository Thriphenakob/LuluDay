using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;

namespace LuluLife {
    public partial class Memory {
        public bool SelfPlay=true, SweetTooth=true, LearnHabits=true;
        public string TreatDate="", LastToy="", ReunionDay="";
        public int Cones, FruitBreaks;
        public double LastSecret, LastSulking;
        // One entry per day and three-hour slot, plus the last twelve hand-fed choices.
        public List<string> VisitsBySlot=new List<string>(), HandFed=new List<string>();
    }

    public partial class Life {
        public string Episode {get; private set;}
        public bool Rehearsal {get; private set;}
        public int Part {get; private set;}
        bool noticed, tasted;
        double respondingAt;
        double nextToy, nextSweet, nextMoody, nextFruit;
        string toy;
        void TrimHabits(){
            string cutoff=Local.AddDays(-13).ToString("yyyyMMdd",CultureInfo.InvariantCulture);
            M.VisitsBySlot.RemoveAll(x=>string.CompareOrdinal(x,cutoff)<0 || string.CompareOrdinal(x,M.Day+"7")>0);
        }
        static string[] toys={"juggle","blocks","windmill","toy","boat","drawing","ball","bubble"};
        void InitOwn(){
            ResetEpisode();
            M.VisitsBySlot=(M.VisitsBySlot??new List<string>()).Where(x=>x!=null && x.Length==9).Distinct().Take(112).ToList();
            M.HandFed=(M.HandFed??new List<string>()).Where(x=>FoodIDs.Contains(x)).Take(12).ToList();
            if(M.LastSecret>Now)M.LastSecret=0;
            if(M.LastSulking>Now)M.LastSulking=0;
            nextToy=Now+R.Next(60,151);
            nextSweet=Now+R.Next(480,1081);
            nextFruit=Now+R.Next(2700,6001);
            nextMoody=Now+R.Next(780,1621);
        }
        public string FamiliarFood {
            get { return M.HandFed.GroupBy(x=>x).OrderByDescending(g=>g.Count()).Where(g=>g.Count()>=2).Select(g=>g.Key).FirstOrDefault()??""; }
        }
        public int FamiliarSlot {
            get {
                string cutoff=Local.AddDays(-13).ToString("yyyyMMdd",CultureInfo.InvariantCulture);
                var top=M.VisitsBySlot.Where(x=>string.CompareOrdinal(x,cutoff)>=0 && x[8]>='0' && x[8]<='7')
                    .GroupBy(x=>x[8]).Where(g=>g.Count()>=3).OrderByDescending(g=>g.Count()).FirstOrDefault();
                return top==null?-1:top.Key-'0';
            }
        }
        void Company(string fed=""){
            if(!M.LearnHabits || NightOffDuty || M.Sleeping || Away || Timed || Rehearsal)return;
            string key=M.Day+(Local.Hour/3).ToString(CultureInfo.InvariantCulture);
            if(!M.VisitsBySlot.Contains(key)){
                M.VisitsBySlot.Insert(0,key);
                if(M.VisitsBySlot.Count>112)M.VisitsBySlot.RemoveAt(112);
            }
            if(fed!=""){
                M.HandFed.Insert(0,fed);
                if(M.HandFed.Count>12)M.HandFed.RemoveAt(12);
            }
            Dirty=true;
        }
        public void ForgetHabits(){
            M.VisitsBySlot.Clear();M.HandFed.Clear();M.ReunionDay="";Dirty=true;
        }
        void ResetEpisode(){
            Episode="";Part=0;noticed=false;tasted=false;Rehearsal=false;respondingAt=0;
        }
        void Step(string which,int part,string id,bool demo=false){
            Play(id);
            Episode=which;Part=part;Rehearsal=demo;
            if(!demo)Remember(id);
        }
        void Remark(string key,bool direct=false){
            if(M.Quiet || M.Voice==0)return;
            if(direct || Rehearsal)Speak(Line(key),3.8);else Chat(key);
        }
        void CheckTreatDate(){
            if(M.TreatDate!=M.Day){M.TreatDate=M.Day;M.Cones=0;M.FruitBreaks=0;Dirty=true;}
        }
        internal void StartEpisode(string kind,bool demo){
            if(M.Sleeping || Away || Timed || NightOffDuty || (!demo && M.Quiet))return;
            double invitation=nextEvent;
            Cancel();
            if(!demo)nextEvent=Math.Max(invitation,Now+32);
            if(kind=="cone"){
                Step(kind,1,"glance",demo);
                if(!demo){
                    CheckTreatDate();M.LastSecret=Now;M.Cones++;nextSweet=Now+R.Next(10800,18001);Dirty=true;
                }
            }else if(kind=="sulk"){
                Step(kind,1,"grump",demo);
                if(!demo){M.LastSulking=Now;nextMoody=Now+R.Next(7800,11401);Dirty=true;}
            }else{
                var pool=toys.Where(k=>k!=M.LastToy && Art.Clips.ContainsKey(k) && !M.Motions.Contains(k)).ToList();
                toy=pool.Count==0?"toy":pool[R.Next(pool.Count)];
                Step("toys",1,"pocket",demo);
                if(!demo){
                    nextToy=Now+R.Next(200,420)+(100-M.Activity)*3;
                    M.LastToy=toy;Dirty=true;
                }
            }
        }
        bool EnabledOwn {
            get{return !M.Quiet && !M.Sleeping && !Away && !Timed && !NightOffDuty && !IsDrowsy;}
        }
        bool TryOwn(){
            if(!EnabledOwn || SpeechEnd>Now || M.PoutUntil>Now || M.Food<=31 || M.Rest<28)return false;
            CheckTreatDate();
            if(M.LearnHabits && M.SelfPlay && M.ReunionDay!=M.Day && FamiliarSlot==Local.Hour/3 && M.Attention>45){
                M.ReunionDay=M.Day;Dirty=true;Play("wave","",0,"arms");Remark("familiar");return true;
            }
            if(M.DailyLife && M.SelfPlay && Now>=nextMoody && Now-M.LastSulking>=7800 &&
               (M.Strain>=43 || M.Attention>=64 || M.Mood<=50) && Now-M.LastComfort>420){
                StartEpisode("sulk",false);return true;
            }
            if(M.Strain>65 || M.UnwindUntil>Now)return false;
            if(M.DailyLife && M.AutoMeal && M.SweetTooth && M.Cones<2 && Now>=nextSweet &&
                Now-M.LastSecret>=10800 && Now-M.LastIce>1800 && Now-M.LastSnack>=300 &&
                M.Food>=38 && M.Food<=86 && (!M.DailyRhythm || (M.BedMinute-Minute+1440)%1440>55)){
                StartEpisode("cone",false);return true;
            }
            if(M.DailyLife && M.AutoMeal && M.SelfPlay && M.FruitBreaks==0 && Now>=nextFruit &&
                M.Food>=35 && M.Food<=56 && Now-M.LastSnack>=1200 && Local.Hour>=10 && Local.Hour<18){
                var snacks=new List<string>{"milk","apple","biscuit"};
                string preferred=M.LearnHabits?FamiliarFood:"";
                if(snacks.Contains(preferred))for(int i=0;i<4;i++)snacks.Add(preferred);
                string id=snacks[R.Next(snacks.Count)];
                M.FruitBreaks++;M.LastSnack=Now;M.LastFood=id;M.Food=Clamp(M.Food+(id=="apple"?18:id=="milk"?17:13));
                Play(id,"",0,"patbelly");Log("自己挑了"+Art.Clips[id].Label+"当点心。");return true;
            }
            if(M.SelfPlay && Now>=nextToy && M.Rest>=39 && M.Food>=35){
                StartEpisode("toys",false);return true;
            }
            return false;
        }

        void Taste(int portion){
            M.Food=Clamp(M.Food+portion);M.Mood=Clamp(M.Mood+12);
            M.Strain=Clamp(M.Strain-1);M.LastFood="ice";
            M.LastSnack=M.LastIce=Now;Dirty=true;
        }
        bool StepOwn(){
            if(Episode=="")return false;
            // A suspended laptop should not replay the remaining shots minutes later.
            if(Now-Until>20){ResetEpisode();return false;}
            string kind=Episode;int part=Part;
            bool demo=Rehearsal,caught=noticed;
            if(NightOffDuty || Timed || Away || M.Sleeping || (!demo && (!EnabledOwn ||
                (kind=="cone"?(!M.DailyLife || !M.SweetTooth || !M.AutoMeal):!M.SelfPlay)))){
                ResetEpisode();return false;
            }
            if(kind=="cone"){
                if(caught){
                    bool bite=tasted;
                    if(!demo && bite)Taste(3);
                    if(part==1)Play("guilty","",0,"bash");
                    else if(part==2)Play("bash");
                    else Play("fold","",0,"bash");
                    Remark("caughtCone",true);
                    if(!demo)Log(bite?"只舔了一小口，就被你发现了。":"刚把甜筒往身后一藏，就被你看见了。");
                }else if(part==1){
                    Step(kind,2,"stash",demo);
                }else if(part==2){
                    Step(kind,3,demo || R.Next(2)==0?"lick":"nibble",demo);
                }else{
                    if(!demo){
                        Taste(8);
                        Log("偷偷尝了一口冰淇淋，以为没人发现。");
                    }
                    Play(Any(Pose,"shoulder","patbelly","phew"));
                    if(!demo)Remark("secretCone");
                }
                return true;
            }
            if(kind=="sulk"){
                if(caught){
                    Play("arms","",0,"heart");
                    handlingPet=true;
                }
                else if(part==1)Step(kind,2,"wait",demo);
                else if(part==2)Step(kind,3,"peep",demo);
                else if(part==3){
                    Step(kind,4,"glance",demo);if(!demo)Remark("peekMood");
                }else{
                    Play("phew","",0,"calm");
                    if(!demo){M.Strain=Clamp(M.Strain-2);M.Mood=Clamp(M.Mood+4);Dirty=true;}
                }
                return true;
            }
            if(part==1)Step(kind,2,toy,demo);
            else if(part==2){
                string next=toy=="blocks"?"puzzled":toy=="boat"?"wave":toy=="windmill"?"cheeks":
                    toy=="toy"?"arms":toy=="bubble"?"startle":toy=="drawing"?"proud":"shoulder";
                Step(kind,3,next,demo);
            }else{
                bool tired=M.Rest<52 || M.Strain>40 || R.Next(4)==0;
                Play(tired?Any(Pose,"slump","pillowhug","mug"):Any(Pose,"drink","sway","phew"));
                if(!demo){
                    M.Mood=Clamp(M.Mood+3);M.LastPlayTime=Now;
                    if(M.DailyLife){M.Rest=Clamp(M.Rest-(tired?1:2));}
                    Dirty=true;
                }
            }
            return true;
        }
        bool TouchOwn(bool hug){
            if(Episode=="" || NightOffDuty)return false;
            bool demo=Rehearsal;
            if(Episode=="cone"){
                if(!noticed){
                    noticed=true;
                    tasted=Part==3 && Now-Since>=(Pose=="nibble"?1.45:1.8);
                    // Skip only the stationary inspection of the cone, not the hiding motion.
                    if(Part==2 && Now-Since>=44/24.0 && Now-Since<58/24.0){
                        Since=Now-58/24.0;Until=Since+Art.Clips[Pose].Duration;
                    }
                    Remark("oopsCone",true);
                }
                return true;
            }
            if(Episode=="sulk"){
                if(noticed)return true;
                bool early=Part<3;
                // Let him turn back and uncross his arms before reaching out.
                noticed=true;respondingAt=Now;
                Until=Now+Math.Max(0,Until-Now)/1.6;
                if(!demo){Comfort(true);Bond(1);Log(early?"还没闹完小脾气，就被你抱住了。":"正偷偷瞧你的时候，你也看见了我。");}
                if(!M.Quiet && M.Voice>0)Speak(Line(early?"hugSoon":"hugPeek"));
                return true;
            }
            string id=toy;
            Cancel();
            if(hug){Play("arms");if(!demo)Comfort(true);return true;}
            if(!demo && Moments.ContainsKey(id) && M.Invitations && !M.Quiet && M.Voice>0)Launch(id);
            else Play("clap","",0,"heart");
            return true;
        }
    }
}
