using System;
using System.IO;
using System.Windows;
namespace LuluLife {
 public static partial class Test {
   static void Steps(PlayBridge p,double s){
     while(s>.0001){double dt=Math.Min(.016,s);p.L.Tick(p.L.Now+dt,true);p.Advance(dt);s-=dt;}
   }
   static void TeaseCone(PlayBridge p){
      var c=p.C;c.Begin(c.HX,c.HY);
      for(int i=0;i<3;i++){
         c.Move(c.X,252);Steps(p,.16);c.Move(Math.Min(609,c.X+168),231);Steps(p,.27);c.Move(609,254);Steps(p,.35);
      }
   }
   static void PlayChecks(Art a,string folder){
     double t=(DateTime.Today.AddHours(12).ToUniversalTime()-Life.Epoch).TotalSeconds;
     Func<Life> fresh=()=>new Life(new Memory(),a,t,17);
     string initial=Store.FileName;
     Store.FileName=Path.Combine(folder,"panel-sandbox.json");
     using(var gate=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset)){
       var host=new Desktop(gate);
       host.M.Sleeping=false;host.M.DailyRhythm=false;host.L.Away=false;
       host.L.Tick(t,true);
       var pw=new PanelWindow(host);pw.Go(2);Export((UIElement)pw.Content,402,(int)Math.Ceiling(pw.Height),Path.Combine(folder,"entry.png"));foreach(int page in new[]{0,11,12,13,14,15}){pw.Go(page);Export((UIElement)pw.Content,402,(int)Math.Ceiling(pw.Height),Path.Combine(folder,"home"+page+".png"));}pw.Close();host.Close();
     }
     Store.FileName=initial;
     var l=fresh();var p=new PlayBridge(l);p.Begin();var d=new PlayDeck(p,new Rect(0,0,1500,950),242,837,true);
     d.Select(1);Steps(p,.2);d.Snapshot(Path.Combine(folder,"tug.png"));
     var c=p.C;c.Begin(c.HX,c.HY);c.Move(568,258);Steps(p,2.9);
     Check(c.Won==1&&p.LastKey=="playTugMore"&&p.Bubble!=""&&l.Thought==p.Bubble,"shared tug speech and thought");
     d.Snapshot(Path.Combine(folder,"lost.png"));
     l.M.Quiet=true;Check(p.Bubble=="","existing quiet mode mutes play speech immediately");l.M.Quiet=false;
     d.Select(2);double prev=l.M.Mood,food=l.M.Food;TeaseCone(p);
     Check(c.Upset&&p.LastKey=="playHuff"&&p.Bubble!=""&&l.M.Mood<prev,"frustration on main memory");
     d.Snapshot(Path.Combine(folder,"sulk.png"));
     c.Move(c.X,252);Steps(p,1.01);
     Check(p.LastKey=="playOkay"&&l.M.Mood>prev&&l.M.Food>food&&l.M.LastIce>t,"real feed and reconciliation");
     d.Snapshot(Path.Combine(folder,"fed.png"));p.Finish();
     Check(l.M.PlayMemoryUntil>l.Now&&l.Thought==l.M.PlayMemory,"play impression survives closing toys");
     Steps(p,10);p.Begin();d.Select(2);Check(c.NoCone,"closing toy does not bypass ice cooldown");
     d.Select(3);c.Begin(c.X,275);for(int j=0;j<40;j++){c.Move(c.X+27*Math.Sin(j*.21),275);Steps(p,.019);}
     Check(p.LastKey=="playTickle"&&c.Pose=="beam","gentle smile event");d.Snapshot(Path.Combine(folder,"tickle.png"));
     d.Select(4);c.Begin(c.X,c.Y);c.Move(520,230);Steps(p,.51);c.End(false);Steps(p,.7);
     Check(c.Swings>0&&p.LastKey=="playSwing","swing events");d.Snapshot(Path.Combine(folder,"swing.png"));
     d.Select(0);Steps(p,.1);c.Bx=c.X+130;c.By=Court.Floor-65;c.Release(Court.BallState.Thrown,-623,-111);Steps(p,.5);
     Check(c.M.Catches==1&&p.LastKey=="playCaught","real catch event");d.Snapshot(Path.Combine(folder,"ball.png"));
     p.Finish();d.Close();
     l=fresh();l.M.Voice=0;p=new PlayBridge(l);p.Begin();p.Select(2);TeaseCone(p);Check(p.Bubble==""&&p.C.Upset,"zero voice retains action");
     l.M.Sleeping=true;Check(!l.AvailableForPlay,"sleep gate");
     l=fresh();l.M.Quiet=true;p=new PlayBridge(l);p.Begin();p.Select(2);TeaseCone(p);p.C.End(false);
     Check(p.C.Upset&&p.Bubble==""&&l.SpeechEnd<=l.Now,"quiet throughout tease");
     p.Finish();l.Tick(l.Now+2,true);p.Begin();p.Select(2);
     Check(p.C.Upset&&p.Bubble=="","anger persists when picking up toys again");
     p.Finish();l.Tick(l.Now+18,true);p.Begin();p.Select(2);
     Check(!p.C.Upset&&l.M.PlayMemoryUntil<l.Now,"ice anger expires while away from toys");
     l.M.Quiet=false;p.Select(1);p.Level();
     string save=Path.Combine(folder,"level.json");Store.Save(save,l.M);
     Check(Store.Load(save).OriginalPower,"challenge choice saved");
     l=fresh();p=new PlayBridge(l);p.Begin();p.Select(2);
     var movie=new PlayDeck(p,new Rect(0,0,1300,840),270,700,true,false,2);c=p.C;c.Begin(c.HX,c.HY);
     string frames=Path.Combine(folder,"ice");Directory.CreateDirectory(frames);
     int highestMiss=0;
     for(int frame=0;frame<126;frame++){
        for(int step=0;step<3;step++){
          double time=(frame*3+step)/45.0;
          double away=Math.Min(1,Math.Abs((time%1.34)-.65)*3.3);
          if(time>3.72)away=Math.Min(1,Math.Max(0,(5.38-time)*2.4));
          double side=time<.65?1:time<1.99?-1:1;
          double px=time<.38?494-time*450:c.X+95*away*side;
          c.Move(px,253-58*away);
          Steps(p,1.0/45);highestMiss=Math.Max(highestMiss,c.Tease);
        }
        movie.Snapshot(Path.Combine(frames,frame.ToString("000")+".png"));
     }
     movie.Close();Check(highestMiss==3&&c.M.MadeUp&&c.M.Snacks==1,"end to end ice reconciliation, count "+highestMiss);File.WriteAllText(Path.Combine(folder,"PlayChecks.txt"),"passed: menu, play, tug, speech, silent, muted, recovery, cooldown, gestures, return, persistence");
   }
 }
}
