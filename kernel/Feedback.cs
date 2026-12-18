using System;
namespace LuluLife {
 public partial class Court {
    public enum Reaction {None,Cheer,Rematch,Sad,Relieved}
    public Reaction Outcome;
    public int LossRun,WinRun;
    public double RoundLength,LastEffort;
    public double ElapsedResult {get{return Math.Max(0,RoundLength-Round);}}
    public bool CanSoothe {get{return Round>.56&&(Outcome==Reaction.Sad||Outcome==Reaction.Rematch);}}
    public double Slack {get{return Round<=0?0:Math.Min(1,Math.Min(ElapsedResult/.24,Round/.39));}}
    public bool Cheering {get{return Round>0&&Outcome==Reaction.Cheer;}}
    double struggle,upsetPetting,endX,endY,endHip,relievedAt,lastMatch=-1000;
    public string TugTip {
      get{
        if(CanSoothe)return "按住头顶来回摸几下，可以哄哄它。等一会儿它也会自己缓过来。";
        if(Outcome==Reaction.Relieved)return "它放松下来了。等它把绳子捡起来，就可以继续了。";
        if(Outcome==Reaction.Cheer)return "噜噜赢了这局。等它庆祝完，再拉右边的绳环。";
        return "下一局准备好了，等它握住绳子再拉。";
      }
    }
    public string TugLine {
      get{
        switch(Outcome){
          case Reaction.Cheer:return WinRun>=2?"嘿嘿，又是我赢！":ElapsedResult<1.6?"我赢啦！":"看，我也很有力气。";
          case Reaction.Relieved:return "好啦，我没事了。";
          case Reaction.Rematch:return LastEffort>.46?"明明就差那么一点点……再来！":"这局不算，我还没站稳呢！";
          case Reaction.Sad:return LossRun>1?"怎么又没拉过你呀……":"胳膊有点酸了……";
          default:return Result;
        }
      }
    }
    void RecordStruggle(double dt){
      struggle=Clip(struggle+dt*Tension*(.52+Power),0,5);
    }
    void FinishTug(bool humanWon){
       if(M.Time-lastMatch>600){WinRun=0;LossRun=0;}
       lastMatch=M.Time;
       if(humanWon){Won++;WinRun=0;LossRun++;}else{Lost++;LossRun=0;WinRun++;}
       LastEffort=struggle;struggle=0;
       bool weary=M.Energy<=44||M.Load>=56||M.Joy<47||LastEffort>2.7;
       Outcome=!humanWon?Reaction.Cheer:LossRun>=2||weary?Reaction.Sad:Reaction.Rematch;
       Result=humanWon?"你拉赢了":"噜噜拉赢了";
       string reason,after; double joy,load;
       if(Outcome==Reaction.Cheer){
          reason="小短腿蹦了两下，心情一下子好了。";after="赢的那一局，我还记得呢。";joy=7;load=-4;
       }else if(Outcome==Reaction.Sad){
          reason=LossRun>1?"又输了一局，耳朵都垂下来了。":"有点累了，想靠一会儿。";
          after="刚才没拉过你，先让我歇一歇。";joy=-3;load=1.4;
       }else{
          reason="抱着胳膊不肯走，还想赢回来。";after="刚才就差一点，下次我会抓紧的。";joy=-.85;load=-2;
       }
       M.React("拔河",reason,joy,load,1.8+Math.Min(2,LastEffort*.45),true);
       M.TugThought(after);M.Log(Outcome==Reaction.Cheer?"噜噜赢了，蹦起来了":Outcome==Reaction.Sad?"噜噜垂下了耳朵":"噜噜不服，想再来");
       Round=RoundLength=Outcome==Reaction.Sad?5.6:Outcome==Reaction.Rematch?4.65:4.0;
       endX=HX;endY=HY;endHip=182+Contest*.87;
       upsetPetting=0;Drag=0;started=false;lastToy=Now;Pull=0;drive=0;TryTime=0;
    }
    void PetAfterLoss(double x,double y){
       double dist=Math.Abs(x-oldX);
       double t=Clip(Now-stamp,.008,.12);
       bool inside=CanSoothe&&Math.Abs(x-X)<68&&Math.Abs(y-Y+158)<41;
       pending=inside;
       if(inside&&dist/t<1600&&Math.Abs(oldX-X)<70&&Math.Abs(oldY-Y+158)<42){
         double travel=Math.Min(12,dist);
         Stroke=Clip(Stroke+.008*travel,0,1);
         upsetPetting+=travel;
         if(upsetPetting>=112&&Now-takeTime>.36&&ElapsedResult>.58){
           relievedAt=ElapsedResult;Outcome=Reaction.Relieved;M.Reassured();
           Round=Math.Max(1.72,Math.Min(2.25,Round));RoundLength=relievedAt+Round;
         }
       }
       vx=(x-oldX)/t;oldX=x;oldY=y;stamp=lastToy=Now;
    }
    static double Ease(double t){t=Clip(t,0,1);return t*t*(3-2*t);}
    static double Hop(double t,double from,double to){
       double q=Clip((t-from)/(to-from),0,1);return 4*q*(1-q);
    }
    void PlayReaction(double dt){
       Round=Math.Max(0,Round-dt);double t=ElapsedResult;
       double settle=Ease(t/.36),reset=Ease(1-Round/.78);
       if(Drag==5&&Now-stamp>.1)Stroke=Go(Stroke,0,dt*3.3);
       PetAngle=Go(PetAngle,0,dt*1.7);
       Tension=Go(Tension,0,dt*5);Power=Go(Power,0,dt*4);
       HX=endX+(480-endX)*settle-22*reset;
       HY=endY+(293-endY)*settle-23*reset;
       X=endHip+(182-endHip)*reset;Contest=(Won+Lost>0?(Outcome==Reaction.Cheer?-69:69):0)*(1-reset);
       Y=Floor;
       if(Outcome==Reaction.Cheer){
          double high=(.63+.37*M.Activity)*(WinRun>=2?1.08:1);
          Y-=high*(52*Hop(t,.29,.75)+31*Hop(t,.81,1.175));
       }
       if(Round<=0){
         if(Drag==5)DropToy(true);
         GripReset();Power=0;Outcome=Reaction.None;HX=goalX=458;HY=goalY=270;Contest=0;
       }
    }
    void TugPose(){
       double t=ElapsedResult;
       if(Outcome==Reaction.Relieved){
         double p=t-relievedAt;
         Pose="beam";Frame=ClipFrame(5+Ease(p/.6)*14*Ease(Round/.57),1,20);
       }else if(t<.15){
         Pose="stretcharm";Frame=ClipFrame(46+80*t,46,58);
       }else if(Round<.32){
         Pose="stretcharm";Frame=ClipFrame(15+(1-Round/.32)*35,15,50);
       }else if(Outcome==Reaction.Cheer){
         if(t<1.51){Pose="jump";Frame=ClipFrame(10+(t-.15)*22,10,40);}
         else{Pose=WinRun>=2?"proud":"clap";Frame=ClipFrame(11+(t-1.51)*33,11,84);}
       }else if(Outcome==Reaction.Rematch){
         Pose="grump";Frame=ClipFrame(11+(t-.15)*19,11,91);
       }else{
         Pose="pout";Frame=ClipFrame(t<1.1?8+16*t:Round<1.62?55-(Round-.32)*18:29+4*Math.Sin(t*2.6),8,55);
       }
    }
 }
}
