using System;
using System.Collections.Generic;
using System.Linq;

namespace LuluLife
{
    // Timers, user requests and the clock use Life.Now, including during simulated tests.
    public partial class Life
    {
        string settling = "", previousPet = "";
        int pendingPet, settleStep;
        bool handlingPet;
        double ignoreIdleUntil, nextYawn, lastSmile, sleepIn, lastHands, afterDrag, lastOrange;
        string carryStart = "";
        int carryFrameStart;
        bool carryingAsleep;
        public bool NightOffDuty { get { return M.DailyRhythm && Night && !Timed; } }
        public bool StandingAsleep { get { return M.Sleeping && M.SleepKind=="standing"; } }
        public bool DeepSleep { get { return NightOffDuty && (M.Sleeping || Away); } }
        public bool CarryingAsleep {get{return carryingAsleep;}}
        public bool SleepyCarry { get; private set; }
        public string BedPose
        {
            get
            {
                if(StandingAsleep)return "droop";
                if((M.Sleeping || Away) && (Pose=="sleep" || Pose=="pillow"))return Pose;
                if(M.Sleeping && (M.Bedding=="sleep" || M.Bedding=="pillow"))return M.Bedding;
                bool pillow=M.BedStyle==2 || (M.BedStyle==0 && (M.SleepKind=="demo" || Night && M.DailyRhythm));
                return pillow? First("pillow","sleep"): "sleep";
            }
        }

        public bool IsDrowsy
        {
            get { return settling != "" || M.Rest < 26 || Now < afterDrag || (M.DailyRhythm && (Night || NearBed)); }
        }
        int Minute { get { return Local.Hour * 60 + Local.Minute; } }
        public bool Night
        {
            get
            {
                int time = Minute;
                return M.BedMinute > M.RiseMinute ? time >= M.BedMinute || time < M.RiseMinute
                    : time >= M.BedMinute && time < M.RiseMinute;
            }
        }
        bool NearBed
        {
            get { return !Night && (M.BedMinute-Minute+1440)%1440 <= 25; }
        }
        public static string WallClock(int minutes)
        {
            return (minutes/60).ToString("00")+":"+(minutes%60).ToString("00");
        }
        void InitRhythm()
        {
            if(M.BedMinute < 0 || M.BedMinute >= 1440) M.BedMinute=1410;
            if(M.RiseMinute < 0 || M.RiseMinute >= 1440) M.RiseMinute=450;
            if(M.BedMinute==M.RiseMinute) M.RiseMinute=(M.BedMinute+480)%1440;
            // A saved delay from the previous tap-to-wake trial must not wake this version.
            if(!NightOffDuty || M.Sleeping || M.NightCall<=0 || M.NightCall>Now ||
               M.KeptAwakeUntil>Now+901 || M.KeptAwakeUntil<=Now)ResetVisit();
            if(NightOffDuty)M.RestAfter=M.KeptAwakeUntil;
            sleepIn=Now+55;
            lastHands=Now;
            nextYawn=Now+R.Next(25,48);
        }
        void PostponeRest(int seconds)
        {
            M.RestAfter=Now+seconds;
            ignoreIdleUntil=Now+15;
            nextYawn=Now+R.Next(95,220);
            lastHands=Now;
            Dirty=true;
        }
        public void RhythmChanged()
        {
            if(!M.DailyRhythm || !Night)ResetVisit();
            if(M.Sleeping && SleepDueToEnd()) WakeNaturally();
            if(settling=="night" && (!Night || !M.DailyRhythm) || settling=="nap" && !M.PowerNaps)
            {
                Cancel();
                Idle();
            }
            sleepIn=Now+25;
            Dirty=true;
        }
        void ForgetBed()
        {
            M.SleepKind="";
            M.SleepEnd=0;
            M.Bedding="";
            Dirty=true;
        }
        void Settle(string why)
        {
            Cancel();
            settling=why;settleStep=0;
            Play(First("doze","resting"));
        }
        void EnterSleep(string why)
        {
            Cancel();
            Away=false;
            ResetVisit();
            M.SleepKind=why;
            M.Bedding=BedPose;
            M.Sleeping=true;
            M.SleepEnd=why=="nap"?Now+480:why=="demo"?Now+12:0;
            if(why=="nap")M.LastNapDay=M.Day;
            if(why!="demo")Log(why=="night"?"找好睡觉的位置，安安静静睡着了。":why=="nap"?"打个小盹，八分钟后见。":"找了个舒服的地方，睡着了。");
            NapLoop();
            Dirty=true;
        }
        void ResetVisit()
        {
            M.NightCall=M.KeptAwakeUntil=M.StandAt=0;
        }
        void SettleOnPillow()
        {
            // Never play the open-eyed tail of the standing clip while putting him to bed.
            M.SleepKind="night";M.SleepEnd=0;M.Bedding="";M.Sleeping=true;
            Cancel();
            M.Bedding=BedPose;
            NapLoop();
            Since-=Art.Clips[Pose].A/24.0;
            Dirty=true;
        }
        void StandAndSleep()
        {
            Cancel();ResetVisit();
            M.Sleeping=true;M.SleepKind="standing";M.SleepEnd=Now+60;M.Bedding="";
            Play("droop","",86400);
            Log("刚想再陪一会儿，站着就睡着了。");
            Dirty=true;
        }
        void NightRoutine(bool startup)
        {
            if(M.KeptAwakeUntil>Now)
            {
                string pose=Any(Pose,"doze","droop","rub","snooze","slump");
                Play(pose,"",pose=="rub"?0:R.Next(6,13));
                return;
            }
            EnterSleep("night");
            if(startup)Since-=Art.Clips[Pose].A/24.0;
        }

