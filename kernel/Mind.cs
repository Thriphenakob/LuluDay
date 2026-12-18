using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
namespace LuluLife {
 public enum Signal {Neutral, Tool, Away, Unknown, Own}
 public class LocalHints {
    [StructLayout(LayoutKind.Sequential)] struct Stamp {public uint cb, last;}
    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref Stamp s);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint pid);
    static readonly HashSet<string> Editors = new HashSet<string>(
        "code|code - insiders|codex|cursor|windsurf|devenv|idea64|pycharm64|rider64|webstorm64|clion64|goland64|androidstudio64|studio64|sublime_text|matlab|rstudio|typora|obsidian|texstudio|texworks|winword|excel|powerpnt|onenote|wps|et|wpp|blender|photoshop|illustrator|notepad++|windowsterminal".Split('|'),StringComparer.OrdinalIgnoreCase);
    readonly uint self=(uint)Process.GetCurrentProcess().Id;
    public static Signal Classify(string name,double idle){
       if(idle>=180)return Signal.Away;
       if(idle<0 || idle>=90 || String.IsNullOrEmpty(name))return Signal.Unknown;
       return Editors.Contains(name)?Signal.Tool:Signal.Neutral;
    }
    // Called only while the user selects local sensing. No title, key or text is collected.
    public Signal Sample(){
       Stamp s=new Stamp{cb=8};
       if(!GetLastInputInfo(ref s))return Signal.Unknown;
       double age=unchecked((uint)Environment.TickCount-s.last)/1000.0;
       if(age>=90)return Classify(null,age);
       uint pid;var h=GetForegroundWindow();
       if(h==IntPtr.Zero || GetWindowThreadProcessId(h,out pid)==0 || pid==0)return Signal.Unknown;
       if(pid==self)return Signal.Own;
       try{using(Process p=Process.GetProcessById((int)pid)){return Classify(p.ProcessName,age);}}
       catch(Exception){return Signal.Unknown;}
    }
 }
 public enum Plan {Free, Work, Fade, Invite, Solo, Rest, Nap, Meal, Sulk, Game, Night}
 public class Mind {
    public const double Join=90;
    public double Time,Since,Energy=87,Load=8,Joy=74,Hunger=11,Want=28,WorkTotal,Run,QuietUntil,NeedPlayUntil;
    public double Evidence,Absent,NextOffer,NextMeal,InvitationAt=-10000;
    public Signal Input=Signal.Neutral;
    public bool Working,Deep,Silent;
    public int Catches,Offers,Skipped,Throws;
    public Plan Mode=Plan.Free;
    internal int Serial;
    public double Age {get{return Time-Since;}}
    public double Activity {get{return Math.Max(.52,Math.Min(1.08,.50+Energy*.0062-Load*.0013));}}
    public string Why="刚坐下来，先看看你在做什么。";
    readonly Random rng;
    public double SleepDebt;
    public string LastGame="";
    public string TugMemory="";
    public double TugUntil;
    public void TugThought(string memory){
      TugMemory=memory;TugUntil=Time+420;
    }
    public void Reassured(){
      Joy=Cap(Joy+4);Load=Cap(Load-3);TugThought("刚才输了一局，不过你摸了摸我。");
      Why="摸了一会儿，终于不委屈了。";Log("被摸摸头哄好了");
    }
    public int Snacks,Misses;
    public double LastMiss=-500,IceUntil;
    public bool IceCross {get{return Misses>=3&&Time<IceUntil;}}
    public bool MadeUp;
    public void MissIce(){
       if(Time-LastMiss<.68||IceCross||Deep||Mode==Plan.Meal||Mode==Plan.Nap||Mode==Plan.Sulk)return;
       LastMiss=Time;Misses++;MadeUp=false;
       if(Misses==1){Log("甜筒扑空了");return;}
       if(Misses==2)React("追甜筒","扑了两次空，耳朵垂下来了。",-1.5,1,.6,true);
       if(Misses>=3){
          IceUntil=Time+15;
          React("闹小脾气","第三次没吃到，抱起胳膊，不追了。",-5,2,1,true);
          Want=Cap(Want-4);
       }
    }
    double dessertUntil;
    public double DessertWait {get{return Math.Max(0,dessertUntil-Time);}}
    public void React(string game,string comment,double happy,double fatigue,double effort,bool record){
       if(Deep||Mode==Plan.Nap||Mode==Plan.Meal||Mode==Plan.Sulk)return;
       LastGame=game;
       double novelty=.36+.64*Math.Min(1,Want/36);
       Joy=Cap(Joy+happy*(happy>0?novelty:1));Load=Cap(Load+fatigue);
       Want=Cap(Want-Math.Max(0,happy)*1.55);Energy=Cap(Energy-effort);
       if(happy>0)funUntil=Time+950;
       NeedPlayUntil=Time+64;NextOffer=Time+2100;
       bool first=Mode!=Plan.Game;
       Set(Plan.Game,comment);Why=comment;
       if(!first&&record)Log(game);
    }
    public void Bite(){
       if(DessertWait>0||Deep||Mode==Plan.Nap||Mode==Plan.Meal||Mode==Plan.Sulk)return;
       MadeUp=Misses>=2;
       if(MadeUp)Log("终于吃到，和好了");
       Misses=0;IceUntil=0;
       Snacks++;Hunger=Cap(Hunger-12);
       React("抢到甜筒","真的拿到了甜筒。吃到一口，心情好些，肚子也不那么饿了。",MadeUp?10:8,-4,.35,true);
       dessertUntil=Time+45;
    }
    public void TooMuch(){
       if(Deep||Mode==Plan.Nap||Mode==Plan.Meal||Mode==Plan.Sulk)return;
       Joy=Cap(Joy-4);Load=Cap(Load+4);calmBy=Time+100;
       Set(Plan.Sulk,"刚才挠得太久，想缓一会儿。轻轻摸头也可以。");
    }
    double tolerance,whenToPlay,calmBy,nextReward,funUntil,lastThrow=-5000,preferred=0;
    public readonly List<string> History=new List<string>();
    public Mind(int seed){rng=new Random(seed);ChooseLimits();}
    void ChooseLimits(){tolerance=42+rng.Next(0,5);whenToPlay=54+rng.Next(0,4);}
    static double Cap(double v){return Math.Max(0,Math.Min(100,v));}
    public void Log(string info){
       History.Insert(0,String.Format("+{0:00}分  {1}",(int)(Time/60),info));if(History.Count>6)History.RemoveAt(6);
    }
    public string Name {
       get{switch(Mode){
         case Plan.Work:return "陪你工作";case Plan.Fade:return "开始犯困";case Plan.Invite:return "想和你玩";case Plan.Solo:return "自己玩球";case Plan.Game:return LastGame==""?"和你玩球":LastGame;
         case Plan.Rest:return "歇一会儿";case Plan.Nap:return "打个盹";case Plan.Night:return "睡熟了";
         case Plan.Meal:return "自己吃饭";case Plan.Sulk:return "有点不高兴";default:return "自己找点事做";
       }}
    }
    public string Thought {
     get{
       if(Deep)return "呼……";
       if(Time<TugUntil&&LastGame=="拔河"&&(Mode==Plan.Game||Mode==Plan.Rest||Mode==Plan.Free))return TugMemory;
       if(IceCross)return "哼，我才不追了。";
       if(Misses==2&&LastGame=="追甜筒")return "你又把它拿走了。";
       if(Mode==Plan.Game&&LastGame=="抢到甜筒")return "草莓尖尖归我啦。";
       if(Mode==Plan.Game&&LastGame=="荡秋千")return "刚才那一下，风吹到耳朵了。";
       if(Mode==Plan.Game&&LastGame=="拔河")return "我可抓得紧紧的呢。";
       if(Mode==Plan.Game&&LastGame=="挠痒痒")return "肚子这里，好痒呀。";
       if(Mode==Plan.Game&&Catches>0)return Catches>2?"这回往哪边扔呢？":"接住啦，刚才那球好险。";
       if(Mode==Plan.Work&&Time<funUntil)return "刚才玩得真开心。我接着写啦。";
       if(Mode==Plan.Work&&WorkTotal>900)return "这行写完，我想伸个懒腰。";
       if(Mode==Plan.Rest&&Time<funUntil)return "玩得好开心，我的腿也要歇歇。";
       if(Mode==Plan.Sulk)return Why.Contains("挠")?"好痒，让我歇一下。":"刚才飞得太快了，有点晕。";
       if(Mode==Plan.Invite)return "要不要接一球？你忙的话我自己玩。";
       if(Mode==Plan.Solo)return "我自己也能玩，你忙吧。";
       if(Mode==Plan.Fade)return "眼皮有点沉，揉一揉再写。";
       if(Mode==Plan.Work)return "你忙你的，我在旁边写几行。";
       if(Mode==Plan.Meal)return "我自己找了点吃的。";
       if(Mode==Plan.Nap)return "眯一会儿就好。";
       if(Mode==Plan.Rest)return "喝口水，慢慢缓过来。";
       return Time<funUntil?"刚才好开心。":"翻两页书，等你忙完。";
     }
    }
    void Set(Plan next,string reason){
       if(next==Mode)return;
       Mode=next;Why=reason;Since=Time;Serial++;
       if(next==Plan.Invite){Offers++;InvitationAt=Time;NextOffer=Time+42*60;}
       if(next==Plan.Rest||next==Plan.Nap)ChooseLimits();
       Log(Name);
    }
    public void Gap(){Evidence=0;Working=false;Input=Signal.Unknown;Absent=0;}
    public void Advance(double seconds,Signal s,bool deep,bool interacting){
       if(seconds<=0)return;seconds=Math.Min(seconds,3600);
       for(double remain=seconds;remain>0;remain-=1){
          double dt=Math.Min(remain,1),m=dt/60;
          Time+=dt;Input=s;
          if(Misses>=3&&Time>=IceUntil){
            Misses=0;Joy=Cap(Joy+2);Load=Cap(Load-2);
            if(LastGame=="闹小脾气"){LastGame="放松一下";Why="缓了一会儿，自己消气了。";}
            Log("自己消气了");
          }else if(Misses>0&&Misses<3&&Time-LastMiss>24)Misses=0;
          if(s==Signal.Tool)Evidence=Math.Min(180,Evidence+dt);
          else if(s==Signal.Away)Evidence=0;
          else if(s==Signal.Own)Evidence=Math.Max(0,Evidence-.3*dt);
          else Evidence=Math.Max(0,Evidence-dt*(s==Signal.Unknown?1:2));
          if(!Working&&Evidence>=Join)Working=true;
          if(Working&&Evidence<=18)Working=false;
          Absent=s==Signal.Away?Absent+dt:0;
          Deep=deep;
          bool work=(Mode==Plan.Work||Mode==Plan.Fade)&&Working&&!interacting&&!deep;
          bool asleep=Mode==Plan.Nap||deep;
          bool rest=Mode==Plan.Rest||asleep;
          bool play=Mode==Plan.Solo||Mode==Plan.Game;
          if(work){WorkTotal+=dt;Run+=dt;}else Run=Math.Max(0,Run-(rest?4:1)*dt);
          SleepDebt=Cap(SleepDebt+m*(work?.97:asleep?-6.5:rest?-.34:play?.35:-.08));
          Load=Cap(Load+m*(work?1.52:rest?-4.7:play?-1.8:-.64));
          Energy=Cap(Energy+m*(work?-.96:asleep?3.65:rest?1.75:play?-1.15:.11));
          Hunger=Cap(Hunger+m*(asleep?.055:work?.43:play?.6:.26));
          Want=Cap(Want+m*(work?1.22:play?-2.55:rest?-.9:.19));
          double baseline=Time<funUntil?87:(work?79-Load*.62:76);
          Joy=Cap(Joy+(baseline-Joy)*(1-Math.Exp(-m/(play?6:17))));
          Decide(interacting);
       }
    }
    void Decide(bool interacting){
       if(Deep){Set(Plan.Night,"当地时间 23:30 至次日 07:30，拖动也不会叫醒。");return;}
       if(Mode==Plan.Night){Gap();Set(Plan.Free,"天亮了，慢慢醒来。");return;}
       if(Mode==Plan.Meal){
         if(Age<145)return; Hunger=10;Joy=Cap(Joy+4);NextMeal=Time+3600;
         Set(Plan.Rest,"刚吃完，坐一会儿。");return;
       }
       if(Mode==Plan.Nap&&((Age<480&&Absent<60)||Energy<62))return;
       if(Mode==Plan.Sulk&&Time<calmBy)return;
       if(Mode==Plan.Sulk){Set(Plan.Rest,"缓过来了，自己歇一歇。");return;}
       if(Energy<=19||Absent>=120||(SleepDebt>66&&!interacting&&Mode!=Plan.Game)){Set(Plan.Nap,Absent>0?"你离开了一阵，它也眯一会儿。":SleepDebt>66?"忙了几轮，喝水也解不了困。":"精力太低，先小睡。");return;}
       if(Mode==Plan.Nap&&Absent>0)return;
       if(Mode==Plan.Nap){SleepDebt=Math.Min(11,SleepDebt);Set(Plan.Rest,"睡醒了，伸个懒腰。");return;}
       if(interacting)return;
       if(Hunger>77&&Time>=NextMeal){Set(Plan.Meal,"饿了，自己吃点东西，不用你照顾。");return;}
       if(Mode==Plan.Game&&Time<NeedPlayUntil&&Energy>28)return;
       if(Mode==Plan.Game){Set(Plan.Rest,"玩累了，喝点水。等会儿再决定要不要接着干活。");return;}
       if(Mode==Plan.Invite){
          if(Silent||Input==Signal.Away||Age>=55){
             Skipped++;Set(Silent||Input==Signal.Away?Plan.Rest:Plan.Solo,"没有等到回球，自己安排休息。不用等你回来。");
          }
          return;
       }
       if(Mode==Plan.Solo&&Age<154)return;
       if(Mode==Plan.Solo){Set(Plan.Rest,"自己玩够了，先歇一会儿。");return;}
       if(Mode==Plan.Rest&&(Age<225||Load>22||Energy<48))return;
       if(Mode==Plan.Rest){Set(Plan.Free,"精力恢复了，重新看看你在做什么。");QuietUntil=Math.Max(QuietUntil,Time+16);return;}
       if(Energy<29||Load>=76){Set(Plan.Rest,"太累了，不再勉强自己。");return;}
       if((Mode==Plan.Work||Mode==Plan.Fade)&&!Working){
          if(Load>=32||Run>14*60)Set(Plan.Rest,"你停了下来，我也放下手头的事。");
          else Set(Plan.Free,"工作信号减弱了，先自己翻翻书。");
          return;
       }
       if(Working&&Load>=tolerance&&Mode==Plan.Work){Set(Plan.Fade,"连续陪工累积了疲劳，手上的活慢下来了。");return;}
       if(Mode==Plan.Fade&&Age>180){
         bool canOffer=!Silent&&Time>=NextOffer&&Want>=whenToPlay&&Energy>39&&Time>=QuietUntil;
         if(canOffer)Set(Plan.Invite,"想换换脑子，把球滚过来，等你回应。");
         else Set(Plan.Rest,"这会儿更想自己安静地歇一会儿。");
         return;
       }
       if(Mode==Plan.Free&&Working&&Time>QuietUntil){Set(Plan.Work,"工作信号持续稳定，开始陪工。");return;}
       if(Mode==Plan.Free&&!Working&&Input!=Signal.Away&&Age>690&&Want>=30&&Time>=NextOffer&&!Silent){
          NextOffer=Time+2400;Set(Plan.Solo,"有点无聊，自己找球玩。");
       }
    }
    public void MeetBall(){
       if(Deep||Energy<=19||Mode==Plan.Sulk||Mode==Plan.Meal||Mode==Plan.Nap)return;
       LastGame="和你玩球";Catches++;Want=Cap(Want-14);Joy=Cap(Joy+7);Load=Cap(Load-7);Energy=Cap(Energy-1.5);funUntil=Time+1080;
       preferred=Math.Min(4,preferred+1);
       NeedPlayUntil=Time+65+preferred*12;NextOffer=Time+2100;
       Set(Plan.Game,"球真的传到手里了。心情好转，活动也会消耗体力。");Log("接住第 "+Catches+" 球");
    }
    public void Comfort(double dt){
       if(Deep||Mode==Plan.Nap||Mode==Plan.Meal)return;
       if(Mode==Plan.Sulk)calmBy-=dt*37;
       if(Time>=nextReward){
         Load=Cap(Load-2.0*dt);Joy=Cap(Joy+2.4*dt);Want=Cap(Want-1.85*dt);
         if(Load<1&&Joy>98)nextReward=Time+15;
       }
       QuietUntil=Math.Max(QuietUntil,Time+40);
       if(Mode==Plan.Invite||Mode==Plan.Fade&&Load<tolerance-4){Set(Plan.Rest,"被安抚了一会儿，先一起歇歇。");}
    }
    public void Toss(double speed){
       if(Deep||Mode==Plan.Nap||Mode==Plan.Meal)return;
       if(speed<510)return;
       Throws=Time-lastThrow<180?Throws+1:1;lastThrow=Time;
       if(Throws<2)return;
       Joy=Cap(Joy-11);Load=Cap(Load+5);calmBy=Time+149;
       Set(Plan.Sulk,"短时间里被用力抛了几次。轻轻摸一会儿就能安抚，也能自己恢复。");
    }
 }
}
