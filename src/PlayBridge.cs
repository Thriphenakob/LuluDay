using System;
namespace LuluLife {
 public partial class Memory {
   public string PlayMemory="";
   public double PlayMemoryUntil;
   public bool OriginalPower;
 }
 public partial class Life {
   public bool AvailableForPlay {get{return !Timed&&!M.Sleeping&&!Away&&!NightOffDuty;}}
   public bool PlayVoice {get{return AvailableForPlay&&!M.Quiet&&M.Voice>0;}}
 }
 // The existing companion owns the clock, food, fatigue, history and timers.
 // Apply only changes due to the toy, not a second copy of natural metabolism.
 public sealed partial class PlayBridge {
    public readonly Life L;
    public readonly Mind B;
    public readonly Court C;
    Memory M{get{return L.M;}}
    double preJoy,preFood,preRest,preLoad,preWant;
    void MarkEvents(){preJoy=B.Joy;preFood=B.Hunger;preRest=B.Energy;preLoad=B.Load;preWant=B.Want;}
    void CommitEvents(){
       if(M.DailyLife&&(B.Joy!=preJoy||B.Hunger!=preFood||B.Energy!=preRest||B.Load!=preLoad||B.Want!=preWant)){
          M.Mood=Life.Clamp(M.Mood+(B.Joy-preJoy));M.Food=Life.Clamp(M.Food+(preFood-B.Hunger));
          M.Rest=Life.Clamp(M.Rest+(B.Energy-preRest));M.Strain=Life.Clamp(M.Strain+(B.Load-preLoad));
          M.Attention=Life.Clamp(M.Attention+(B.Want-preWant));L.Dirty=true;
       }
       MarkEvents();
    }
    double clockAt=-1,lastSpoken=-999,nextPet,lastGameAt;
    int catches,misses,treats,swings;
    Court.Reaction reaction;
    bool laughing,sulking;
    public bool Inviting,Alone;
    public string LastKey="";
    public string Bubble {get{return L.PlayVoice&&L.Now<L.SpeechEnd?L.Speech:"";}}
    public PlayBridge(Life l){
       L=l;B=new Mind(247);C=new Court(l.Art,B);C.SetClassic(l.M.OriginalPower);
       SyncIn();MarkEvents();clockAt=L.Now;
    }
    void SyncIn(){
       B.Joy=M.Mood;B.Energy=M.Rest;B.Load=M.Strain;B.Want=M.Attention;B.Hunger=100-M.Food;
       B.Silent=!Inviting;
    }
    void PassTime(double dt){
       if(dt>0)B.Advance(Math.Min(3600,dt),Signal.Own,false,true);
    }
    public void Begin(){
       given=false;Inviting=Alone=false;L.Art.UseCachedFrames(true);
       PassTime(Math.Max(0,L.Now-clockAt));clockAt=L.Now;
       L.Cancel();L.Play("blink");SyncIn();
       C.End(true);C.UseToy(0);C.Advance(0);MarkEvents();
       if(B.Misses==0&&misses>0&&(LastKey=="playHuff"||LastKey=="playPout"||LastKey=="playMiss"))M.PlayMemoryUntil=0;
       misses=B.Misses;reaction=C.Outcome;laughing=false;
       LastKey="";lastGameAt=-1;
    }
    public void Invite(double anchor){
       Inviting=true;Alone=false;C.PushBall(anchor);
       if(L.PlayVoice&&L.CanChat())L.Chat("playRequest");
    }
    public void Accepted(){
       if(!Inviting)return;
       Inviting=Alone=false;C.StopOffering(false);L.SpeechEnd=0;
    }
    public void Independent(){
       if(!Inviting||Alone)return;
       Alone=true;C.StopOffering(true);L.SpeechEnd=0;
    }
    public void Select(int n){
       Accepted();
       if(!C.UseToy(n))return;
       if(n==5){C.Dish=L.SurpriseDish();given=false;}
       L.SpeechEnd=0;LastKey="";reaction=C.Outcome;misses=B.Misses;laughing=false;
       if(n==5&&L.PlayVoice)L.Speak(C.Dish=="rice"?"一大碗白米饭！递给我好不好？":"西瓜！我想咬一口。",3.6);
    }
    public void Level(){
       C.SetClassic(!C.ClassicTug);M.OriginalPower=C.ClassicTug;L.Dirty=true;
    }
    void Tell(string key,bool important){
       if(!L.AvailableForPlay)return;
       string phrase=L.Line(key);
       LastKey=key;lastGameAt=L.Now;
       if(key=="playHuff"||key=="playTugSad"||key=="playSlow")M.NeedsComfortUntil=L.Now+330;
       if(key=="playBetter"||key=="playPet"||key=="playOkay")M.NeedsComfortUntil=0;
       M.PlayMemory=phrase;
       M.PlayMemoryUntil=L.Now+((key=="playHuff"||key=="playPout"||key=="playMiss")?15:220);
       L.Dirty=true;
       if(!L.PlayVoice)return;
       // These short replies are direct responses, not an autonomous invitation.
       if(!important&&L.Now-lastSpoken<Math.Max(4,11-M.Voice))return;
       L.Speak(phrase,important?3.25:2.6);lastSpoken=L.Now;
    }
    void Notice(){
       if(C.Outcome!=reaction){
         reaction=C.Outcome;
         if(reaction==Court.Reaction.Cheer)Tell("playTugWin",true);
         if(reaction==Court.Reaction.Rematch)Tell("playTugMore",true);
         if(reaction==Court.Reaction.Sad)Tell("playTugSad",true);
         if(reaction==Court.Reaction.Relieved)Tell("playBetter",true);
       }
       if(B.Misses!=misses){
          if(B.Misses==0&&B.Snacks==treats&&(LastKey=="playHuff"||LastKey=="playMiss"||LastKey=="playPout")){
             LastKey="";M.PlayMemoryUntil=0;L.Dirty=true;
          }
          misses=B.Misses;
          if(misses>0)Tell(misses==1?"playMiss":misses==2?"playPout":"playHuff",misses>1);
       }
       if(B.Snacks>treats){
          treats=B.Snacks;M.LastSnack=M.LastIce=L.Now;L.Dirty=true;
          Tell(B.MadeUp?"playOkay":"playBite",true);
       }
       if(B.Catches>catches){catches=B.Catches;Tell("playCaught",false);}
       if(C.Amused>.26&&!laughing){Tell("playTickle",false);laughing=true;}
       if(C.Amused<.04)laughing=false;
       if(C.Swings>swings){swings=C.Swings;if(swings%4==1)Tell("playSwing",false);}
       if(C.Stroke>.7&&C.Drag==3&&L.Now>=nextPet){Tell("playPet",false);nextPet=L.Now+60;}
       if(B.Mode==Plan.Sulk&&!sulking)Tell("playSlow",true);
       sulking=B.Mode==Plan.Sulk;
    }
    public void Advance(double dt){
       CommitEvents();PassTime(L.Now-clockAt);clockAt=L.Now;
       SyncIn();
       MarkEvents();C.Advance(dt);CommitEvents();Notice();CreditFood();
    }
    public void Finish(){
       Accepted();L.Art.UseCachedFrames(false);
       C.End(true);CommitEvents();Notice();C.UseToy(0);
       if(!L.AvailableForPlay){L.SpeechEnd=0;L.Idle();return;}
       if(given){given=false;L.Schedule();return;}
       if(!L.PlayVoice)L.SpeechEnd=0;
       if(lastGameAt>0&&L.Now-lastGameAt<10){
          string pose=LastKey=="playHuff"||LastKey=="playTugMore"?"grump":
             LastKey=="playTugSad"||LastKey=="playPout"?"pout":
             LastKey=="playSlow"?"slump":LastKey=="playTugWin"?"proud":"beam";
          L.Play(pose,"",.6);
       }else L.Idle();
       L.Schedule();
    }
 }
}
