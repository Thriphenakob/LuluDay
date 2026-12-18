using System;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;
namespace LuluLife {
 // Inline scene attached to the original transparent desktop surface. No second window.
 public sealed class PlayDeck:ContentControl {
    readonly Grid root;
    readonly Canvas field,world;
    readonly PlayBridge bridge;
    readonly Court c;
    readonly Life life;
    readonly Props back=new Props(true),front=new Props(false);
    readonly ScaleTransform flip=new ScaleTransform();
    readonly RotateTransform tilt=new RotateTransform();readonly TranslateTransform bodyMove=new TranslateTransform();
    readonly TextBlock speech;
    readonly Border talk;
    readonly Image body;
    readonly Cuddle backHands=new Cuddle(true),frontHands=new Cuddle(false);
    readonly RotateTransform roll=new RotateTransform();
    readonly TranslateTransform orbMove=new TranslateTransform(),ballShadow=new TranslateTransform(),bodyShadow=new TranslateTransform();
    readonly double z;
    readonly Rect area;
    readonly Grab dragHistory=new Grab();
    bool tracking,wide;
    Point lastPointer;
    public bool MovedFloor {get;private set;}
    public double Left,Top,OriginX,OriginY;
    double lastClock,elapsed,active,lastDraw,motionKey=double.NaN;
    int chosen=-1;bool handDrawn,mirrored,ended;
    public bool ShowActivated {get{return false;}}
    public event Action Closed,GrabPet;
    public double CharacterWidth {get{return 192*Court.Scale*z;}}
    public double Center {get{return OriginX+(mirrored?656-c.X:c.X)*z+Court.Scale*z;}}
    public double Base {get{return OriginY+(Court.Floor+16*Court.Scale)*z;}}
    public void Touch(){active=elapsed;}
    T Get<T>(string id)where T:FrameworkElement{return (T)root.FindName(id);}
    public PlayDeck(PlayBridge bridge,Rect area,double center,double baseline,bool testing=false,bool invited=false,int initial=0){
       this.bridge=bridge;life=bridge.L;c=bridge.C;this.area=area;
       using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("Stage.xaml"))root=(Grid)XamlReader.Load(s);
       z=new double[]{112,154,204}[Math.Max(0,Math.Min(2,life.M.Zoom))]/(192*Court.Scale);
       Focusable=false;HorizontalContentAlignment=HorizontalAlignment.Left;VerticalContentAlignment=VerticalAlignment.Top;
       world=new Canvas{Background=null};world.Children.Add(root);Content=world;
       field=Get<Canvas>("CourtView");speech=Get<TextBlock>("Speech");talk=Get<Border>("Talk");
       body=Get<Image>("Body");var group=new TransformGroup();
       group.Children.Add(flip);group.Children.Add(tilt);group.Children.Add(bodyMove);body.RenderTransform=group;
       field.Children.Insert(field.Children.IndexOf(body),back);field.Children.Insert(field.Children.IndexOf(talk),front);
       field.Children.Insert(field.Children.IndexOf(body),backHands);
       field.Children.Insert(field.Children.IndexOf(body)+1,frontHands);
       backHands.RenderTransform=frontHands.RenderTransform=new ScaleTransform(Court.Scale,Court.Scale);
       back.C=c;front.C=c;
       var orb=Get<Border>("Orb");orb.RenderTransformOrigin=new Point(.5,.5);
       var motion=new TransformGroup();motion.Children.Add(roll);motion.Children.Add(orbMove);orb.RenderTransform=motion;
       Get<Ellipse>("BallShadow").RenderTransform=ballShadow;
       Get<Ellipse>("Shadow").RenderTransform=bodyShadow;
       field.MouseLeftButtonDown+=(s,e)=>{
          if(Press(e.GetPosition(field),body.IsMouseOver,Life.Clock)){
             if(!field.CaptureMouse()||!field.IsMouseCaptured)FinishDrag(true,Life.Clock);
             else if(bridge.Inviting)bridge.Accepted();
             e.Handled=true;
          }else if(body.IsMouseOver&&GrabPet!=null){e.Handled=true;GrabPet();}
       };
       field.MouseMove+=(s,e)=>{if(tracking)MovePointer(e.GetPosition(field),Life.Clock);};
       field.MouseLeftButtonUp+=(s,e)=>{
          if(!tracking)return;
          double t=Life.Clock;MovePointer(e.GetPosition(field),t);FinishDrag(false,t);e.Handled=true;
       };
       field.LostMouseCapture+=(s,e)=>{if(tracking&&!field.IsMouseCaptured)FinishDrag(true,Life.Clock);};
       Unloaded+=(s,e)=>{if(tracking)FinishDrag(true,Life.Clock);};
       Setup(invited?0:initial,center,baseline,invited);
    }
    internal bool Press(Point q,bool onBody,double t){
       if(ended)return false;
       if(tracking||c.Drag!=0)FinishDrag(true,t);
       Touch();c.Begin(q.X,q.Y,onBody);
       if(c.Drag==0)return false;
       tracking=true;
       lastPointer=new Point(q.X*z,q.Y*z);
       dragHistory.Begin(lastPointer,lastPointer,t);
       return true;
    }
    internal void MovePointer(Point q,double t){
       if(!tracking||c.Drag==0)return;
       lastPointer=new Point(q.X*z,q.Y*z);
       dragHistory.SampleAt(lastPointer,t);
       c.Move(q.X,q.Y);
    }
    internal void FinishDrag(bool cancel,double t){
       tracking=false;
       Vector velocity;
       bool toss=dragHistory.End(lastPointer,t,!cancel&&c.FreeThrow&&c.Drag==2,out velocity);
       if(c.Toy==0&&wide){
          // A slow release moves the play height. A deliberate throw keeps gravity.
          double delta=c.Drag==2?(toss?Math.Max(0,c.Y-Court.Floor):c.Y-Court.Floor):
                       c.Drag==1?Math.Max(0,c.By+Court.Radius-Court.Floor):0;
          if(Math.Abs(delta)>.001){
             OriginY+=delta*z;UpdateTransform();c.Rebase(delta);MovedFloor=true;
          }
       }
       c.End(cancel||c.Drag==2&&!toss);
       if(field.IsMouseCaptured)field.ReleaseMouseCapture();
    }
    internal void CheckPointer(bool captured,bool pressed,double t){
       if(tracking&&(c.Drag==0||!captured||!pressed))FinishDrag(true,t);
    }
    void UpdateTransform(){
       if(wide){
          c.Ceiling=(area.Top-OriginY)/z;
          c.DropLimit=Court.Floor+(area.Bottom-3-Base)/z;
       }
       root.RenderTransform=new MatrixTransform(mirrored?-z:z,0,0,z,OriginX-Left+(mirrored?656*z:0),OriginY-Top);
    }
    void Setup(int n,double center,double baseline,bool invited){
       c.FieldLeft=0;c.FieldRight=656;c.Ceiling=0;c.DropLimit=Court.Floor;
       c.FreeThrow=life.M.ThrowEnabled;c.DesktopToy=true;front.Glove=life.M.LittleHand;
       if(!invited)bridge.Select(n);
       wide=n==0||n==2||n==5;
       if(wide){
          center=Court.Clip(center,area.Left+CharacterWidth*.46,area.Right-CharacterWidth*.46);
          baseline=Court.Clip(baseline,area.Top+208*Court.Scale*z,area.Bottom-3);
       }
       double middle=area.Left+area.Width*.5;
       mirrored=n!=0&&n!=4&&center>middle;
       double anchor=center/z-Court.Scale;
       double local=n==0?(center>middle?450:206):c.X;
       OriginX=(anchor-(mirrored?656-local:local))*z;
       OriginY=baseline-(Court.Floor+16*Court.Scale)*z;
       if(n==4){
         // Accommodate the complete pendulum arc without enlarging the sprite.
         OriginX=Court.Clip(OriginX,area.Left-37*z,area.Right-619*z);
       }
       if(n==3)OriginX=Court.Clip(OriginX,area.Left-210*z,area.Right-564*z);
       if(n==1)OriginX=Court.Clip(OriginX,area.Left,area.Right-656*z);
       Left=wide?area.Left:OriginX;
       Top=wide?area.Top:OriginY;
       if(n==4&&Top<area.Top-8*z)Top=OriginY=area.Top-8*z;
       Width=world.Width=wide?area.Width:656*z;
       Height=world.Height=wide?area.Height:(OriginY-Top)+362*z;
       if(wide){
         c.FieldLeft=mirrored?656-(area.Right-OriginX)/z:(area.Left-OriginX)/z;
         c.FieldRight=c.FieldLeft+area.Width/z;
       }
       UpdateTransform();
       talk.RenderTransformOrigin=new Point(.5,.5);talk.RenderTransform=new ScaleTransform(mirrored?-1.0:1,1);
       if(invited)bridge.Invite(local);
       else if(n==0){
          c.X=local;c.Y=Court.Floor;c.V=c.Vy=c.Turn=c.Air=c.Reach=c.Lean=c.PetAngle=0;
          c.Release(Court.BallState.Waiting,0,0);c.Bx=local+(center>middle?-1:1)*175;c.By=Court.Floor-Court.Radius;
       }
       c.Advance(0);Draw();
    }
    public bool AdvanceInvitation(double seconds){
       if(!bridge.Inviting)return false;
       if(seconds>=14)bridge.Independent();
       return seconds>=25;
    }
    public void Pulse(double dt){
       if(ended)return;
       elapsed+=dt;
       if(tracking){
          double t=Life.Clock;
          CheckPointer(field.IsMouseCaptured,Mouse.LeftButton==MouseButtonState.Pressed,t);
          if(tracking)MovePointer(Mouse.GetPosition(field),t);
       }
       if(elapsed-lastClock>=.16){lastClock=elapsed;life.Tick(Life.Clock,true);}
       if(c.Drag!=0||c.ActiveToy)active=elapsed;
       if(!life.AvailableForPlay||elapsed-active>90||AdvanceInvitation(elapsed)){Close();return;}
       int previousToy=c.Toy;bridge.Advance(Court.Clip(dt,0,.10));
       if(c.Toy==5&&c.Taken&&c.TakenFor>2.52){Close();return;}
       if(c.Toy==0&&previousToy!=0){Close();return;}
       if(c.Interacting||c.Ball!=Court.BallState.Waiting||Math.Abs(c.V)>.01||Math.Abs(c.Turn)>.01||c.HandFade>.01||elapsed-lastDraw>1.0/55||c.Toy!=0){lastDraw=elapsed;Draw();}
    }
    public void Select(int n){
       if(n<0||n>5||ended)return;
       Touch();FinishDrag(true,Life.Clock);
       double x=Center,y=Base;Setup(n,x,y,false);
    }
    public void Close(){
       if(ended)return;
       ended=true;FinishDrag(true,Life.Clock);if(Closed!=null)Closed();
    }
    public void Draw(){
       if(c.Drag==0&&tracking)FinishDrag(true,Life.Clock);
       double key=c.Toy==1?c.Contest+c.HX+c.HY+c.Tension+c.Grip+(c.Round>0?c.Now:0):
             c.Toy==4?c.AngleS:c.Toy==2?c.HX+c.HY*.77+c.Contact+(c.NoCone?10000:0):
             c.Toy==3?c.HX+c.HY*.72+c.Amused:c.Toy==5?c.HX+c.HY*.7+c.InReach+(c.Taken?10000:0):0;
       bool dirty=key!=motionKey||chosen!=c.Toy||c.Drag>0;
       if(dirty&&(c.Toy==1||c.Toy==4||c.Toy==5||chosen!=c.Toy))back.InvalidateVisual();
       if(dirty||c.HandFade>.001||handDrawn)front.InvalidateVisual();
       motionKey=key;
       handDrawn=c.HandFade>.001;
       bool replace=front.Glove&&(c.Drag==3||c.Drag==5)&&c.HandFade>.17||c.Toy==3&&c.Drag==4;
       if(field.ForceCursor!=replace){field.ForceCursor=replace;field.Cursor=replace?Cursors.None:null;}
       var bmp=life.Art.Show(c.Pose,c.Frame,c.Flip!=mirrored);if(body.Source!=bmp)body.Source=bmp;
       double hold=c.CuddleAge,amount=hold>0?Cuddle.Ease(hold/.53):0;
       bodyMove.X=c.X-95*Court.Scale;bodyMove.Y=c.Y-192*Court.Scale+Court.Scale*Cuddle.Lift(amount,hold);
       backHands.State(life.M.CuppedHands?amount:0,hold);frontHands.State(life.M.CuppedHands?amount:0,hold);
       if(amount>0){
          Canvas.SetLeft(backHands,bodyMove.X);Canvas.SetLeft(frontHands,bodyMove.X);
          Canvas.SetTop(backHands,c.Y-192*Court.Scale);Canvas.SetTop(frontHands,c.Y-192*Court.Scale);
       }
       flip.ScaleX=c.Flip?-1:1;tilt.Angle=c.PetAngle*180/Math.PI;
       double ground=c.Toy==0?Math.Max(Court.Floor,Math.Max(c.Y,c.By+Court.Radius)):Court.Floor;
       var shadow=Get<Ellipse>("Shadow");shadow.Width=Math.Max(32,110-.34*(ground-c.Y));
       bodyShadow.X=c.X-shadow.Width/2;bodyShadow.Y=ground-7;
       var orb=Get<Border>("Orb");var bs=Get<Ellipse>("BallShadow");
       orb.Visibility=bs.Visibility=c.Toy!=0||c.Ball==Court.BallState.Caught||c.Sleeping?Visibility.Hidden:Visibility.Visible;
       roll.Angle=c.Angle*180/Math.PI;orbMove.X=c.Bx-Court.Radius;orbMove.Y=c.By-Court.Radius;
       ballShadow.X=c.Bx-18;ballShadow.Y=ground-4;
       chosen=c.Toy;
       string words=bridge.Bubble;
       talk.Visibility=words==""?Visibility.Collapsed:Visibility.Visible;
       if(words!=""){
          if(speech.Text!=words){speech.Text=words;talk.Measure(new Size(260,80));}double w=talk.DesiredSize.Width,h=talk.DesiredSize.Height;
          double a=c.X-w*.5,b=c.Y-210-h;
          if(b<10||chosen==4){a=c.X<330?c.X+78:c.X-w-78;b=Math.Max(12,c.Y-160);}
          Canvas.SetLeft(talk,Court.Clip(a,c.FieldLeft+5,c.FieldRight-5-w));Canvas.SetTop(talk,b);
       }
    }
    public void Snapshot(string file){
       Draw();var transform=root.RenderTransform;var mir=talk.RenderTransform;root.RenderTransform=Transform.Identity;talk.RenderTransform=Transform.Identity;
       root.Background=UI.Paint("F8F5EE");Test.Export(root,656,362,file);root.Background=null;
       root.RenderTransform=transform;talk.RenderTransform=mir;
    }
 }
 public partial class Desktop {
    PlayBridge playLife;
    PlayDeck gameWindow;
    readonly LocalHints workHints=new LocalHints();
    void PlaceProps(PlayDeck view){
       Width=view.Width;Height=view.Height;
       if(hwnd!=IntPtr.Zero)SetWindowPos(hwnd,IntPtr.Zero,(int)Math.Round(view.Left*dpi),(int)Math.Round(view.Top*dpi),(int)Math.Round(Width*dpi),(int)Math.Round(Height*dpi),0x0014);
       winX=winY=int.MinValue;
    }
    public void StartPlay(bool invited=false,int initial=0){
       ClearGesture();
       if(VisitActive||passing)FinishMoment(false);
       if(initial==5&&L.AvailableForPlay&&(M.Food>=94||L.Now-M.LastSnack<20)){L.Eat("rice");if(!L.PlayVoice)L.SpeechEnd=0;Draw();return;}
       if(stroll.Active)EndHand(true);
       if(panel!=null)panel.Close();
       if(held||flying||closed)return;
       if(gameWindow!=null){gameWindow.Select(initial);PlaceProps(gameWindow);return;}
       L.Tick(Life.Clock,true);
       if(!L.AvailableForPlay){Menu(13);return;}
       if(playLife==null)playLife=new PlayBridge(L);
       L.NextBall();playLife.Begin();
       if(!testing){if(!ValidLocation())ResetPlace();SetBounds(x,y-body.Height*.45);Constrain();}
       double oldX=x,oldY=y;
       var w=new PlayDeck(playLife,bounds,x,y,false,invited,initial);
       gameWindow=w;
       w.Closed+=()=>{
          gameWindow=null;bool auto=playLife.Inviting;
          x=auto||playLife.C.Toy!=0&&playLife.C.Toy!=5?oldX:w.Center;y=w.MovedFloor?w.Base:oldY;
          playLife.Finish();
          if(!closed){
             Content=canvas;Width=316;AdjustSize();L.NextBall();lastTick=Life.Clock;
             winX=winY=int.MinValue;ResolveDrop();Draw();Save();
          }
       };
       w.GrabPet+=()=>{w.Close();StartGrab();};
       Content=w;PlaceProps(w);lastTick=Life.Clock;
    }
 }
}