        void RequestCompany()
        {
            PostponeRest(900);
            if(NightOffDuty){
                M.NightCall=Now;
                M.KeptAwakeUntil=Now+900;
                // One lottery per deliberate wake. Never roll on a tap, drag or animation frame.
                M.StandAt=R.Next(2)==0 ? Now+R.Next(45,91) : 0;
            }
        }
        bool SleepDueToEnd()
        {
            if(!M.Sleeping)return false;
            if(M.SleepKind=="night" || StandingAsleep)return !M.DailyRhythm || !Night;
            return (M.SleepKind=="nap" && !M.PowerNaps) || (M.SleepEnd>0 && M.SleepEnd<=Now);
        }
        void RiseFromPose(string next,string line)
        {
            if(Pose=="sleep" || Pose=="snooze" || Pose=="pillow" || Pose=="droop")
            {
                Clip c=Art.Clips[Pose];
                int at=c.Frame(Now-Since,Hold);
                // Continue forward from exactly where the sleep footage was paused.
                Since=Now-at/24.0;
                Until=Since+c.Duration;
                Hold=0; After=next;
                if(line!="")Speak(line,3.3);
            }
            else Play(next,line);
        }
        void LeaveBed(bool naturally)
        {
            string kind=M.SleepKind;
            if(naturally && (kind=="night"||kind=="standing"))M.Rest=Math.Max(M.Rest,85);
            bool gentle=kind=="nap" || kind=="demo";
            M.Sleeping=false;Away=false;
            ForgetBed();
            Cancel();
            if(naturally)PostponeRest(180);else RequestCompany();
            afterDrag=Now+18;
            M.NextBreak=Now+2700;
            string line=M.Quiet||naturally?"":Line("wake");
            if(naturally && kind!="demo")Log(gentle?"小睡醒了，伸伸懒腰。":"揉揉眼睛，新的一天。");
            RiseFromPose(First("rub","pause","resting"),line);
            if(naturally)Chat(gentle?"napEnd":"morning");
        }
        void WakeNaturally(){LeaveBed(true);}

