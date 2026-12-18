using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls.Primitives;
namespace LuluLife {
 public static partial class Test {
  public static void Movie(Art a,string path){
    Directory.CreateDirectory(path);
    double noon=(DateTime.Today.AddHours(12).ToUniversalTime()-Life.Epoch).TotalSeconds;
    Store.FileName=Path.Combine(path,"sample.json");
    using(var gate=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset)){
       var desktop=new Desktop(gate);desktop.Movie(path,noon);desktop.Close();
    }
    var l=new Life(new Memory(),a,noon,127);l.Cancel();l.M.Outfit=3;l.ShowOff(false);
    int w=768,h=262;

    for(int j=0;j<96;j++){
       double now=noon+j/24.0,phase=(1-Math.Cos(Math.PI*2*j/96))*.5;
       var dv=new DrawingVisual();
       using(var g=dv.RenderOpen()){
         g.DrawRectangle(UI.Paint("FFF9F0"),null,new Rect(0,0,w,h));
         g.DrawRectangle(UI.Paint("F1E3CA"),null,new Rect(0,200,w,h-200));
         for(int n=0;n<4;n++){
           int center=96+192*n;
           g.DrawEllipse(UI.Paint("E1CFAE"),null,new Point(center,211),44,6);
           bool mirror=n==0&&l.SpinMirror(now);
           string pose=n==0?"spin":n==1?"proud":n==2?"doze":"pillow";
           int idx=n==0?l.FrameIndex(now):n==1?(int)(6+phase*58):n==2?9+(int)(phase*62):5+(int)(phase*56);
           a.Wear(n==0?3:n==1?5:6,n==1);
           a.Show(pose,idx,mirror);
           var im=BitmapSource.Create(192,208,96,96,PixelFormats.Bgra32,null,a.Pixels(),768);
           int sx=center+(n==0?(int)Math.Round(l.SpinOffset(now)):0);
           g.PushTransform(new ScaleTransform(mirror?-1:1,1,sx,0));
           g.DrawImage(im,new Rect(sx-96,19,192,208));g.Pop();
           var title=new FormattedText(new[]{"转身亮相","得意一下","困得点头","枕着入睡"}[n],System.Globalization.CultureInfo.GetCultureInfo("zh-CN"),FlowDirection.LeftToRight,new Typeface("Microsoft YaHei UI"),15,UI.Paint("66472E"),1.0);
           g.DrawText(title,new Point(center-title.Width/2,229));
         }
       }
       var image=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);image.Render(dv);
       var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(image));
       using(var file=File.Create(Path.Combine(path,"look"+j.ToString("000")+".png")))encoder.Save(file);
    }
  }
  public static void PocketChecks(Art art,string folder){
    double noon=(DateTime.Today.AddHours(12).ToUniversalTime()-Life.Epoch).TotalSeconds;
    var l=new Life(new Memory(),art,noon,410);l.Cancel();l.M.Outfit=6;art.Wear(6,false);
    Check(art.Clips.ContainsKey("spin")&&art.Clips.ContainsKey("soft"),"showcase clips available");
    l.M.Outfit=3;l.ShowOff(false);Check(l.Pose=="spin"&&l.SpinMirror(noon)&&l.FrameIndex(noon)==53&&l.FrameIndex(noon+1.38)<4&&l.FrameIndex(noon+3)==53&&!l.SpinMirror(noon+2.87),"front to back and front turn with proper direction");
    l.M.Outfit=7;l.ShowOff(false);Check(l.Pose=="proud","dinosaur gesture");
    l.M.Outfit=6;l.ShowOff(false);Check(l.Pose=="bashful","pajama reaction");l.ShowOff(true);Check(l.Pose=="pocket","bag adjustment");
    l.M.Quiet=true;l.Play("resting");l.ShowOff(false);Check(l.Pose=="resting","no forced show in quiet mode");
    l.M.Quiet=false;l.EndHug();Check(l.Pose=="beam"&&l.M.LastComfort==l.Now,"normal desktop hug");
    l.StartThrow();Check(l.Landed()&&l.Pose=="soft"&&l.FrameIndex(noon+.42)<20,"happy landing uses compact laugh");
    l.M.Quiet=true;l.StartThrow();Check(l.Landed()&&l.SpeechEnd<=l.Now,"quiet mode keeps happy visual without dialogue");
    l.M.Quiet=false;l.StartThrow();Check(!l.Landed()&&l.Pose=="pout","no giggle on repeated hard tosses");
    l.M.Sleeping=true;l.Play("sleep");l.EndHug();Check(l.Pose=="sleep"&&!l.Landed(),"respect deep sleep");
    l.M.Sleeping=false;l.M.Quiet=false;
    var detector=new WaveDetector();bool ok=false;
    for(int n=0;n<28;n++)ok|=detector.Pass(.5+.2*Math.Sin(n*.54),.37,20+n*.055);
    Check(ok&&!detector.Pass(.5,.37,24),"wave greeting and cooldown");
    using(var stream=System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("giggle.wav"))Check(stream==null,"no giggle audio resource");
    foreach(int zoom in new[]{0,1,2})foreach(int side in new[]{0,1})foreach(int toy in new[]{0,1,2,3,4}){
       var z=new Life(new Memory{Zoom=zoom},art,noon,1);var b=new PlayBridge(z);b.Begin();var c=b.C;
       double home=side==0?322:1590;
       var w=new PlayDeck(b,new Rect(0,0,1920,1080),home,1034,true,false,toy);
       Check(Math.Abs(w.CharacterWidth-new[]{112,154,204}[zoom])<.01&&Math.Abs(w.Center-home)<1&&Math.Abs(w.Base-1034)<1,"same size and anchor on desktop "+toy+"/"+zoom+"/"+side);
       w.Measure(new Size(w.Width,w.Height));w.Arrange(new Rect(0,0,w.Width,w.Height));w.UpdateLayout();
       if(toy==0){
          c.Begin(c.Bx,c.By);c.Move(1050,145);Check(c.Bx>656&&c.Drag==1,"ball travels outside old fixed stage");
          c.End(true);
          c.Bx=side==0?900:-150;c.By=290;c.Release(Court.BallState.Waiting,0,0);w.Draw();w.UpdateLayout();
          Point q=new Point(w.OriginX-w.Left+c.Bx*w.CharacterWidth/236.16,w.OriginY-w.Top+290*w.CharacterWidth/236.16);
          var hit=VisualTreeHelper.HitTest(w,q);
          Check(hit!=null,"extended ball has a visible target "+q+" zoom "+zoom+" side "+side+" width "+w.Width);
          c.Begin(c.Bx,c.By);c.Move(612,200);c.End(false);
          Check(c.Drag==0,"release in desktop region");
       }
       w.Close();b.Finish();
    }
    string file=Store.FileName;Store.FileName=Path.Combine(folder,"inline-sandbox.json");
    using(var gate=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset)){
       var sample=new Desktop(gate);
       sample.TestProps();
       sample.Close();
    }
    Store.FileName=file;
    var sheet=new UniformGrid{Rows=6,Columns=6,Background=Brushes.FloralWhite};
    var names="blink soft walk lift spin grump stretcharm wait ice juggle jump arms pocket beam clap proud doze snooze desk read paper notes slump stretch sleep sleep sleep sleep sleep sleep pillow pillow pillow pillow pillow pillow".Split(' ');
    int[] ids={34,36,35,24,14,28,45,42,37,24,18,26,23,18,36,41,50,50,49,42,48,45,32,35,16,22,29,35,56,86,11,17,23,33,65,110};
    for(int i=0;i<ids.Length;i++){
      art.Show(names[i],ids[i]);var im=BitmapSource.Create(192,208,96,96,PixelFormats.Bgra32,null,art.Pixels(),768);
      sheet.Children.Add(UI.Pic(im,181));
    }
    Export(sheet,1008,1100,Path.Combine(folder,"pj.png"));art.Wear(0,false);
  }
 }
 public partial class Desktop {
   internal void TestProps(){
     testing=true;M.Sleeping=false;L.Away=false;M.DailyRhythm=false;M.Rest=88;M.Strain=4;L.Cancel();L.Play("blink");M.Mode="";
     x=395;y=507;AdjustSize();bounds=new Rect(0,0,1600,900);
     double start=L.Now;
     var hand=new Point(x+size*.245,y-size*.30);grab.Begin(hand,new Point(x,y),start);
     if(!TryHand(hand,start))throw new Exception("hand on desktop");
     for(int j=1;j<=60;j++)LeadAt(start+j/60.0,new Point(hand.X+j*2,hand.Y));
     if(!stroll.Active||x<461||Math.Abs(y-507)>.01)throw new Exception("desktop movement");
     EndHand(true);if(held||stroll.Active||flying)throw new Exception("hand release");
     var crown=new Point(x,y-size*.77);
     grab.Begin(crown,new Point(x,y),start+2);
     startPoint=lastRub=crown;lastRubTime=start+2;touchHead=true;rubbing=false;
     FollowDrag(new Point(x+size*.10,crown.Y),start+2.04);
     if(!rubbing||grab.Moved)throw new Exception("gentle desktop stroke");
     FollowDrag(new Point(x+size*.09,crown.Y-110),start+2.38);
     if(rubbing||!grab.Moved||Math.Abs(y-397)>.01)throw new Exception("release stroke into desktop drag");
     grab.Held=false;L.ReleaseCarry();L.Cancel();L.Play("blink");
     var first=Content;double width0=Width;
     foreach(int id in new[]{0,1,2,3,4,5}){
        StartPlay(false,id);
        if(gameWindow==null||Content!=gameWindow||IsVisible||Math.Abs(size-gameWindow.CharacterWidth)>.01)throw new Exception("inline mounting "+id);
        gameWindow.Pulse(.016);gameWindow.Close();
        if(Content!=first||gameWindow!=null||Math.Abs(Width-width0)>.01)throw new Exception("inline restoration");
     }
   }
   internal void Movie(string dir,double noon){
     testing=true;M.DailyRhythm=false;M.Sleeping=false;M.Rest=88;M.Strain=7;M.Quiet=false;M.ThrowEnabled=true;L.Away=false;
     M.Zoom=2;M.Outfit=4;M.Bag=false;Art.Wear(M.Outfit,M.Bag);AdjustSize();
     L.Tick(noon,true);L.Cancel();L.Play("blink");bounds=new Rect(0,0,680,440);
     x=169;y=432;int ground=-1;
     grab.Begin(new Point(169,332),new Point(x,y),noon);
     for(int j=0;j<148;j++){
       double now=noon+j/30.0;L.Tick(now,true);
       if(j<42){
          double progress=Clamp(j/15.0,0,1);FollowDrag(new Point(169+progress*31,332-progress*101),now);
       }else if(j<48){
          FollowDrag(new Point(200+44*(j-41),231-8*(j-41)),now);
       }else if(j==48){
          Vector speed;flying=grab.End(new Point(508,175),now,true,out speed);
          velocityX=speed.X;velocityY=speed.Y;
          L.ReleaseCarry();L.StartThrow();
       }
       if(flying){for(int step=0;step<4&&flying;step++)Physics(1.0/120);if(!flying)ground=j;}
       if(ground>0&&now>L.Until&&L.After!="")L.Play("beam");
       Draw();
       var dv=new DrawingVisual();
       using(var draw=dv.RenderOpen()){
         draw.DrawRectangle(UI.Paint("FFFAEF"),null,new Rect(0,0,680,464));
         draw.DrawRectangle(UI.Paint("F1E2C8"),null,new Rect(0,404,680,60));
         draw.DrawEllipse(UI.Paint("DEC49C"),null,new Point(x,417),Math.Max(19,48-(432-y)*.1),6);
         draw.DrawImage(body.Source,new Rect(x-size/2,y-body.Height,size,body.Height));
       }
       var frame=new RenderTargetBitmap(680,464,96,96,PixelFormats.Pbgra32);frame.Render(dv);
       var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(frame));
       using(var f=File.Create(Path.Combine(dir,"toss"+j.ToString("000")+".png")))enc.Save(f);
     }
     if(ground<0)throw new Exception("Throw not completed");
     File.WriteAllText(Path.Combine(dir,"impact.txt"),ground.ToString());
   }
 }
}
