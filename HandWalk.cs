using System.Linq;
using System.Windows.Controls;
using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Forms=System.Windows.Forms;
namespace LuluLife {
 public partial class Memory {
    public bool HandWalk=true,SeekComfort=true;
    public double NeedsComfortUntil;
 }
 public partial class Life {
   public bool CanHoldHand {
      get{return M.HandWalk&&AvailableForPlay&&!IsDrowsy&&Offer==""&&Scene==""&&Episode==""&&!ReactionHold&&
        !FoodIDs.Contains(Pose)&&Pose!="desk"&&Pose!="paper"&&Pose!="read"&&Pose!="snooze"&&Pose!="sleep"&&Pose!="pillow";}
   }
   public bool NeedsCompany {get{return M.DailyLife&&(M.PoutUntil>Now||M.Mood<54||M.NeedsComfortUntil>Now&&M.NeedsComfortUntil<=Now+600||M.Strain>=43||M.Rest<39);}}
   public bool MayComeCloser(bool demo){
     if(!AvailableForPlay||M.Paused||M.Quiet||WorkingWithYou||IsDrowsy||M.Rest<21||Scene!=""||Offer!=""||Episode!="")return false;
     if(demo)return true;
     if(!NeedsCompany||!M.PlayWithPointer||!M.SeekComfort||!M.SelfPlay||!M.Invitations||Now<M.NextCursorPlay||Now-M.LastComfort<120||
       (M.SenseWork&&evidence>0&&Now-lastHint<9)||SpeechEnd>Now||After!=""||M.Food<26)return false;
     return Pose=="blink"||Pose=="resting"||Pose=="calm"||Pose=="sigh"||Pose=="pout"||Pose=="grump"||Pose=="hmm"||Pose=="droop";
   }
   public void WalkBond(double amount){
      if(amount<.35||!AvailableForPlay)return;
      if(M.DailyLife){
        double n=Math.Min(6,amount);M.Strain=Clamp(M.Strain-.88*n);
        M.Mood=Clamp(M.Mood+.78*n);M.Attention=Clamp(M.Attention-2*n);
        M.Rest=Clamp(M.Rest-n*.19);if(n>=.65){M.PoutUntil=0;M.NeedsComfortUntil=0;}
        M.LastComfort=Now;M.PlayMemory="刚才牵着你走的那一段，我很喜欢。";M.PlayMemoryUntil=Now+168;
      }
      Dirty=true;Play("beam","",.15);
   }
 }
 public sealed class HandStroll {
    public bool Active,Latched;
    public double X,Ground,TargetU,TargetV,Travel,Scale,Velocity,Stride,HandY,Since;
    double ramp,lastMotion,origin,previousX,previousY;
    public const double PalmOffset=40;
    public double Reach {get;private set;}
    public int Side,Frame;
    public string Pose="blink";
    public bool Flip {get{return Side>0;}}
    public static bool HitsPalm(double x,double y,string pose){
       double ax=Math.Abs(x);
       if(pose=="arms"||pose=="lift"||pose=="wave"||pose=="listen")return ax>=38&&ax<=74&&y>=88&&y<=162;
       return ax>=36&&ax<=64&&y>=119&&y<=164;
    }
    public void Begin(double petX,double petBase,double size,double tx,double ty,double now){
       Active=true;Latched=false;X=petX;Ground=petBase;Since=lastMotion=now;Scale=size/192;
       origin=previousX=tx;previousY=ty;Side=tx>=petX?1:-1;
       HandY=Clamp((ty-petBase)/Scale,-94,-47);
       TargetU=(tx-X)/Scale;TargetV=HandY;
       ramp=Stride=Travel=Velocity=Reach=0;Pose="invite";Frame=12;
    }
    static double Clamp(double n,double a,double b){return Math.Max(a,Math.Min(b,n));}
    public bool CanLatch(double x,double now){return !Latched&&now-Since<.32&&Math.Abs(x-origin)<7&&Travel<.035;}
    public void Follow(double now,double dt,double tx,double ty,double min,double max,double energy){
       dt=Clamp(dt,0,.05);
       if(Math.Abs(tx-previousX)+Math.Abs(ty-previousY)>1.2){lastMotion=now;previousX=tx;previousY=ty;}
       if(Latched&&(now-lastMotion>2.3||now-Since>12||Math.Abs(ty-Ground)>230*Scale)){Active=false;return;}
       double dx=(tx-X)/Scale;
       if(dx*Side< -23){Side=-Side;Velocity=0;Reach=ramp=0;}
       // Only the feet can close a gap. The paw has one fixed size in every pose.
       double error=dx*Side-PalmOffset;
       double maxRate=236+Clamp(energy,0,100)*2.15;
       double want=Side*Math.Min(maxRate,Math.Max(0,error)*36);
       Velocity+=(want-Velocity)*(1-Math.Exp(-dt*23));
       double stepSize=Math.Min(Math.Max(0,error),Math.Abs(Velocity)*dt);
       double nx=Clamp(X+Side*stepSize*Scale,min,max),dist=Math.Abs(nx-X)/Scale;
       if(dist<.001)Velocity=0;
       X=nx;Stride=(Stride+dist/140)%1;Travel+=dist/192;
       TargetU=(tx-X)/Scale;TargetV=(ty-Ground)/Scale;
       HandY+=(Clamp(TargetV,-98,-47)-HandY)*(1-Math.Exp(-dt*12));
       double gap=Math.Abs(TargetU*Side-PalmOffset);
       double near=Clamp((16-gap)/8,0,1)*Clamp((39-Math.Abs(TargetV+73))/18,0,1);
       Reach+= (near-Reach)*(1-Math.Exp(-dt*24));
       double step=(Math.Abs(Velocity)>21||error>5)&&dist>.001?1:0;
       ramp=Clamp(ramp+dt*(step>.5?7:-5),0,1);
       if(ramp>.17){Pose="walk";Frame=ramp>.93?28+(int)(13*Stride):(int)(ramp*14);}
       else{Pose="invite";Frame=(int)Math.Round(14+5*Clamp((-HandY-70)/18,0,1));}
    }
 }
 public sealed class ShortPaw : FrameworkElement {
    public HandStroll Grip;
    BitmapSource paw;
    public ShortPaw(){Width=310;Height=208;IsHitTestVisible=false;Visibility=Visibility.Collapsed;}
    public void SetArt(Art art){
        // The round paw from the reach shot. Reuse the exact pixels, with no rubber-band geometry.
        paw=new CroppedBitmap(art.Still("invite",14),new Int32Rect(35,124,22,20));
        paw.Freeze();
    }
    protected override void OnRender(DrawingContext g){
       if(paw==null||Grip==null||!Grip.Active||Grip.Pose!="walk"||Grip.Frame<10||Grip.Reach<.03)return;
       double extend=Grip.Reach;
       double inset=(1-extend)*12;
       g.PushOpacity(Math.Min(1,extend*1.5));
       if(Grip.Side>0)g.PushTransform(new ScaleTransform(-1,1,155,0));
       g.DrawImage(paw,new Rect(110+inset,125+1.2*Math.Sin(Grip.Stride*4*Math.PI),22,20));
       if(Grip.Side>0)g.Pop();
       g.Pop();
    }
 }
 public partial class Desktop {
    readonly HandStroll stroll=new HandStroll();
    readonly ShortPaw farPaw=new ShortPaw();
    double strollClock;
    bool TryHand(Point p,double t){
      double z=size/192,u=(p.X-x)/z,v=208+(p.Y-y)/z;
      if(!L.CanHoldHand||!HandStroll.HitsPalm(u,v,L.Pose))return false;
      L.Tick(t,true);L.Cancel();L.Play("blink","",2);stroll.Begin(x,y,size,p.X,p.Y,t);strollClock=t;
      return true;
    }
    void EndHand(bool reward){
       bool was=stroll.Active||stroll.Latched||farPaw.Visibility==Visibility.Visible;
       stroll.Active=false;stroll.Latched=false;
       farPaw.Visibility=Visibility.Collapsed;HandOff();
       if(!was)return;
       if(grab.Held){grab.Held=false;body.ReleaseMouseCapture();}
       if(!closed){ResolveDrop();if(reward)L.WalkBond(stroll.Travel);L.Schedule();Save();}
    }
    void HandOff(){glint.Visibility=Visibility.Collapsed;avoidUntil=Life.Clock+12;}
    void LeadAt(double time,Point p){
       if(!stroll.Active)return;
       if(!L.AvailableForPlay||stroll.Latched&&(Forms.Control.MouseButtons!=Forms.MouseButtons.None||Forms.Control.ModifierKeys!=Forms.Keys.None)){
           EndHand(true);return;
       }
       double z=size/192;
       double left=bounds.Left+size*.33,right=bounds.Right-size*.33;
       if(p.X<bounds.Left+size*.4||p.X>bounds.Right-size*.4)foreach(var s in Forms.Screen.AllScreens){
          Rect r=new Rect(s.WorkingArea.Left/dpi,s.WorkingArea.Top/dpi,s.WorkingArea.Width/dpi,s.WorkingArea.Height/dpi);
          if(r.Bottom<y-3||r.Top>y-body.Height||r.Left>right+size*.34||r.Right<left-size*.34)continue;
          left=Math.Min(left,r.Left+size*.33);right=Math.Max(right,r.Right-size*.33);
       }
       stroll.Follow(time,time-strollClock,p.X,p.Y,left,right,M.Rest);
       strollClock=time;x=stroll.X;Locate();
       if(!stroll.Active){EndHand(true);return;}
       farPaw.Visibility=Visibility.Visible;
       if(!(farPaw.RenderTransform is ScaleTransform)||Math.Abs(((ScaleTransform)farPaw.RenderTransform).ScaleX-z)>.001)
          farPaw.RenderTransform=new ScaleTransform(z,z);
       Canvas.SetLeft(farPaw,Width*.5-155*z);Canvas.SetTop(farPaw,92);farPaw.InvalidateVisual();
       double distance=Math.Abs(Math.Abs(stroll.TargetU)-HandStroll.PalmOffset);
       ShowSpark(1,ClipPalm(stroll.TargetU),stroll.HandY,Math.Min(.75,Math.Max(0,.9-distance*.035))*Math.Max(0,1-(time-stroll.Since)*1.35));
    }
    static double ClipPalm(double u){return Math.Sign(u)*Math.Min(44,Math.Abs(u));}
 }
}
