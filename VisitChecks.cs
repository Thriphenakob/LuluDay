using System;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Controls;

using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
namespace LuluLife {
 public static partial class Test {
   static void VisitChecks(Art art,string dir){
     var gate=new VisitorGate();
     Check(gate.Observe(1,87,-83,true,true,1)==0,"not triggered at start inside");
     gate.Observe(2,160,-72,true,true,1);
     gate.Observe(2.1,83,-81,true,true,1);
     Check(gate.Observe(2.35,83,-81,true,true,1)==0,"fast pass ignored");
     Check(gate.Observe(3.34,83,-81,true,true,1)==1,"stopped at shoulder");
     Check(gate.Observe(6,83,-81,true,true,2)==0,"must leave and re-enter");
     gate.Observe(7,-160,-74,true,true,2);gate.Observe(7.4,-90,-73,true,true,2);
     Check(gate.Observe(8.7,-90,-73,true,true,2)==2,"hug from left");
     gate.Observe(10,0,-243,true,true,1);gate.Observe(10.15,0,-195,true,true,1);
     Check(gate.Observe(11.42,0,-195,true,true,1)==3,"orange");
     gate.Observe(12,0,-245,true,true,1);gate.Observe(12.1,0,-195,true,false,1);
     Check(gate.Observe(15,0,-195,true,false,1)==0,"no tangerine under a hood");
     foreach(int kind in new[]{1,2,3})foreach(int side in new[]{-1,1}){
        var u=kind==3?0:side*81;
        double v=kind==3?-196:kind==2?-78:-86;
        var f=new CursorMoment(kind,u,v);
        for(int n=0;n<220;n++){
           f.Sample(n/60.0,u,v);
           if(f.Done)break;
           Check(f.Frame>=0&&f.Frame<art.Clips[f.Clip].Offsets.Length,"mapped video frame");
        }
        Check(f.Done&&f.Met&&f.DX==0&&f.DY==0,"visitor returns to starting location");
        var tap=new CursorMoment(kind,u,v);tap.Sample(.55,u,v);var x=tap.DX;tap.Sample(.6,u+120,v);tap.Sample(.72,u+370,v);
        Check(Math.Abs(tap.DX)<=Math.Abs(x),"no chasing after release");tap.Sample(1.06,u+410,v);Check(tap.Done,"early departure");
     }
     double noon=(DateTime.Today.AddHours(12).ToUniversalTime()-Life.Epoch).TotalSeconds;
     var l=new Life(new Memory(),art,noon,9);l.Cancel();l.Play("blink");
     Check(l.MayVisit(false),"day idle");
     l.M.Quiet=true;Check(!l.MayVisit(false)&&!l.MayVisit(true),"quiet blocks visitors");
     l.M.Quiet=false;l.ManualWork();Check(!l.MayVisit(false)&&!l.MayVisit(true),"manual work");
     l.ManualWork();l.SetSense(true);
     for(int i=0;i<48;i++){l.Tick(noon+2*i,true);l.Sense(Signal.Tool,0);}
     Check(!l.MayVisit(false)&&l.WorkingWithYou,"detected work blocks visits");l.SetSense(false);
     l.M.Sleeping=true;Check(!l.MayVisit(false),"does not wake");l.M.Sleeping=false;
     l.M.PlayWithPointer=false;Check(!l.MayVisit(false),"opt out");l.M.PlayWithPointer=true;
     l.NewVisitDelay();Check(l.M.NextCursorPlay-l.Now>=1800&&l.M.NextCursorPlay-l.Now<=3000&&!l.MayVisit(false),"shared cooldown");
     l.BeginWork(25);Check(!l.MayVisit(false)&&!l.MayVisit(true),"timer");
     Check(!typeof(Life).Assembly.GetManifestResourceNames().Any(n=>n.EndsWith(".wav")||n.EndsWith(".mp3")),"silent bundle");
     int prior=-1,turns=0,sign=0;
     for(int n=0;n<76;n++){
       int frame=Cuddle.SmileFrame(n/60.0),dirn=Math.Sign(frame-prior);
       if(dirn!=0){if(sign!=0&&dirn!=sign)turns++;sign=dirn;}
       Check(frame<=23&&frame>=10,"smile frame range");prior=frame;
     }
     Check(turns==1,"a single natural smile");
     Check(Cuddle.HeartIndex(.04)<15&&Cuddle.HeartIndex(1.17)>=30,"smile settles into embrace");
     var testBridge=new PlayBridge(new Life(new Memory(),art,noon,20));testBridge.Begin();var co=testBridge.C;co.Begin(co.X,260);co.Advance(.04);
     for(int n=0;n<90;n++)co.Advance(.018);
     Check(co.CuddleAge>.8&&co.Pose=="heart","hold in play too");co.End(false);co.Advance(.02);Check(co.CuddleAge<0,"release in play");
     testBridge.Finish();
     File.WriteAllText(Path.Combine(dir,"cursor-checks.txt"),"PASS dwell, opt-out, timer, work, sleep, gesture cancellation, motion frame ranges, cue-free audio, cuddle");
   }
 }
}
