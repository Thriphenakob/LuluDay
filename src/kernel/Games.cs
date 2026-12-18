using System;
namespace LuluLife {
 public partial class Court {
    // Toy choice only places a prop. Only contact and motion can affect the pet.
    public int Toy,Won,Lost,Swings,Turns;
    public int Tease {get{return M.Misses;}}
    public bool Upset {get{return M.IceCross;}}
    public bool Pouting {get{return !Upset&&Tease==2&&M.Time-M.LastMiss<2.35;}}
    public string IceLine{
       get{
          if(Snack>0)return M.MadeUp?"这回真的给我了呀。":"啊呜！草莓尖尖归我啦。";
          if(NoCone)return "让我先吃完这一口。";
          if(Upset)return Contact>.1?"真的给我？不许再拿走啦。":"哼，我才不追了。";
          if(Pouting)return "又差一点……";
          return Tease>0?"这次我可盯紧了。":"是给我的吗？";
       }
    }
    bool missedJump;
    double linger;
    void Withdraw(){
       M.MissIce();Contact=linger=0;nearIce=false;missedJump=false;
    }
    public double HandX,HandY,HandFade,HandSlope;
    bool rubLocked;
    public double HX,HY,Tension,Power,Contest,Round,Pull,Grip,TryTime,Snack,Contact,Amused,Over,AngleS,Omega;
    public bool ClassicTug;
    public void SetClassic(bool value){
       if(Drag!=0||Round>0)return;
       ClassicTug=value;Contest=drive=TryTime=Power=Tension=Pull=struggle=0;Grip=1;
    }
    public double RopeX {get{return X+21;}}
    public double RopeY {get{return Floor-63-Math.Abs(PetAngle)*21;}}
    public bool ActiveToy {get{return Toy>0&&(Drag==4||Snack>0||Round>0||Math.Abs(Omega)+Math.Abs(AngleS)>.07||Amused>.1);}}
    public bool Eating {get{return Snack>0;}}
    public bool NoCone {get{return M.DessertWait>0;}}
    public string Result="";
    double lastToy,localX,localY,startToolX,startToolY,handClock,lastPass,dir,path,drive,quietStep;
    double petHome,goalX,goalY;
    bool started,nearIce,swung,laughed;
    double smileEase,sideEase;
    public string ToyName{get{return Toy==1?"拔河":Toy==2?"抢冰淇淋":Toy==3?"挠痒痒":"推小秋千";}}
    public string ToyStatus{
     get{
        if(Toy==1)return Round>0?Result:Drag==4?(Power>.7?"噜噜正在使劲":"绳子绷紧啦"):"拉住右边的绳环";
        if(Toy==2)return Upset?"抱起胳膊":Pouting?"垂下耳朵":Snack>0?"抢到了，咬一口":NoCone?"正在回味":Contact>0?"就差一点点":Drag==4?"追着甜筒跑":"草莓甜筒";
        if(Toy==3)return Over>.72?"慢一点，要躲啦":Amused>.28?"痒得笑起来":"轻轻扫肚皮";
        return Drag==4?"抓稳小秋千":Math.Abs(Omega)+Math.Abs(AngleS)>.08?"风吹起来啦":"拉开再松手";
     }
    }
    public string Tip{
      get{
        if(Toy==1)return Round>0?TugTip:"拉到右侧虚线附近稳住，或来回拉几次。红旗过右线你赢，过左线噜噜赢。";
        if(Toy==2)return Upset?"它不追了。把甜筒送到嘴边稳住约一秒，或等它自己消气。":Pouting?"扑了两次空，开始委屈了。把甜筒留在嘴边试试。":NoCone?"刚吃过，等一小会儿再给。也可以换个玩具。":"拖着甜筒逗它，靠近嘴边停一会儿才会被抢走。移得快，它会扑空。";
        if(Toy==3)return Over>.72?"让它缓一缓，停手就会慢慢平静。":"按住羽毛或肚皮，在肚子两侧来回扫。碰一下或一直按住都不算，挠太久会躲开。";
        if(Toy==4)return "按住座板或噜噜，向一侧拉开再放手。顺着摆动推得更高，反向托住能慢慢停下。";
        if(Sleeping)return "睡着时拖动不会叫醒它。醒来再玩吧。";
        if(M.Mode==Plan.Sulk)return "它有点不高兴。轻轻来回摸摸头顶，或者等它自己缓过来。";
        if(M.Mode==Plan.Meal)return "先把这顿吃完，等一会儿再玩吧。";
        if(M.Energy<=20)return "有点困了，让它先歇歇。";
        return M.Why;
      }
    }
    public bool UseToy(int id){
       if(id<0||id>5||id!=0&&id!=5&&(!CanTouch||M.Energy<=20))return false;
       if(Toy==id)return true;
       if(Drag!=0)End(true);
       if(Toy==0)petHome=X;
       Toy=id;lastToy=Now;
       Release(BallState.Waiting,0,0);
       V=Vy=Air=Turn=Lean=Reach=Hold=Stroke=HandFade=PetAngle=0;
       Power=Contest=Round=Tension=Pull=TryTime=Snack=Contact=Amused=Over=AngleS=Omega=0;
       drive=dir=path=smileEase=sideEase=linger=0;missedJump=false;started=nearIce=swung=laughed=fetching=false;
       Outcome=Reaction.None;upsetPetting=0;GripReset();Y=Floor;landing=-10;lastPass=Now;quietStep=Now;
       if(id==0){
         X=Clip(petHome,78,Width-78);Bx=X<Width*.5?490:166;By=Floor-Radius;seen=-1;
       }else if(id==1){X=182;HX=458;HY=270;}
       else if(id==2){X=197;HX=494;HY=253;}
       else if(id==3){X=322;HX=461;HY=247;}
       else if(id==5)PlaceFood();
       else {X=328;Y=294;}
       goalX=HX;goalY=HY;return true;
    }
    void GripReset(){Grip=1;Result="";}
    public bool HitToy(double x,double y){
       if(Toy==5)return !Taken&&Hyp((x-HX)/47,(y-HY)/40)<=1;
       if(!CanTouch)return false;
       if(Toy==1)return Round<=0&&Hyp(x-HX,y-HY)<43;
       if(Toy==2)return !NoCone&&!Eating&&Hyp((x-HX)/39,(y-HY)/64)<1;
       if(Toy==3)return Hyp(x-HX,y-HY)<78||Hyp((x-X)/66,(y-Y+51)/48)<=1;
       if(Toy==4)return Math.Abs(x-X)<103&&y>Y-192&&y<Y+26;
       return false;
    }
    void StartToy(double x,double y){
       if(Toy==1&&CanSoothe&&Hyp((x-X)/61,(y-Y+158)/43)<=1){
         Drag=5;oldX=x;oldY=y;HandX=x;HandY=Y-155;stamp=takeTime=Now;
         Stroke=0;pending=true;vx=vy=0;lastToy=Now;return;
       }
       if(!HitToy(x,y))return;
       localX=startToolX=x;localY=startToolY=y;
       lastToy=handClock=Now;Drag=4;vx=vy=0;
       dx=HX-x;dy=HY-y;
       if(Toy==4){dx=X-x;dy=Y-y;}
       if(Toy==3){if(Hyp(x-HX,y-HY)>78){dx=dy=0;HX=x;HY=y;}dir=path=0;}
       if(Toy==1){started=false;TryTime=0;}
       if(Toy==2){nearIce=missedJump=false;Contact=linger=0;}
    }
    void MoveToy(double x,double y){
       if(Drag==5){PetAfterLoss(x,y);return;}
       if(Drag!=4)return;
       double t=Clip(Now-handClock,.007,.16),a=x-localX,b=y-localY;
       if(Math.Abs(a)+Math.Abs(b)<.04)return;
       double gain=1-Math.Exp(-t*22);
       vx+=(a/t-vx)*gain;vy+=(b/t-vy)*gain;
       if(Toy==1?Math.Abs(x-startToolX)>6:Hyp(x-startToolX,y-startToolY)>6)started=true;
       if(Toy==1){
         goalX=Clip(x+dx,277,Width-32);goalY=Clip(y+dy,164,318);
         double length=goalX-Clip(localX+dx,277,Width-32);
         if(ClassicTug){if(a>0)Pull=Clip(Pull+a/82,0,1.3);}else if(length>0)Pull=Clip(Pull+length/82,0,1.15);
       }else if(Toy==2){
         HX=Clip(x+dx,FieldLeft+29,FieldRight-29);HY=Clip(y+dy,Ceiling+63,Floor-39);
       }else if(Toy==5){
         HX=Clip(x+dx,FieldLeft+42,FieldRight-42);HY=Clip(y+dy,Ceiling+34,Floor-26);
       }else if(Toy==3){
         HX=Clip(x+dx,20,Width-32);HY=Clip(y+dy,31,Floor-6);
         double rx=(HX-X)/54,ry=(HY-(Y-51))/36;
         if(rx*rx+ry*ry<1&&Hyp(a,b)/t<2500){
           double dist=Math.Abs(a)+.55*Math.Abs(b);
           double cur=Math.Abs(a)>Math.Abs(b)*.68?Math.Sign(a):Math.Sign(b);
           if(cur!=0&&cur!=dir){
             if(dir!=0&&path>14){Amused=Clip(Amused+.14,0,1);Over+=.05;Turns++;}
             dir=cur;path=0;
           }
           path+=dist;
           Amused=Clip(Amused+Math.Min(dist,13)*.0046,0,1);
           Over+=Math.Min(dist,12)*.00103;
           if(Amused>.26&&!laughed){laughed=true;M.React("挠痒痒","羽毛轻轻扫过肚皮，嘴角慢慢翘了起来。",4,-2,.6,true);}
           if(Over>1.33&&laughed){M.TooMuch();Drag=0;}
         }else{dir=path=0;}
       }else if(Toy==4){
         double y0=Clip(y+dy-34,132,305);
         goalX=Clip(Math.Atan2(x+dx-328,y0),-.895,.895);
       }
       handClock=lastToy=Now;localX=x;localY=y;
    }
    void DropToy(bool cancel){
       if(Drag==5){Drag=0;pending=false;Stroke=0;return;}
       if(Drag!=4)return;
       Drag=0;lastToy=Now;
       if(Toy==5){if(!cancel&&CloseToFood)AcceptFood();InReach=0;}
       if(Toy==1&&Round<=0){started=false;Pull=0;}
       if(Toy==2){
         if(!cancel&&nearIce&&linger>=.07)Withdraw();
         nearIce=missedJump=false;Contact=linger=0;
       }
       if(Toy==4)Omega=cancel?0:Clip(Omega,-2.9,2.9);
       vx=vy=0;dir=path=0;
    }
    void TugStep(double dt){
       if(Round>0){PlayReaction(dt);return;}
       if(Drag!=4){goalX=458;goalY=270;}
       HX=Go(HX,goalX,1180*dt);HY=Go(HY,goalY,850*dt);
       if(Drag==4&&started){
         TryTime+=dt;
         if(ClassicTug){
           double tight=Clip((Hyp(HX-RopeX,HY-RopeY)-246)/116,0,1.25);
           Tension=Go(Tension,tight,dt*8);
           double push=.5+.5*Math.Sin(TryTime*4.6-.55);
           Power=(.42+.59*push*push)*(.68+.32*M.Activity)*Clip(1-TryTime*.025,.55,1);
           Grip=Clip(Grip+dt*(tight<.48?.87:-.56*tight),.30,1);
           Pull=Go(Pull,0,dt*2.7);
           drive+=(((.75*Tension+Pull*1.08)*Grip-Power)*545-drive*5.15)*dt;
         }else{
         // Measure effort relative to the starting ring, not the opponent who moves as you win.
         double tension=Clip((HX-462)/103,0,1.15);
         Tension=Go(Tension,tension,dt*10);
         double pulse=.5+.5*Math.Sin(TryTime*4.1-.8);
         Power=(.29+.36*pulse)*(.72+.28*M.Activity)*Clip(1-TryTime*.023,.72,1);
         Grip=Clip(Grip+dt*(tension<.46?1.05:-.27*tension),.47,1);
         Pull*=Math.Exp(-dt*5.7);
         double driveByHand=(.91*Tension+.68*Pull)*(.48+.52*Grip);
         // Let a sustained lead break a near tie instead of oscillating indefinitely.
         driveByHand+=Clip((Contest+4)/25,-1,1)*Clip((TryTime-2.8)*.115,0,.46);
         drive+=((driveByHand-Power)*565-drive*6.0)*dt;
         }
         Contest+=drive*dt;
         RecordStruggle(dt);
         if(Contest>=69||Contest<=-69){
           bool win=Contest>0;Contest=Clip(Contest,-69,69);FinishTug(win);
         }
       }else{
         Tension=Go(Tension,.09,dt*2);Grip=Go(Grip,1,dt*1.4);Power=0;
         if(ClassicTug||Now-lastToy>.62)Contest=Go(Contest,0,dt*(ClassicTug?93:23));drive=0;struggle=0;
       }
       X=182+Contest*.87;
       PetAngle=Go(PetAngle,Clip(-.16*Power+drive*.00074,-.18,.13),dt*1.6);
       Y=Floor-1.7*Math.Abs(Math.Sin(TryTime*6))*Tension;
    }
    bool AtWall(){return HX<=FieldLeft+31||HX>=FieldRight-31;}
    void IceStep(double dt){
       if(Snack>0){
          Snack=Math.Max(0,Snack-dt);if(Snack==0){HX=494;HY=253;}return;
       }
       if(Drag!=4){
         HX=Go(HX,494,dt*380);HY=Go(HY,253,dt*365);
         V=Go(V,0,dt*1800);Turn=Go(Turn,0,dt*6);Lean=Go(Lean,0,dt*6);Reach=Go(Reach,0,dt*5);
         Y=Go(Y,Floor,350*dt);Vy=0;return;
       }
       if(Upset||Pouting){
         Turn=V=Vy=Reach=Lean=0;Y=Go(Y,Floor,380*dt);
         bool nearby=Hyp((HX-X)/39,(HY-18-(Y-92))/35)<1;
         if(nearby){Contact+=dt;nearIce=true;linger+=dt;}
         else{
           if(nearIce&&linger>.07&&(Hyp(HX-X,HY-252)>61||AtWall()&&Math.Abs(HX-X)>42))Withdraw();
           Contact=0;
         }
         if(Contact>(Upset?.9:.355)){M.Bite();Snack=1.96;Drag=0;nearIce=false;Contact=linger=0;lastToy=Now;}
         return;
       }
       double gap=HX-X,d=Math.Abs(gap);
       double speed=258*M.Activity;
       double desired=Clip(Math.Sign(gap)*Math.Max(0,d-11)*4.75,-speed,speed);
       V=Go(V,desired,dt*1400);double nx=Clip(X+V*dt,FieldLeft+74,FieldRight-74);
       Stride=(Stride+Math.Abs(nx-X)/180)%1;X=nx;
       Turn=Go(Turn,Clip(V/92,-1,1),dt*7);
       if(d<83&&HY<164&&Now>aimHop&&Y>=Floor){
         Vy=-392;aimHop=Now+1.58;missedJump=true;
       }
       if(Y<Floor||Vy<0){Vy+=1490*dt;Y=Math.Min(Floor,Y+Vy*dt);if(Y>=Floor)Vy=0;}
       Reach=Go(Reach,d<110?Clip((Y-HY-77)/87,0,1):0,dt*6);
       Lean=Go(Lean,d<118?Clip(gap/59,-1,1):0,dt*5);
       double distance=Hyp((HX-X)/36,(HY-18-(Y-92))/34);
       if(distance<1){
         Contact+=dt;nearIce=true;linger+=dt;missedJump=false;
       }else{
         if((distance>1.65||AtWall()&&Math.Abs(HX-X)>42)&&nearIce){if(linger>=.07)Withdraw();nearIce=false;linger=0;}
         if(missedJump&&Y>=Floor&&Vy==0){missedJump=false;if(distance>1.05)Withdraw();}
         Contact=Math.Max(0,Contact-5*dt);
       }
       if(Contact>.355){
         M.Bite();Snack=1.96;Drag=0;nearIce=false;linger=Contact=0;lastToy=Now;Y=Floor;
         Turn=V=Vy=Reach=Lean=0;
       }
    }
    void TickleStep(double dt){
        Amused=Math.Max(0,Amused-dt*(Now-handClock>.095?.92:.28));
        Over=Math.Max(0,Over-dt*(Drag!=4||Now-handClock>.23?.51:.076));
        if(Amused<=.025)laughed=false;
        double avoid=Drag==4?Clip((X-HX)/31,-1,1):0;
        // Let the expression settle independently from rapid changes of feather direction.
        double target=Clip((Amused-.065)/.58,0,1);
        smileEase+=(target-smileEase)*(1-Math.Exp(-dt*(target>smileEase?6.8:4.9)));
        sideEase+=(avoid-sideEase)*(1-Math.Exp(-dt*6.3));
        X=Go(X,322+sideEase*(Amused*4+Math.Max(0,Over-.62)*41),dt*68);
        PetAngle=sideEase*Amused*.024;
        if(Drag!=4){HX=Go(HX,461,dt*290);HY=Go(HY,247,dt*290);}
    }
    public const double RadiusS=252,Axis=31;
    void SwingStep(double dt){
        double alpha=-9.45*Math.Sin(AngleS)-.39*Omega;
        if(Drag==4){
          double target=started?goalX:AngleS;
          alpha+=(target-AngleS)*120-13.5*Omega;
        }
        Omega=Clip(Omega+alpha*dt,-3.55,3.55);
        AngleS+=dt*Omega;
        if(Math.Abs(AngleS)>.938){AngleS=Clip(AngleS,-.938,.938);Omega*=-.26;}
        if(!swung&&Math.Abs(AngleS)>.21)swung=true;
        if(swung&&Math.Abs(AngleS)<.038&&Math.Abs(Omega)>.32&&Now-lastPass>.48&&Drag!=4){
          Swings++;lastPass=Now;swung=false;
          if(Now-quietStep<10)M.React("荡秋千","顺着惯性荡过去。摆动让它慢慢放松。",Swings==1?3.4:.68,-1.25,.16,Swings==1);
        }
        if(Drag==4&&started)quietStep=Now;
        if(Drag!=4&&Math.Abs(Omega)+Math.Abs(AngleS)<.012)Omega=AngleS=0;
        X=328+Math.Sin(AngleS)*RadiusS;Y=Axis+Math.Cos(AngleS)*RadiusS+7;
        PetAngle=AngleS*.14-Omega*.024;
    }
    void PlayStep(double dt){
       if(Toy==1)TugStep(dt);else if(Toy==2)IceStep(dt);else if(Toy==3)TickleStep(dt);else if(Toy==5)FollowFood(dt);else SwingStep(dt);
    }
    void ToyPose(){
       Flip=false;
       if(Toy==5){FoodPose();return;}
       if(Toy==1){
          if(Round>0){TugPose();return;}
          Pose="stretcharm";Frame=ClipFrame(50-Power*18+Math.Sin(Now*2)*2,28,53);

       }else if(Toy==2){
          if(Snack>0){Pose="ice";Frame=ClipFrame(28+(1.96-Snack)*24,28,75);}
          else if(Upset){Pose="grump";Frame=ClipFrame(12+Math.Min(1,(M.Time-M.LastMiss)*1.95)*20+3*Math.Sin(Now*2.6),12,40);}
          else if(Pouting){Pose="pout";Frame=ClipFrame(12+(M.Time-M.LastMiss)*16,12,49);}
          else if(Math.Abs(Turn)>.14){Pose="walk";Flip=Turn>0;Frame=Math.Abs(Turn)>.92?28+(int)(Stride*13):(int)(Math.Abs(Turn)*14);}
          else if(Reach>.11||Y<Floor){Pose="lift";Frame=ClipFrame(10+Reach*13,10,23);}
          else if(Math.Abs(Lean)>.18){Pose="swayhead";Flip=Lean<0;Frame=13+(int)(18*Math.Abs(Lean));}
          else{Pose=NoCone?"beam":"blink";Frame=36+(int)(13*(1-Math.Cos(Now*2)));}
       }else if(Toy==3){
          Pose="beam";Frame=ClipFrame(3+smileEase*15+1.4*Math.Sin(Now*2.1),1,20);
       }else{
          Pose="slump";Frame=ClipFrame(23+Math.Min(5,Math.Abs(Omega)*2.3)+.9*Math.Sin(Now*2),21,29);
       }
    }
    static int ClipFrame(double f,int l,int h){return (int)Math.Round(Clip(f,l,h));}
 }
}