        // A snooze from inactivity, a timed nap, and bedtime have separate wake-up rules.
        bool ProcessRest()
        {
            if(Timed)return false;
            if(!NightOffDuty && M.KeptAwakeUntil>0)
            {
                ResetVisit();
                Dirty=true;
            }
            if(M.Sleeping)
            {
                if((M.SleepKind=="nap" || M.SleepKind=="demo") && NightOffDuty)
                {
                    M.SleepKind="night";M.SleepEnd=0;Dirty=true;
                }
                if(SleepDueToEnd())WakeNaturally();
                else if(StandingAsleep && M.SleepEnd<=Now)SettleOnPillow();
                else if(Now>=Until){NapLoop();Since-=Art.Clips[Pose].A/24.0;}
                return true;
            }
            if(Away && NightOffDuty)
            {
                ResetVisit();
                Away=false;M.Sleeping=true;M.SleepKind="night";M.SleepEnd=0;M.Bedding=Pose;Dirty=true;
                return true;
            }
            if(settling==""){
                if(NightOffDuty && M.KeptAwakeUntil<=Now && Offer=="" && Scene==""){
                    EnterSleep("night");return true;
                }
                if(NightOffDuty && M.StandAt>0 && Now>=M.StandAt && Now-lastHands>=12 &&
                   Offer=="" && Scene=="" && After=="" && Now>=Until){StandAndSleep();return true;}
                return false;
            }
            if((settling=="night" && (!M.DailyRhythm || !Night)) ||
               (settling=="nap" && (!M.PowerNaps || M.Quiet)))
            {
                Cancel();Idle();return true;
            }
            if(Now<Until)return true;
            if(settleStep++==0)
            {
                Play(First("stretch","doze"));
                return true;
            }
            EnterSleep(settling);
            return true;
        }

        bool TryRest()
        {
            if(Timed || M.Sleeping || Away || Scene!="" || Offer!="")return false;
            if(NightOffDuty){NightRoutine(false);return true;}
            if(Now<sleepIn)return false;
            if(M.Quiet)return false;
            if(M.PowerNaps && (!M.DailyRhythm || !Night) && Now>=M.RestAfter && Now-lastHands>150 &&
                M.LastNapDay!=M.Day && (M.Rest<21 || Minute>=13*60 && Minute<13*60+30))
            {
                Settle("nap");return true;
            }
            if(IsDrowsy && Now>=nextYawn)
            {
                nextYawn=Now+R.Next(120,260);
                Play(Any(Pose,"doze","stretch","rub","droop"));
                return true;
            }
            return false;
        }

