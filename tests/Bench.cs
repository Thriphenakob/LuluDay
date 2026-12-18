using System;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using System.Diagnostics;
using System.Collections.Generic;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace LuluLife {
public partial class Desktop {
   bool isolatedHost;
   internal void GuideHostCheck(){
      isolatedHost=testing=true;Topmost=false;M.DailyRhythm=false;M.Sleeping=false;M.Rest=85;M.Food=35;M.Strain=2;
      M.HandWalk=true;M.ThrowEnabled=true;M.Zoom=1;M.Mode="";M.Quiet=false;
      L.Away=false;L.Cancel();L.Play("blink");
      bounds=new Rect(-22000,-22000,1600,900);x=-21300;y=-21200;AdjustSize();
      var p=new PanelWindow(this){Topmost=false,ShowActivated=false,WindowStartupLocation=WindowStartupLocation.Manual};
      p.Go(16);p.Show();p.ProbePlayer();
      if(markEnd<=0||gestureMark.Visibility!=Visibility.Visible||Math.Abs(System.Windows.Controls.Canvas.GetLeft(gestureMark)+46-Width/2-47*size/192)>1)
         throw new Exception("desktop hand mark unavailable");
      GestureTick(markEnd+.1);
      if(gestureMark.Visibility==Visibility.Visible)throw new Exception("mark timeout");
      for(int i=0;i<18;i++){
         L.Cancel();L.Play("blink");M.Food=35;M.Rest=85;
         var entry=new PanelWindow(this);entry.ProbeAction(i);
         if(i<4){if(markEnd<=0)throw new Exception("marker "+i);ClearGesture();}
         else if(i<8){if(practice!=i-3)throw new Exception("pointer "+i);FinishMoment(false);}
         else if(i<14){
            if(gameWindow==null||playLife.C.Toy!=i-8)throw new Exception("toy "+i);
            gameWindow.Close();
         }
         else entry.Close();
      }
      Console.WriteLine("All 18 action routes, marker placement and timeout passed");Close();
   }
   internal void TestGameHost(){
      isolatedHost=testing=true;Topmost=false;M.DailyRhythm=false;M.Sleeping=false;M.Rest=84;M.Strain=5;
      L.Away=false;L.Cancel();L.Play("blink");M.Zoom=1;M.Mode="";
      bounds=new Rect(-22000,-22000,1920,1040);x=bounds.Left+1250;y=bounds.Bottom-3;
      WindowStartupLocation=WindowStartupLocation.Manual;Left=x-158;Top=y-260;
      int rendered=0;
      ContentRendered+=(s,e)=>{rendered++;};
      Show();
      var frame=new DispatcherFrame();
      int stage=0;
      var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(220)};
      timer.Tick+=(s,e)=>{
         if(stage==0){StartPlay(false,0);}
         else if(stage==4){
            BoxRect pos;GetWindowRect(hwnd,out pos);
            Console.WriteLine("Return to original canvas after drag: "+x+","+y+" top error="+Math.Abs(pos.top/dpi-y+92+body.Height));
            if(gameWindow!=null||Math.Abs(y-(bounds.Bottom-3-512))>.01||Math.Abs(pos.top/dpi-y+92+body.Height)>1)Environment.ExitCode=7;
            StartPlay(false,0);
         }
         else {
            BoxRect box;GetWindowRect(hwnd,out box);
            double dx=box.left/dpi-gameWindow.Left,dy=box.top/dpi-gameWindow.Top;
            Console.WriteLine("Host swap #"+stage+" rendered="+rendered+" offset="+dx+","+dy+" active="+IsActive);
            if(IsActive||Math.Abs(dx)>1||Math.Abs(dy)>1)Environment.ExitCode=6;
            if(stage==1)StartPlay(false,1);
            else if(stage==2)StartPlay(false,0);
            else if(stage==3){
                var c=playLife.C;double scale=gameWindow.CharacterWidth/236.16;
                var pt=new Point(c.X,c.Y-105);double now=Life.Clock;
                gameWindow.Press(pt,true,now);
                gameWindow.MovePointer(new Point(pt.X,pt.Y-512/scale),now+.8);
                gameWindow.FinishDrag(false,now+1.2);
                gameWindow.Close();
            }
            else {timer.Stop();frame.Continue=false;}
         }
         stage++;
      };
      timer.Start();Dispatcher.PushFrame(frame);Close();
   }
}
public partial class PanelWindow {
   internal void ProbeAction(int i){
       ChooseLesson(i);TryLesson();
       if(i>=14&&page!=new[]{11,12,6,7}[i-14])throw new Exception("destination "+i);
   }
   internal void ProbePlayer(){
       var loop=new DispatcherFrame();int step=0;double frozen=0;
       Exception fail=null;
       var check=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(520)};
       check.Tick+=(s,e)=>{
          try{
             if(IsActive||Left>-1000)throw new Exception("guide is not offscreen");
             if(step==0){
                if(stage.Time<=.1||!guideTimer.IsEnabled)throw new Exception("player didn't start");
                frozen=stage.Time;PauseGuide(true);
             }else if(step==1){
                if(stage.Time!=frozen||guideTimer.IsEnabled)throw new Exception("pause failed");
                PauseGuide(false);
             }else if(step==2){
                if(stage.Time<=frozen)throw new Exception("resume failed");ChooseLesson(8);
             }else if(step==3){
                if(stage.Time<=.1||lesson!=8)throw new Exception("switch failed");
                var older=guideTimer;Go(0);
                if(older.IsEnabled||stage!=null)throw new Exception("timer leaked");
                ChooseLesson(0);
             }else{
                Console.WriteLine("Offscreen playback initial time="+frozen+" restarted="+stage.Time+" width="+stage.ActualWidth+" height="+stage.ActualHeight);
                if(stage.Time<=.1)throw new Exception("page return");
                TryLesson();if(guideTimer!=null)throw new Exception("timer after close");
                check.Stop();loop.Continue=false;
             }
             step++;
          }catch(Exception error){fail=error;check.Stop();loop.Continue=false;}
       };
       check.Start();Dispatcher.PushFrame(loop);
       if(fail!=null)throw fail;
   }
}
class Bench {
 static string Stats(List<double> v){
    var a=v.OrderBy(n=>n).ToArray();return string.Format("avg={0:F3} p50={1:F3} p95={2:F3} max={3:F3} ms",v.Average(),a[a.Length/2],a[(int)(a.Length*.95)],a.Last());
 }
 [STAThread]static void Main(){
   if(Environment.GetEnvironmentVariable("GUIDEHOST")=="1"){
      string path="build/tests/"+Guid.NewGuid().ToString("N");
      System.IO.Directory.CreateDirectory(path);Store.FileName=System.IO.Path.Combine(path,"host.json");
      try{using(var gate=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset)){
         var probe=new Desktop(gate);probe.GuideHostCheck();
      }}catch(Exception ex){Console.WriteLine(ex.ToString());Environment.ExitCode=2;}
      return;
   }
   if(Environment.GetEnvironmentVariable("GUIDE")=="1"){
       try{var path="build/tests/"+Guid.NewGuid().ToString("N");System.IO.Directory.CreateDirectory(path);
           Console.WriteLine(path);Test.GuideChecks(path);Console.WriteLine("Guide OK");}
       catch(Exception ex){Console.WriteLine(ex.ToString());Environment.ExitCode=2;}
       return;
   }
   var art=new Art();if(Environment.GetEnvironmentVariable("VISITS")=="1"){try{Reel.Export(art);}catch(Exception ex){Console.WriteLine(ex.ToString());Environment.ExitCode=2;}return;}if(Environment.GetEnvironmentVariable("MOVIE")=="1"){try{Test.Movie(art,"build/preview");}catch(Exception ex){Console.WriteLine(ex.Message);Environment.ExitCode=2;}return;}if(Environment.GetEnvironmentVariable("PROOF")=="1"){try{Test.PocketChecks(art,"build");}catch(Exception ex){Console.WriteLine(ex.Message);Environment.ExitCode=2;}return;}var l=new Life(new Memory(),art,(DateTime.Today.AddHours(12).ToUniversalTime()-Life.Epoch).TotalSeconds,5);
#if !BEFORE
   if(Environment.GetEnvironmentVariable("DRESS")=="1")art.Wear(3,true);
#endif
   if(Environment.GetEnvironmentVariable("HOSTCHECK")=="1"){
      string path="build/tests/"+Guid.NewGuid().ToString("N");
      System.IO.Directory.CreateDirectory(path);Store.FileName=System.IO.Path.Combine(path,"host.json");
      using(var gate=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset)){
         var probe=new Desktop(gate);probe.TestGameHost();
      }
      return;
   }
   if(Environment.GetEnvironmentVariable("DRAGTEST")=="1"){
      try{
         string path="build/tests/"+Guid.NewGuid().ToString("N");
         System.IO.Directory.CreateDirectory(path);Test.DragChecks(art,path);
         Console.WriteLine(System.IO.File.ReadAllText(path+"/drag-checks.txt"));
      }catch(Exception ex){Console.WriteLine(ex.ToString());Environment.ExitCode=2;}return;
   }
   if(Environment.GetEnvironmentVariable("DRAGPROBE")=="1"){
     foreach(int k in new[]{0,1,2}){
       l.M.Zoom=k;var b=new PlayBridge(l);b.Begin();var a=b.C;
       var w=new PlayDeck(b,new Rect(0,0,1920,1040),900,1037,true);
       double u=w.CharacterWidth/236.16;
       double h=a.Y-96;
       a.Begin(a.X,h);a.Move(a.X,h-650/u);
       Console.WriteLine("zoom {0} drag up 650: actual {1:F1}, window bottom {2:F1} vs usable 1040",k,(Court.Floor-a.Y)*u,w.Top+w.Height);
       a.End(true);for(int j=0;j<120;j++)a.Advance(1.0/60);
       h=a.Y-153;double r=a.X;
       a.Begin(r,h);a.Move(r+15,h);a.Move(r+16,h-420/u);
       Console.WriteLine("rub then pull 420: actual {0:F1}, state {1}",(Court.Floor-a.Y)*u,a.Drag);
       a.End(true);
       a.Begin(a.Bx,a.By);a.Move(a.Bx,a.By-640/u);
       Console.WriteLine("ball drag 640: actual {0:F1}",(Court.Floor-Court.Radius-a.By)*u);
       w.Close();b.Finish();
     }
     return;
   }
   var p=new PlayBridge(l);p.Begin();var d=new PlayDeck(p,new Rect(0,0,1400,950),260,720,true);var c=p.C;
   var target=(FrameworkElement)d;target.Measure(new Size(656,407));target.Arrange(new Rect(0,0,656,407));target.UpdateLayout();
   var rt=new RenderTargetBitmap(656,407,96,96,PixelFormats.Pbgra32);
   var clock=Stopwatch.StartNew();var decode=new List<double>();
   for(int i=0;i<700;i++){double t=clock.Elapsed.TotalMilliseconds;art.Show("walk",21+i%53);if(i>80)decode.Add(clock.Elapsed.TotalMilliseconds-t);}
   Console.WriteLine("Repeated walk frames: "+Stats(decode));
   foreach(int id in new[]{0,1,4}){
     d.Select(id);var frames=new List<double>();var present=new List<double>();
     for(int j=0;j<270;j++){
        double t=clock.Elapsed.TotalMilliseconds;
        if(j%48==0){c.End(false);c.Begin(id==0?c.Bx:id==4?c.X:c.HX,id==0?c.By:id==4?c.Y:c.HY);}
        c.Move(id==1?486+46*Math.Sin(j*.14):328+184*Math.Sin(j*.069),234+27*Math.Cos(j*.1));
        l.Tick(l.Now+1.0/60,true);p.Advance(1.0/60);d.Draw();target.UpdateLayout();
        double mid=clock.Elapsed.TotalMilliseconds;
        rt.Clear();rt.Render(target);if(j>30){frames.Add(mid-t);present.Add(clock.Elapsed.TotalMilliseconds-t);}
     }
     Console.WriteLine(id+" UI+physics: "+Stats(frames)+" including offscreen bitmap: "+Stats(present));c.End(false);
   }
   var q=new List<double>();var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(16)};var frame=new DispatcherFrame();double last=clock.Elapsed.TotalMilliseconds;
   timer.Tick+=(s,e)=>{double now=clock.Elapsed.TotalMilliseconds;q.Add(now-last);last=now;if(q.Count==90){timer.Stop();frame.Continue=false;}};
   timer.Start();Dispatcher.PushFrame(frame);Console.WriteLine("Control (16ms DispatcherTimer alone) "+Stats(q));d.Close();
   // Non-activated off-screen compositor test. Never load the real user profile.
   var z=new Life(new Memory(),art,(DateTime.Today.AddHours(12).ToUniversalTime()-Life.Epoch).TotalSeconds,11);
   var port=new PlayBridge(z);port.Begin();var yard=port.C;
   var world=new PlayDeck(port,new Rect(-22000,-22000,1920,1040),-21500,-20963,false);
   var host=new Window{ShowActivated=false,Focusable=false,Topmost=false,WindowStartupLocation=WindowStartupLocation.Manual,WindowStyle=WindowStyle.None,AllowsTransparency=true,Background=null,ShowInTaskbar=false,Content=world,Left=world.Left,Top=world.Top,Width=world.Width,Height=world.Height};
   double first=-1;
   var intervals=new List<double>();var running=new DispatcherFrame();var watch=new DispatcherTimer{Interval=TimeSpan.FromSeconds(6)};
   watch.Tick+=(s,e)=>{watch.Stop();running.Continue=false;};
   double lastStep=0;var steps=new List<double>();
   double mark=-1,beg=clock.Elapsed.TotalSeconds;
   bool tested=false;
   EventHandler observe=(s,e)=>{
     double t=clock.Elapsed.TotalMilliseconds;
     if(t*.001-beg<.12)return;
     if(!tested){
        tested=true;
        double k=world.CharacterWidth/236.16;
        Func<double,double,bool> hitAt=(xx,yy)=>{
            world.Draw();host.UpdateLayout();
            var pt=new Point(world.OriginX-world.Left+xx*k,world.OriginY-world.Top+yy*k);
            return world.InputHitTest(pt)!=null;
        };
        bool bottom=hitAt(yard.Bx,yard.By)&&hitAt(yard.X,yard.Y-104);
        bool clear=world.InputHitTest(new Point(50,30))==null;
        yard.Begin(yard.X,yard.Y-104);yard.Move(yard.X,yard.Y-104-670/k);
        bool lifted=hitAt(yard.X,yard.Y-104)&&Math.Abs(k*(Court.Floor-yard.Y)-670)<.01;
        yard.End(true);for(int i=0;i<100;i++)yard.Advance(.016);
        yard.Begin(yard.Bx,yard.By);yard.Move(yard.FieldLeft+65,yard.Ceiling+59);
        bool highBall=hitAt(yard.Bx,yard.By)&&Math.Abs(yard.By-yard.Ceiling-59)<.01;
        yard.End(true);
        Console.WriteLine("Window input targets: bottom="+bottom+" clear background="+clear+" tall lift="+lifted+" high ball="+highBall);
        if(!bottom||!clear||!lifted||!highBall)Environment.ExitCode=5;
        yard.Bx=830;yard.By=290;yard.Release(Court.BallState.Waiting,0,0);world.Draw();host.UpdateLayout();
        var at=new Point(world.OriginX-world.Left+yard.Bx*world.CharacterWidth/236.16,world.OriginY-world.Top+290*world.CharacterWidth/236.16);
        var hit=world.InputHitTest(at);Console.WriteLine("Actual WPF target beyond previous stage: "+(hit==null?"missing":hit.GetType().Name)+" (logical x="+at.X+")");
        if(hit==null)Environment.ExitCode=3;
     }
     if(t*.001-beg<.22)return;
     if(mark>0&&t-mark<3.8)return;
     if(first>=0)world.Pulse(Math.Min(.05,(t-first)*.001));first=t;
     if(mark>0)intervals.Add(t-mark);
     mark=t;
     if(yard.Now>lastStep){
        if(lastStep>0)steps.Add((yard.Now-lastStep)*1000);
        lastStep=yard.Now;
     }
     int n=intervals.Count;
     if(n==0||n==60||n==120){
        yard.End(false);world.Select(n==0?0:n==60?1:4);
        yard.Begin(n==0?yard.Bx:n==60?yard.HX:yard.X,n==0?yard.By:n==60?yard.HY:yard.Y);
     }
     yard.Move(n>=60&&n<120?496+32*Math.Sin(n*.19):315+179*Math.Sin(n*.1),256+24*Math.Cos(n*.11));
     if(n>=180)running.Continue=false;
   };
   host.Show();
   var native=new System.Windows.Interop.WindowInteropHelper(host).Handle;
   bool prior=SeeThrough.IsOn(native);
   bool pass=!prior&&SeeThrough.Set(native,true)&&SeeThrough.IsOn(native);
   bool restore=SeeThrough.Set(native,false)&&!SeeThrough.IsOn(native);
   Console.WriteLine("Hit test style on offscreen app: transparent="+pass+" restored="+restore+" active="+host.IsActive);
   if(!pass||!restore||host.IsActive)Environment.ExitCode=4;
   CompositionTarget.Rendering+=observe;watch.Start();
   Dispatcher.PushFrame(running);CompositionTarget.Rendering-=observe;watch.Stop();world.Close();host.Close();
   Console.WriteLine("measured play simulation ticks (ms), n="+steps.Count+" "+(steps.Count>0?Stats(steps):"unavailable"));
   Console.WriteLine("offscreen WPF rendering callbacks during play, n="+intervals.Count+" "+(intervals.Count>1?Stats(intervals):"no callback"));
 }
}
}
