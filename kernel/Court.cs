using System.Collections.Generic;
using System;
namespace LuluLife {
 public partial class Court {
    public readonly Mind M;
    readonly Art art;
    public const double Floor=326,Scale=1.23,Radius=22,Width=656;
    public double FieldLeft,FieldRight=Width,Ceiling;
    // DropLimit is the bottom of the usable monitor. Floor is the current play height.
    public double DropLimit=Floor;
    double SideInset {get{return DesktopToy?102:63;}}
    double Headroom {get{return DesktopToy?192*Scale:214;}}
    public bool FreeThrow=true;
    public bool DesktopToy;double laughUntil;
    public double X=206,Y=Floor,V,Vy,Turn,Reach,Lean,Bx=478,By=Floor-Radius,Bv,Bvy,Angle,PetAngle,Now,Touch,Stroke,Air,Stride,Hold,RollAge;
    public int Drag,Frame,Returned;
    public string Pose="blink";
    public bool Flip;
    public enum BallState {Waiting,Held,Thrown,Gather,Caught,Roll,Return}
    public BallState Ball;
    double dx,dy,startX,startY,oldX,oldY,stamp,vx,vy,takeTime,actStart,restUntil,disableRoll,joinX,joinY,hitSign,landing=-10,landPower,aimHop;
    int seen=-1,shot;readonly Random rnd=new Random(419);bool fetching; double offerNudge=-10,offerSide=1; string chosen="blink";bool pending;
    public Court(Art a,Mind brain){M=brain;art=a;}
    public static double Clip(double v,double lo,double hi){return Math.Max(lo,Math.Min(hi,v));}
    static double Go(double a,double b,double dx){return a+Clip(b-a,-dx,dx);}
    static double Hyp(double x,double y){return Math.Sqrt(x*x+y*y);}
    public bool Sleeping {get{return M.Deep||M.Mode==Plan.Nap;}}
    bool OwnTask {get{return Sleeping||M.Mode==Plan.Meal||M.Mode==Plan.Sulk;}}
    public bool CanTouch {get{return !OwnTask && !M.Deep;}}
    public bool Interacting {get{return ActiveToy||Drag>0||Ball==BallState.Gather||Ball==BallState.Caught||Air>0;}}
    public string Status {
     get{
      if(Sleeping)return M.Name;
      if(Toy!=0)return ToyName+" · "+ToyStatus;
      if(Drag==2)return Hold>.8?"安心窝着":"被你抱起来";
      if(Stroke>.12)return "正在被摸头";
      if(Ball==BallState.Caught)return "接住了，抱一会儿";
      if(Air>0)return "在半空中";
      if(Drag==1&&CanTouch)return "盯着薄荷球";
      return M.Name;
     }
    }
    public void PushBall(double anchor){
       End(true);UseToy(0);offerNudge=-10;
       X=Clip(anchor,FieldLeft+62,FieldRight-62);Y=Floor;
       double side=X<(FieldLeft+FieldRight)/2?1:-1;
       Bx=X+side*106;By=Floor-Radius;Release(BallState.Waiting,0,0);
       Air=V=Vy=Turn=Lean=Reach=Stroke=Hold=0;
       M.Mode=Plan.Invite;M.Since=M.Time;M.Silent=false;M.Serial++;
       disableRoll=0;seen=-1;Advance(0);
    }
    public void StopOffering(bool playAlone){
       fetching=false;offerNudge=-10;M.Mode=playAlone?Plan.Solo:Plan.Free;M.Since=M.Time;M.Serial++;
    }
    public void Begin(double x,double y,bool onBody=false){
      if(Drag!=0)return;
      if(Toy!=0){StartToy(x,y);return;}
      double delta=Hyp(x-Bx,y-By);
      if(delta<=Radius+9&&!Sleeping){
        Drag=1;fetching=false;Ball=BallState.Held;Bv=Bvy=0;dx=Bx-x;dy=By-y;
      }else if(onBody||Hyp((x-X)/76,(y-Y+103)/110)<=1.03){
        Drag=3;dx=X-x;dy=Y-y;pending=!Sleeping&&y<Y-117;
        V=Vy=Turn=Reach=Lean=0;Air=0;Hold=0;
        if(Ball==BallState.Caught||Ball==BallState.Gather){Release(BallState.Return,130,-100);}
      }else return;
      rubLocked=false;takeTime=Now;startX=oldX=x;startY=oldY=y;stamp=Now;vx=vy=0;
    }
    public void Move(double x,double y){
      if(Drag==0)return;
      if(Toy!=0){MoveToy(x,y);return;}
      double t=Clip(Now-stamp,.008,.12),a=x-oldX,b=y-oldY;
      if(Math.Abs(a)+Math.Abs(b)<.05)return;
      double w=1-Math.Exp(-t*25);vx+=w*(a/t-vx);vy+=w*(b/t-vy);
      if(Drag==3){
         // A stroke can turn into a pickup without releasing the button.
         if(pending&&Math.Abs(y-startY)<(rubLocked?36:25)&&Math.Abs(x-X)<(rubLocked?74:71)){
            if(Math.Abs(x-startX)>11)rubLocked=true;
            if(Hyp(a,b)/t<1450){double amount=Math.Min(Math.Abs(a),16);Stroke=Clip(Stroke+amount*.0061,0,1);}
         }else if(Hyp(x-startX,y-startY)>6){Drag=2;pending=rubLocked=false;Stroke=HandFade=Hold=0;}
      }
      if(Drag==2){X=Clip(x+dx,FieldLeft+SideInset,FieldRight-SideInset);Y=Clip(y+dy,Ceiling+Headroom,DropLimit);}
      if(Drag==1){Bx=Clip(x+dx,FieldLeft+Radius,FieldRight-Radius);By=Clip(y+dy,Ceiling+Radius,DropLimit-Radius);Angle+=a/Radius;}
      stamp=Now;oldX=x;oldY=y;
    }
    // Change the origin only after release. All pointer deltas stay in one frame of reference.
    public void Rebase(double shift){
       if(Drag==2){
          Y=Floor;
          // Resting ball comes along, airborne ball keeps its screen position until it lands.
          if(Ball==BallState.Waiting)By=Floor-Radius;
          else By=Clip(By-shift,Ceiling+Radius,Floor-Radius);
       }else if(Drag==1){
          By=Floor-Radius;
          Y-=shift;Air=1;Vy=0;
       }
    }
    public void End(bool cancel){
      if(Toy!=0){DropToy(cancel);return;}
      double speed=cancel?0:Clip(1-(Now-stamp)/.13,0,1);
      if(Drag==1){
         double factor=Math.Min(1,1020/Math.Max(1,Hyp(vx,vy)));
         Release(BallState.Thrown,vx*speed*factor,vy*speed*factor);
         disableRoll=Now+4;
      }else if(Drag==2||Drag==3){
         if(Drag==2&&FreeThrow){
            V=Clip(vx*speed*.72,-700,700);Vy=Clip(vy*speed*.60,-370,510);
            if(!Sleeping)M.Toss(Hyp(vx,vy)*speed);
         }
         if(Y>=Floor-1&&Math.Abs(V)>330&&!Sleeping)Vy=Math.Min(Vy,-Math.Abs(V)*.32);
         if(Y<Floor||Math.Abs(V)>25||Vy<0){Air=2;}else V=Vy=0;
         Hold=0;
      }
      Drag=0;pending=false;rubLocked=false;
    }
    public void Release(BallState s,double v,double h){Ball=s;RollAge=0;Bv=v;Bvy=h;}
    void Roll(){
       if(Drag!=0||Now<disableRoll||Ball!=BallState.Waiting||M.Silent&&M.Mode==Plan.Invite)return;
       Release(BallState.Roll,offerSide*268,-118);
    }
    string Pick(){
      string[] options;
      switch(M.Mode){
       case Plan.Work: options=new[]{"desk","notes","hmm","paper","desk","read"};break;
       case Plan.Fade: options=new[]{"rub","doze","stretch","slump"};break;
       case Plan.Invite: options=new[]{"glance","wait","swayhead","glance"};break;
       case Plan.Solo: options=new[]{"wait","swayhead","blink"};break;
       case Plan.Game: options=new[]{"beam","phew","glance"};break;
       case Plan.Meal:return "rice";
       case Plan.Rest:options=new[]{"drink","slump","phew","mug","calm"};break;
       case Plan.Nap:return "snooze";
       case Plan.Night:return "pillow";
       case Plan.Sulk:options=new[]{"grump","glance","grump"};break;
       default:options=new[]{"blink","read","toy","calm","glance","hmm"};break;
      }
      if(shot++==0)return options[0];
      var possible=new List<string>(options);possible.RemoveAll(v=>v==chosen);
      if(M.Mode==Plan.Work&&M.Load>=32)possible.Add("hmm");
      if(M.Mode==Plan.Rest&&M.Energy<34)possible.Add("doze");
      return possible.Count==0?options[0]:possible[rnd.Next(possible.Count)];
    }
    void Settle(){
      chosen=Pick();actStart=Now;
      double hold=(M.Mode==Plan.Work?8:M.Mode==Plan.Night||M.Mode==Plan.Nap?54:M.Mode==Plan.Invite?3:4);
      restUntil=Now+art.Clips[chosen].Duration+hold;
    }
    public void Advance(double delta){
      double dt=Math.Min(.12,Math.Max(0,delta));
      if(Toy!=0&&Toy!=5&&(!CanTouch||M.Energy<=20||!DesktopToy&&Now-lastToy>55&&Drag==0))UseToy(0);
      if(seen!=M.Serial){
         seen=M.Serial;shot=0;Settle();
         fetching=Toy==0&&M.Mode==Plan.Invite&&Ball==BallState.Waiting&&Drag==0;
         if(Sleeping){
            if(Ball==BallState.Caught||Ball==BallState.Gather)Release(BallState.Return,60,0);
            V=Turn=Lean=Reach=0;Stroke=0;
         }
      }
      if(Now>=restUntil)Settle();
      int count=Math.Max(1,(int)Math.Ceiling(dt*180));for(int j=0;j<count;j++)Physics(dt/count);
      if(Toy==0)Choose();else ToyPose();
    }
    void Physics(double dt){
      Now+=dt;RollAge+=dt;
      HandFade=Go(HandFade,(Drag==3||Drag==5)&&pending&&Stroke>.03&&!Sleeping&&Math.Abs(oldX-X)<74&&Math.Abs(oldY-startY)<36?1:0,dt*9);
      if((Drag==3||Drag==5)&&pending){HandX=Clip(oldX,X-48,X+48);HandY=Y-156+Math.Abs(HandX-X)*.065;HandSlope=Go(HandSlope,Clip(vx/520,-1,1),dt*7);}
      if(Toy!=0){PlayStep(dt);return;}
      if(Drag==2){
         Hold=(Now-stamp>.16&&Math.Abs(Y-Floor)>24)?Math.Min(40,Hold+dt):0;
         if(Hold>.55)M.Comfort(dt);
         PetAngle=Go(PetAngle,Sleeping?0:Clip(vx*.00024,-.19,.19)*Clip(1-(Now-stamp)/.16,0,1),dt*2);
      }else if(Air>0){
         Vy+=1520*dt;Y+=Vy*dt;X+=V*dt;
         PetAngle=Go(PetAngle,0,dt*2.5);
         if(X<FieldLeft+SideInset||X>FieldRight-SideInset){V*=-.34;X=Clip(X,FieldLeft+SideInset,FieldRight-SideInset);}
         if(Y<Ceiling+Headroom){Y=Ceiling+Headroom;Vy=Math.Abs(Vy)*.12;}
         if(Y>=Floor){laughUntil=0;if(Air==2&&Vy>340&&!Sleeping&&FreeThrow&&M.Mode!=Plan.Sulk&&M.Energy>28){laughUntil=Now+1.78;}landPower=Clip(Math.Abs(Vy)/480,.28,1);Y=Floor;landing=Now;Vy=0;Air=0;V*=.15;}
      }else{
         PetAngle=Go(PetAngle,0,dt*1.7);
         if(Drag==3&&!pending&&!Sleeping&&Now-takeTime>.75)M.Comfort(dt*.55);
         if(Drag==3&&pending&&Math.Abs(oldY-startY)<36&&Math.Abs(oldX-X)<74&&Stroke>.04&&Now-stamp<.24)M.Comfort(dt*Stroke);
      }
      Stroke=Math.Max(0,Stroke-dt*(Drag==3?.33:1.6));
      if(Ball==BallState.Gather){
         double progress=Clip(RollAge/.086,0,1);
         Bx=joinX+(X-joinX)*progress;By=joinY+(Y-49*Scale-joinY)*progress;
         if(progress>=1){
           if(CanTouch){Release(BallState.Caught,0,0);M.MeetBall();Returned++;}
           else Release(BallState.Return,80,-50);
         }
         return;
      }
      if(Ball==BallState.Caught){
         Bx=X;By=Y-Scale*(RollAge>1?64:42);
         if(RollAge>1.23){
          double direction=X-FieldLeft<205?1:FieldRight-X<205?-1:hitSign;
          Bx=X;By=Y-87*Scale;
          Release(BallState.Return,direction*(198+64*M.Activity),-300-55*M.Activity);
         }
         return;
      }
      if(Ball!=BallState.Held&&Ball!=BallState.Waiting){
         Bvy+=1390*dt;By+=Bvy*dt;Bx+=Bv*dt;Angle+=Bv*dt/Radius;
         if(By<Ceiling+Radius){By=Ceiling+Radius;Bvy=Math.Abs(Bvy)*.57;}
         if(Bx<FieldLeft+Radius||Bx>FieldRight-Radius){Bx=Clip(Bx,FieldLeft+Radius,FieldRight-Radius);Bv*=-.64;}
         if(By>=Floor-Radius){
           By=Floor-Radius;Bvy=Bvy>76?-Bvy*.56:0;
           if(Bvy==0)Bv*=Math.Exp(-dt*(Ball==BallState.Roll?1.09:3.6));else Bv*=.92;
           if(Math.Abs(Bv)<5&&Bvy==0)Release(BallState.Waiting,0,0);
         }
      }
      if(Drag>1||Air>0||!CanTouch){if(!CanTouch)V=Turn=Lean=Reach=0;return;}
      if(offerNudge>=0&&Now-offerNudge<.60&&M.Mode==Plan.Invite){
         if(Now-offerNudge>=.30&&Ball==BallState.Waiting){Roll();disableRoll=Now+3;}
         return;
      }
      bool solo=M.Mode==Plan.Solo;
      bool interest=Ball==BallState.Thrown||Drag==1||((solo||fetching)&&Ball==BallState.Waiting);
      double dest=Bx+(Ball==BallState.Thrown?Bv*.098:0),dist=dest-X;
      double gap=Ball==BallState.Held?58:solo||fetching?52:12;
      double max=309*M.Activity;
      double desired=interest?Clip(Math.Sign(dist)*Math.Max(0,Math.Abs(dist)-gap)*6,-max,max):0;
      V=Go(V,desired,dt*1790*M.Activity);
      double nx=Clip(X+V*dt,FieldLeft+SideInset,FieldRight-SideInset);if(Math.Abs(nx-X)<.00001)V=0;
      Stride=(Stride+Math.Abs(nx-X)/192)%1;X=nx;
      Turn=Go(Turn,Clip(V/60,-1,1),dt*6.7);
      if(fetching&&Math.Abs(X-Bx)<56&&Ball==BallState.Waiting&&Now>disableRoll){
         fetching=false;offerSide=Bx>X?1:-1;offerNudge=Now;V=Turn=Reach=Lean=0;
      }
      if(solo&&Math.Abs(X-Bx)<61&&Ball==BallState.Waiting&&Now>disableRoll){
         Release(BallState.Roll,(X<(FieldLeft+FieldRight)*.5?1:-1)*217,-271);disableRoll=Now+2.6;
      }
      double d=Bx-X,alt=Floor-By;
      bool near=Math.Abs(d)<90;
      Reach=Go(Reach,near&&interest?Clip((alt-57)/100,0,1):0,dt*6);
      Lean=Go(Lean,near&&interest&&alt<57?Clip(d/59,-1,1):0,dt*6);
      if(near&&alt>178&&Drag==1&&Now>aimHop&&M.Energy>36){aimHop=Now+1.7;Air=1;Vy=-336;}
      if(Ball==BallState.Thrown&&RollAge>.024&&Hyp(d/41,(By-Y+49*Scale)/35)<=1){
         hitSign=d>=0?1:-1;joinX=Bx;joinY=By;V=Turn=Reach=Lean=0;Release(BallState.Gather,0,0);
      }
    }
    public double CuddleAge {
     get{
       if(Sleeping||Toy!=0)return -1;
       if(Drag==2&&Hold>.50)return Hold-.50;
       if(Drag==3&&!pending&&Now-takeTime>.48)return Now-takeTime-.48;
       return -1;
     }
    }
    void Choose(){
      Flip=false;
      if(Sleeping){Pose=chosen;Frame=art.Clips[Pose].Frame(Now-actStart,54);return;}
      if(offerNudge>=0&&Now-offerNudge<.60&&M.Mode==Plan.Invite&&Drag==0){
        Pose="pocket";Flip=offerSide>0;Frame=13+(int)Math.Round(11*Math.Sin(Math.PI*(Now-offerNudge)/.6));return;
      }
      if(Drag==2||Air>0){
        if(CuddleAge>=0){Pose="heart";Frame=Cuddle.HeartIndex(CuddleAge);}
        else{Pose="lift";Frame=20+(int)((Now-takeTime)*20)%50;}
      }else if(CuddleAge>=0){Pose="heart";Frame=Cuddle.HeartIndex(CuddleAge);}
      else if(Drag==3&&pending&&Stroke>.04){Pose="blink";Frame=55+(int)(9*Stroke);}
      else if(Ball==BallState.Caught){Pose="juggle";Frame=RollAge<.32?16+(int)(RollAge*22):RollAge<1?23+(int)((RollAge-.32)*8):Math.Min(33,29+(int)((RollAge-1)*22));}
      else if(Ball==BallState.Gather||Ball==BallState.Return&&RollAge<.45){Pose="arms";Frame=Ball==BallState.Gather?18:25-(int)(RollAge*32);}
      else if(lander()){Pose="jump";Frame=9+(int)Math.Round(5*landPower*Math.Sin(Math.PI*(Now-landing)/.4));}
      else if(Drag==0&&Now<laughUntil){Pose="soft";Frame=Cuddle.SmileFrame(Now-landing-.4);}
      else if(Math.Abs(Turn)>.09){Pose="walk";Flip=Turn>0;Frame=Math.Abs(Turn)<.92?(int)Math.Round(14*Math.Abs(Turn)):21+(int)(Stride*53);}
      else if(Reach>.078){Pose="lift";Frame=10+(int)Math.Round(Reach*14);}
      else if(Math.Abs(Lean)>.12){Pose="swayhead";Flip=Lean<0;Frame=13+(int)(Math.Abs(Lean)*19);}
      else {Pose=chosen;Frame=art.Clips[chosen].Frame(Now-actStart,Math.Max(0,restUntil-actStart-art.Clips[chosen].Duration));}
    }
    bool lander(){return Now-landing<.4;}
 }
}
