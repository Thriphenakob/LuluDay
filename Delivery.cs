using System;
using System.Windows;
using System.Windows.Media;
namespace LuluLife {
 public partial class Life {
    public string SurpriseDish(){return R.Next(2)==0?"rice":"melon";}
 }
 public partial class Court {
    public string Dish="rice";
    public double TakenFor,InReach;
    public bool Taken;
    public bool CloseToFood {get{return Hyp((HX-X)/45,(HY-Y+73)/46)<1;}}
    public void PlaceFood(){
       X=196;HX=395;HY=Floor-36;InReach=TakenFor=0;Taken=false;
    }
    void FollowFood(double dt){
       if(Taken){TakenFor+=dt;return;}
       if(Drag!=4){
         HX=Go(HX,395,dt*533);HY=Go(HY,Floor-36,dt*323);
         Turn=Go(Turn,0,dt*7);Reach=Go(Reach,0,dt*5);V=0;
         return;
       }
       double dist=HX-X,ab=Math.Abs(dist);
       double desired=started?Clip(Math.Sign(dist)*Math.Max(0,ab-16)*4.5,-202,202):0;
       V=Go(V,desired,dt*1200);
       double nx=Clip(X+V*dt,FieldLeft+79,FieldRight-79);
       Stride=(Stride+Math.Abs(nx-X)/159)%1;X=nx;
       Turn=Go(Turn,Clip(V/94,-1,1),dt*7);
       Reach=Go(Reach,ab<97?Clip((Y-HY-66)/105,0,1):0,dt*5);
       if(started&&CloseToFood){
         InReach+=dt;
         if(InReach>.30)AcceptFood();
       }else InReach=0;
    }
    void AcceptFood(){
       if(Taken||!started)return;
       Taken=true;TakenFor=InReach=0;Drag=0;Turn=V=Reach=0;
    }
    void FoodPose(){
       if(Taken){
         Pose=Dish;Frame=ClipFrame((Dish=="melon"?20:23)+TakenFor*24,0,89);
       }else if(Math.Abs(Turn)>.12){
         Pose="walk";Flip=Turn>0;Frame=Math.Abs(Turn)>.88?28+(int)(Stride*13):(int)(Math.Abs(Turn)*15);
       }else if(Reach>.15){Pose="lift";Frame=ClipFrame(11+Reach*12,11,24);}
       else{Pose=Drag==4?"invite":"blink";Frame=Drag==4?ClipFrame(26+InReach*47,26,40):38+(int)(12*(1-Math.Cos(Now*2)));}
    }
 }
 public partial class PlayBridge {
    bool given;
    void CreditFood(){
       if(C.Toy!=5||!C.Taken||given||!L.AvailableForPlay)return;
       given=true;L.Eat(C.Dish);
       if(!L.PlayVoice)L.SpeechEnd=0;
       if(L.Pose==C.Dish){
          double skip=(C.Dish=="rice"?23:20)/24.0;
          L.Since-=skip;L.Until-=skip;
          M.PlayMemory=C.Dish=="rice"?"刚才那一大碗饭，暖乎乎的。":"那片西瓜好甜，吃得我满嘴都是。";
          M.PlayMemoryUntil=L.Now+220;L.Dirty=true;
       }
       SyncIn();MarkEvents();
    }
 }
 public sealed partial class Props {
    void Meal(){
       if(C.Taken)return;
       double x=C.HX,y=C.HY;
       if(Behind){E(x,Court.Floor+1,33,5,"2A704627");return;}
       At(x,y,0);
       if(C.Dish=="rice"){
         E(0,21,14,4,"409768/286047");
         R(-14,18,28,6,3,"3B885B/246046");
         D("M-29 -5 Q-27 22 0 22 Q27 22 29 -5Z","7CE094/47BE7E/278059","3A9765",1);
         E(0,-5,30,7.6,"B3F7AD/439062");E(0,-5,27.8,6.3,"307451");
         E(0,-10,26,11,"FFFEED/EBE1DC");
         E(0,-15,22,11,"FFFFFF/FFF8E9");
         E(-4,-22,12,6.9,"FFFFFF/FFFDF5");
         for(int i=0;i<54;i++){
           double u=(i*17%53)/53.0*2-1,v=(i*11%41)/41.0;
           double px=u*23.6,py=-6-(1-u*u)*18*v;
           At(px,py,i*97%126-63);E(0,0,3.3,2,i%3==0?"FFFDF2/F4EAD8":"FFFFFF/FFF8EF");Up();
         }
         D("M-29 -5 Q0 3 29 -5 Q26 20 1 21 Q-24 21 -29 -5Z","90EA9A/4BC27B/288355");
         D("M-29 -5 Q-1 3 29 -5",null,"9DEA9D",2.8);
         D("M-21 2 Q-19 8 -15 10",null,"A8EDAD",2.2);
       }else{
         D("M-38 -13 Q-36 26 0 26 Q36 26 38 -13Z","81C55E/338B43/196349");
         D("M-37 -16 Q-34 22 0 22 Q34 22 37 -16Z","F4F4AF/BBE882");
         D("M-35 -17 Q-32 17 0 17 Q32 17 35 -17Z","FF8F8C/FF5D68/E14453");
         L(-32,-17,32,-17,"FFA19A",1.8);
         for(int j=-3;j<=3;j++){
            At(j*8.8,-8+12*(1-j*j/9.0),-j*18);E(0,0,1.35,3.1,"7B372D/522423");Up();
         }
         E(-8,-9,1.2,2.7,"4D2824");E(8,-9,1.2,2.7,"4D2824");
       }
       if(C.InReach>0){R(-19,-41,38,3,1.5,"F9EBC9");R(-19,-41,38*Math.Min(1,C.InReach/.30),3,1.5,"54AA79");}
       Up();
    }
 }
}
