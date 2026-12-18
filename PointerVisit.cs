using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Forms=System.Windows.Forms;
namespace LuluLife {
 public partial class Memory {
    public bool PlayWithPointer=true;
    public double NextCursorPlay;
 }
 // Coordinates are expressed relative to the unmodified sprite centre and baseline.
 // The cursor is never captured, hidden, clipped or repositioned by these visits.
 public sealed class CursorMoment {
    // Distances and speeds are in the sprite's 192-unit coordinate system.
    public const double StopShort=79;
    public int Kind;
    public double U,V,AnchorU,AnchorV,DX,DY,Contact;
    public bool Flip,Done,Met,Tired,Waiting;
    public int Frame;
    public string Clip="blink";
    public double EndTime;
    double side,release=-1,ox,oy,exitU,exitV,holdEnd;
    int releaseFrame;double exitDuration;
    bool wasHolding;
    static double Ease(double t){t=Math.Max(0,Math.Min(t,1));return t*t*(3-2*t);}
    static double Blend(double a,double b,double t){return a+(b-a)*Ease(t);}
    static int Step(int a,int b,double t){return (int)Math.Round(a+(b-a)*Math.Max(0,Math.Min(1,t)));}
    public CursorMoment(int kind,double u,double v){
      Kind=kind;U=AnchorU=u;V=AnchorV=v;side=u>0?1:-1;
      if(kind==4){
        double range=Math.Max(0,Math.Abs(u)-StopShort);
        double pace=158+Math.Min(124,range*.083);
        holdEnd=.36+range/pace;EndTime=holdEnd*2+4.8;
        Sample(0,u,v);return;
      }
      holdEnd=kind==2?2.18:kind==1?.99:1.58;
      EndTime=holdEnd+(kind==3?.38:.65);Sample(0,u,v);
    }
    public static bool Destination(Rect workArea,Point point,double center,double spriteSize){
      return workArea.Contains(point)&&Math.Abs(point.X-center)>=spriteSize*.62;
    }
    static double TravelAt(double time,double duration){
       double ramp=Math.Min(.36,duration*.38);
       if(time<=0)return 0;
       if(time>=duration)return 1;
       double unit=duration-ramp;
       if(time<ramp)return time*time/(2*ramp*unit);
       if(time>duration-ramp)return 1-(duration-time)*(duration-time)/(2*ramp*unit);
       return (time-ramp*.5)/unit;
    }
    void WalkNear(double t,double u,double v){
       double dist=Math.Max(0,Math.Abs(AnchorU)-StopShort),d=side*dist;
       if(release<0&&t<holdEnd&&(Math.Abs(u-AnchorU)>26||Math.Abs(v-AnchorV)>38)){
           ox=DX;release=t;exitDuration=.22+Math.Abs(ox)/255;
       }
       Waiting=false;
       if(release>=0){
           double p=(t-release)/exitDuration;DX=ox*(1-TravelAt(t-release,exitDuration));Flip=side<0;
           if(p>=1){DX=0;Done=true;return;}
       }else if(t<holdEnd){
           Flip=side>0;DX=d*TravelAt(t,holdEnd);
       }else if(t<holdEnd+4.8){
           Waiting=Met=true;DX=d;Flip=side>0;Clip=Tired?"slump":"pout";
           double a=t-holdEnd;
           Frame=Step(8,Tired?31:25,a/.88);
           if(a>=.88)Frame=(Tired?31:25)+(int)(4*(1-Math.Cos((a-.88)*2.1)));
           if(a>4.25)Frame=Step(Frame,10,(a-4.25)/.55);
           return;
       }else{
          double p=(t-holdEnd-4.8)/holdEnd;
          Flip=side<0;DX=d*(1-TravelAt(t-holdEnd-4.8,holdEnd));
          if(p>=1){DX=0;Done=true;return;}
       }
       Clip="walk";double edge=Math.Min(Math.Abs(DX),Math.Abs(d-DX));
       Frame=edge<14?(int)Math.Floor(edge):28+((int)(Math.Abs(DX)/10.4))%13;
    }
    public void Sample(double t,double u,double v){
      if(Done)return;
      if(Kind==4){WalkNear(t,u,v);return;}
      double distance=Math.Sqrt(Math.Pow(u-AnchorU,2)+Math.Pow(v-AnchorV,2));
      if(release<0&&(t>=holdEnd || distance>8)){
        release=t;ox=DX;oy=DY;exitU=U;exitV=V;releaseFrame=Frame;
        wasHolding=Kind==2&&Met&&t>=1.14;exitDuration=distance>8?.33:Kind==3?.38:.65;
      }
      Contact=0;
      if(release>=0){
        double p=t-release;double len=exitDuration;
        if(p>=len){Done=true;DX=DY=0;return;}
        U=exitU;V=exitV;DX=ox*(1-Ease(p/len));DY=oy*(1-Ease(p/len));
        if(Kind==3){Clip="tangerine";Frame=Step(releaseFrame,releaseFrame<23?6:67,p/len);}
        else if(wasHolding){Clip="invite";Frame=Step(Math.Max(63,releaseFrame),79,p/Math.Min(.43,len));}
        else{Clip="invite";Frame=Step(releaseFrame,8,p/len);}
        return;
      }
      U=u;V=v;
      if(Kind==3){
         Flip=false;Clip="tangerine";
         Frame=t<.98?Step(6,30,t/.98):Step(30,57,(t-.98)/.60);
         double flight=Ease(t/.68)*(1-Ease((t-1.02)/.46));
         DX=u*flight;DY=(v+198)*flight;
         Contact=Math.Max(0,1-Math.Abs(t-.97)/.22);if(Contact>.70)Met=true;
         return;
      }
      Flip=side>0;Clip="invite";
      // Natural contact points measured on the existing reach and folded-paw frames.
      double walk=Ease(t/.54),hug=Kind==2?Ease((t-.76)/.60):0;
      double handX=side*(53-53*hug);
      double handY=Blend(121,131,hug);
      DX=(u-handX)*walk;DY=(v+208-handY)*walk;
      Frame=t<.54?Step(7,18,t/.54):t<.76?Step(18,22,(t-.54)/.22):
         Kind==1?Step(22,24,(t-.76)/.23):t<1.36?Step(22,40,(t-.76)/.60):Step(40,60,(t-1.36)/.82);
      if(Kind==2&&t>=1.36){
         DX+=side*(1.4*Math.Sin((t-1.36)*5));DY+=1.45*Math.Sin((t-1.36)*4.5);
      }
      if(t>.5)Met=true;
      Contact=Kind==1?Math.Max(0,1-Math.Abs(t-.60)/.30):Ease((t-1.15)/.27)*(1-Ease((t-1.88)/.29));
    }
 }
 public sealed class VisitorGate {
    double since=-1,u0,v0;
    bool armed;
    int zone;
    public void Reset(){armed=false;zone=0;since=-1;}
    public int Observe(double time,double u,double v,bool ready,bool allowFruit,int pick){
       if(!ready){Reset();return 0;}
       double dx=Math.Abs(u);
       int where=pick==4?(dx>=131&&v>=-227&&v<=-12?3:0):(dx>=68&&dx<=124&&v>=-102&&v<=-65)?1:
                  (allowFruit&&dx<28&&v>=-208&&v<=-187)?2:0;
       if(where==0){since=-1;zone=0;if(dx>135||v< -220||v>0)armed=true;return 0;}
       if(pick==4&&where==3&&!armed){
          if(zone==-1&&(Math.Abs(u-u0)+Math.Abs(v-v0)>9))armed=true;
          else{if(zone!=-1){zone=-1;u0=u;v0=v;}return 0;}
       }
       if(!armed)return 0;
       if(zone!=where||Math.Abs(u-u0)>3||Math.Abs(v-v0)>3){
         since=time;u0=u;v0=v;zone=where;return 0;
       }
       if(time-since<(pick==4?1.55:1.12))return 0;
       Reset();return where==2?3:pick;
    }
 }
 internal static class SeeThrough {
    const int Extended=-20,Transparent=0x20;
    [DllImport("user32.dll",EntryPoint="GetWindowLongPtrW",SetLastError=true)]
    static extern IntPtr Read(IntPtr handle,int which);
    [DllImport("user32.dll",EntryPoint="SetWindowLongPtrW",SetLastError=true)]
    static extern IntPtr Write(IntPtr handle,int which,IntPtr value);
    [DllImport("user32.dll")]
    static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int ht,uint flags);
    [DllImport("user32.dll")] static extern bool GetCursorInfo(ref CursorInfo info);
    [DllImport("user32.dll",EntryPoint="LoadCursorW")] static extern IntPtr LoadCursor(IntPtr module,IntPtr code);
    [StructLayout(LayoutKind.Sequential)] struct CursorInfo{public int cb,flags;public IntPtr cursor;public int x,y;}
    public static bool Standard(){
       var cur=new CursorInfo{cb=Marshal.SizeOf(typeof(CursorInfo))};
       return GetCursorInfo(ref cur)&&cur.flags==1&&cur.cursor==LoadCursor(IntPtr.Zero,new IntPtr(32512));
    }
    public static bool IsOn(IntPtr h){return (Read(h,Extended).ToInt64()&Transparent)!=0;}
    public static bool Set(IntPtr h,bool enabled){
       if(h==IntPtr.Zero)return false;
       long bits=Read(h,Extended).ToInt64();if(bits==0)return false;
       long next=enabled?bits|Transparent:bits&~((long)Transparent);
       if(bits!=next){Write(h,Extended,new IntPtr(next));SetWindowPos(h,IntPtr.Zero,0,0,0,0,0x37);}
       return IsOn(h)==enabled;
    }
 }
 // Deliberately decorative only. The real arrow is painted by Windows.
 public sealed class TinySpark:FrameworkElement {
    public int Shape;public double Strength;
    static readonly Pen gold=Ink("#E49F44",2.2),rim=Ink("#FFFFF6",3.7);
    static Pen Ink(string color,double w){var p=new Pen((Brush)new BrushConverter().ConvertFrom(color),w){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};p.Freeze();return p;}
    public TinySpark(){IsHitTestVisible=false;Width=92;Height=90;Visibility=Visibility.Collapsed;}
    protected override void OnRender(DrawingContext g){
       double t=Strength;g.PushOpacity(Math.Min(1,Math.Max(0,t)));
       if(Shape==0){
         var o=new Point(46,45);g.DrawEllipse(null,rim,o,11,11);g.DrawEllipse(null,gold,o,11,11);
         g.DrawEllipse(Brushes.Orange,null,o,2.6,2.6);
       }else if(Shape==2){
         g.PushTransform(new TranslateTransform(65,21-6*t));
         g.PushTransform(new ScaleTransform(.76+.2*t,.76+.2*t));
         g.DrawGeometry(new SolidColorBrush(Color.FromRgb(246,134,118)),new Pen(Brushes.Ivory,1),Geometry.Parse("M0 7 C-17 -3 -6 -12 0 -5 C6 -12 17 -3 0 7Z"));
         g.Pop();g.Pop();
       }else{
         for(int j=0;j<4;j++){double a=j*.78-2.72;
          var p=new Point(46+Math.Cos(a)*12,45+Math.Sin(a)*12);
          var q=new Point(46+Math.Cos(a)*(15+5*t),45+Math.Sin(a)*(15+5*t));
          g.DrawLine(rim,p,q);g.DrawLine(gold,p,q);
         }
       }
       g.Pop();
    }
 }
 public partial class Life {
    public bool MayVisit(bool demo){
       if(!AvailableForPlay||M.Quiet||WorkingWithYou||IsDrowsy||Offer!=""||Scene!=""||ReactionHold||Episode!=""||M.Paused)return false;
       if(demo)return true;
       if((M.SenseWork&&evidence>0&&Now-lastHint<9)||!M.PlayWithPointer||!M.Invitations||!M.SelfPlay||M.Rest<43||M.Food<34||M.Strain>=45||M.Mood<48||M.PoutUntil>Now||
          M.UnwindUntil>Now||SpeechEnd>Now||Now-M.LastPat<45||M.NextCursorPlay>Now||After!="")return false;
       return Pose=="blink"||Pose=="resting"||Pose=="calm";
    }
    public void NewVisitDelay(){M.NextCursorPlay=Now+R.Next(1800,3001);Dirty=true;}
 }
 public partial class Desktop {
    CursorMoment visitor;
    readonly TinySpark glint=new TinySpark();
    readonly VisitorGate visitorGate=new VisitorGate();
    readonly Random visitRandom=new Random();
    Point initialPractice,stopPoint;bool movedForPractice;
    int practice;double practiceEnds,guideX,guideY,metAt,firstVisit,entered=-1,sampleAt,avoidUntil;
    uint inputStamp;Point lastSpot;bool passing,manualVisit;
    bool VisitActive {get{return visitor!=null||practice!=0;}}
    public void TryMoment(int kind){
       if(kind<1||kind>4||held||flying||gameWindow!=null||!L.MayVisit(true))return;
       FinishMoment(false);L.Cancel();L.Play("blink","",11);
       inputStamp=0;practice=kind;practiceEnds=Life.Clock+10;entered=-1;
       if(kind==4){
         initialPractice=stopPoint=MousePoint();movedForPractice=false;
         if(L.PlayVoice)L.Speak("把鼠标移到我旁边，远一点也行。",9.7);
         return;
       }
       guideX=kind==3?0:(x<bounds.Left+bounds.Width*.5?1:-1)*(kind==1?82:85);
       guideY=kind==3?-196:kind==2?-78:-87;
       if(kind==3&&y+guideY*size/192<bounds.Top+15)guideY=-184;
       ShowSpark(0,guideX,guideY,1);
    }
    void ShowSpark(int shape,double u,double v,double amount){
       if(amount<.01){glint.Visibility=Visibility.Collapsed;return;}
       glint.Visibility=Visibility.Visible;glint.Shape=shape;glint.Strength=amount;
       double z=size/192.0;
       Canvas.SetLeft(glint,Width/2+u*z-46);Canvas.SetTop(glint,92+body.Height+v*z-45);
       glint.InvalidateVisual();
    }
    void FinishMoment(bool complete){
       var old=visitor;
       if(old!=null&&old.Kind==4&&!complete&&old.Waiting){x+=old.DX*size/192;Constrain();}
       if(practice==4)L.SpeechEnd=0;
       visitor=null;practice=0;visitorGate.Reset();entered=-1;
       glint.Visibility=Visibility.Collapsed;
       if(passing){
          if(!closed)Locate();
          passing=!SeeThrough.Set(hwnd,false);
       }
       if(complete&&old!=null&&old.Met&&old.Kind!=4&&!manualVisit&&M.DailyLife){
          M.Mood=Life.Clamp(M.Mood+1.2);M.Attention=Life.Clamp(M.Attention-3);L.Dirty=true;
       }
       if(old!=null&&!closed&&L.AvailableForPlay&&L.Offer==""&&L.Scene=="")L.Play("blink","",2);
       manualVisit=false;
    }
    bool Engage(int kind,double u,double v,double now){
       double z=size/192;
       if(kind==3&&M.Outfit>=6)return false;
       double cx=x+u*z,feet=kind==4?y:y+(v+(kind==3?198:kind==2?77:87))*z;
       if(practice!=0&&feet>bounds.Bottom-1){v-=(feet-bounds.Bottom+1)/z;feet=bounds.Bottom-1;}
       if(kind==4&&!CursorMoment.Destination(bounds,new Point(cx,y+v*z),x,size))return false;
       if(kind!=4&&(cx<bounds.Left+size*.30||cx>bounds.Right-size*.30)||feet>bounds.Bottom+size*.07||feet-body.Height<bounds.Top-size*.13)return false;
       if(SeeThrough.IsOn(hwnd)||!SeeThrough.Set(hwnd,true))return false;
       if(kind==4)L.SpeechEnd=0;
       passing=true;manualVisit=practice!=0;practice=0;visitor=new CursorMoment(kind,u,v);metAt=now;
       if(kind==4)visitor.Tired=M.Rest<39||M.Strain>=43||(!L.NeedsCompany&&visitRandom.Next(2)==0);
       if(!manualVisit)L.NewVisitDelay();else avoidUntil=now+60;
       if(M.NextBallAt>0&&M.NextBallAt<now+180){M.NextBallAt=now+180;L.Dirty=true;}
       return true;
    }
    void ObserveVisits(double now,bool blocked){
       if(passing&&visitor==null)passing=!SeeThrough.Set(hwnd,false);
       bool seeking=L.MayComeCloser(false);
       bool allowed=VisitActive?L.MayVisit(true):(seeking||L.MayVisit(false));
       if(blocked||testing||now<avoidUntil&&!VisitActive||!allowed||(!manualVisit&&visitor!=null&&!(visitor.Kind==4?M.SeekComfort:M.PlayWithPointer))){
          if(VisitActive)FinishMoment(false);else visitorGate.Reset();return;
       }
       if(!VisitActive&&(now<firstVisit||now<sampleAt))return;
       sampleAt=now+.084;
       var p=MousePoint();double z=size/192.0;
       double u=(p.X-x)/z,v=(p.Y-y)/z;
       var stamp=new ActivityStamp{Size=8};
       bool ok=GetLastInputInfo(ref stamp);
       bool other=ok&&inputStamp!=0&&inputStamp!=stamp.At&&(p-lastSpot).LengthSquared<.16;
       inputStamp=stamp.At;lastSpot=p;
       bool busy=Forms.Control.MouseButtons!=Forms.MouseButtons.None||Forms.Control.ModifierKeys!=Forms.Keys.None||!ok;
       if(busy||other||visitor!=null&&!visitor.Waiting&&!manualVisit&&!SeeThrough.Standard()){
          if(VisitActive)FinishMoment(false);
          visitorGate.Reset();avoidUntil=now+10;return;
       }
       if(visitor!=null){
          if((Math.Abs(u-visitor.AnchorU)>8||Math.Abs(v-visitor.AnchorV)>8)&&now-metAt<.25){FinishMoment(false);return;}
          visitor.Sample(now-metAt,u,v);
          if(visitor.Kind==4&&!visitor.Done){
            if(visitor.Waiting&&passing)passing=!SeeThrough.Set(hwnd,false);
            if(!visitor.Waiting&&!passing){
               if(!SeeThrough.Set(hwnd,true)){FinishMoment(false);return;}
               passing=true;
            }
          }
          if(visitor.Done){FinishMoment(true);return;}
          ShowSpark(visitor.Kind,visitor.U-visitor.DX,visitor.V-visitor.DY,visitor.Contact);
          Locate();return;
       }
       if(practice!=0){
          if(now>practiceEnds){FinishMoment(false);return;}
          if(practice==4){
             if((p-initialPractice).Length>=12)movedForPractice=true;
             if(!movedForPractice||!CursorMoment.Destination(bounds,p,x,size)){entered=-1;return;}
             if(entered<0||(p-stopPoint).Length>3){entered=now;stopPoint=p;return;}
             if(now-entered>=.5&&!Engage(4,u,v,now))FinishMoment(false);
             return;
          }
          if(Math.Sqrt((u-guideX)*(u-guideX)+(v-guideY)*(v-guideY))*z>11){entered=-1;return;}
          if(entered<0)entered=now;
          if(now-entered>=.45&&!Engage(practice,u,v,now))FinishMoment(false);
          return;
       }
       int choice=visitorGate.Observe(now,u,v,true,M.Outfit<6,seeking?4:(visitRandom.Next(100)<54?1:2));
       if(choice>0&&SeeThrough.Standard())Engage(choice,u,v,now);
    }

 }
}