        public void BeginCarry(double time)
        {
            Now=time;
            lastHands=time;
            bool inBed=M.Sleeping || Away;
            carryingAsleep=NightOffDuty && inBed;
            SleepyCarry=!Timed && (IsDrowsy || inBed || Pose=="snooze" || Pose=="doze" || Pose=="sleep" || Pose=="pillow");
            carryStart=(Pose=="sleep" || Pose=="snooze" || Pose=="pillow")?Pose:"";
            carryFrameStart=carryStart==""?0:FrameIndex(time);
            LiftTime=time;
            Lift=SleepyCarry?First("droop","doze"):First("lift","invite");
            if(!Timed)Cancel();
        }
        public int CarryFrame(double time,out string id)
        {
            if(carryingAsleep){id=Pose;return FrameIndex(time);}
            double elapsed=Math.Max(0,time-LiftTime);
            if(carryStart!="")
            {
                int tail=Art.Clips[carryStart].Offsets.Length-carryFrameStart;
                if(elapsed*24<tail)
                {
                    id=carryStart;
                    return carryFrameStart+(int)(elapsed*24);
                }
                elapsed-=tail/24.0;
            }
            id=Lift;
            var clip=Art.Clips[id];
            if(SleepyCarry && elapsed<clip.A/24.0)return (int)(elapsed*24);
            int span=clip.B-clip.A;
            if(span<1)return clip.A;
            int q=Math.Max(0,(int)(elapsed*24)-(SleepyCarry?clip.A:0))%(2*span);
            return clip.B-Math.Abs(q-span);
        }
        public void ReleaseCarry()
        {
            if(carryingAsleep){
                carryingAsleep=false;SleepyCarry=false;carryStart="";
                if(Away){Away=false;M.Sleeping=true;M.SleepKind="night";M.Bedding=Pose;M.SleepEnd=0;}
                Dirty=true;return;
            }
            if(!SleepyCarry)
            {
                if(!Timed && Offer=="")Idle();
                return;
            }
            string id;
            int at=CarryFrame(Now,out id);
            SleepyCarry=false;carryStart="";
            if(Timed)return;
            M.Sleeping=false;Away=false;ForgetBed();Cancel();
            afterDrag=Now+40;
            if(NightOffDuty){
                if(M.KeptAwakeUntil>Now)PostponeRest((int)Math.Ceiling(M.KeptAwakeUntil-Now));
                else {EnterSleep("night");return;}
            }
            else PostponeRest(180);
            Pose=id;Since=Now-at/24.0;Hold=0;
            Until=Since+Art.Clips[id].Duration;
            After=First("rub","doze");
            if(!M.Quiet)Speak(Line("carry"),3.2);
        }

        public void PetResponse(bool head,bool again,bool orange)
        {
            if(!again)Bond(1);
            lastHands=M.LastPat=Now;
            var options=new List<string>();
            string[] smiles={"heart","beam","bashful"};
            if(head) options.AddRange(new[]{"tangerine","listen","edge","wave","invite","tangerine","listen","think","clap","resting","tangerine"});
            else options.AddRange(new[]{"belly","ball","puzzled","spin","jump","belly","peek","arms"});
            if(again)options.AddRange(new[]{"puzzled","peek","listen","spin","arms","ball"});
            if(M.DailyLife){
                if(M.Strain>=58)options.AddRange(new[]{"sulk","slump","sulk","hmm","rub","arms","sulk","glance"});
                if(M.Food<=31)options.AddRange(new[]{"rumble","rumble","belly"});
                if(M.Rest<32||M.Strain>=60)options.RemoveAll(k=>k=="jump"||k=="spin"||k=="ball");
            }
            if(M.Affection>65)options.AddRange(new[]{"arms","listen","glance"});
            TouchDetails(options,head,again);
            if(M.Activity>65&&!IsDrowsy&&M.Strain<55)options.AddRange(new[]{"spin","jump","tangerine","ball"});
            if(head)Comfort(false);
            if(IsDrowsy)options.AddRange(new[]{"doze","rub","droop","resting","rub","doze"});
            if(Now-lastSmile>=12 && !smiles.Contains(M.RecentPlay))options.AddRange(smiles);
            if(Now-lastOrange<12)options.RemoveAll(id=>id=="tangerine");
            var eligible=options.Where(x=>Art.Clips.ContainsKey(x)&&x!=M.RecentPlay&&x!=previousPet&&x!=Pose).ToList();
            string choice=eligible.Count>0?eligible[R.Next(eligible.Count)]:Any(Pose,"wave","resting","puzzled","jump");
            if(orange && Now-lastOrange>=12 && Art.Clips.ContainsKey("tangerine"))choice="tangerine";
            if(choice=="tangerine")lastOrange=Now;
            if(smiles.Contains(choice))lastSmile=Now;
            previousPet=M.RecentPlay;
            M.RecentPlay=choice;
            Launch(choice);
            handlingPet=true;
            if(M.Quiet||Scene!=""||R.Next(5)!=0)return;
            if(Phrases.Lines.ContainsKey(choice))Speak(Line(choice),3.8);
        }
    }
}
