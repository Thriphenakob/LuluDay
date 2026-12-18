using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace LuluLife {
 public static partial class Test {
    static void SuiteChecks(Art art,string folder){
        double t=(DateTime.Today.AddHours(12).ToUniversalTime()-Life.Epoch).TotalSeconds;
        Func<Life> fresh=()=>new Life(new Memory(),art,t,41);
        var l=fresh();var m=l.M;
        Check(!m.SenseWork&&m.PassBall&&!l.WorkingWithYou,"observe is opt in");
        l.SetSense(true);l.Cancel();l.Play("blink");
        for(int i=0;i<=46;i++){l.Tick(t+2*i,true);l.Sense(Signal.Tool,0);}
        Check(l.WorkingWithYou,"90 s of work");
        l.Until=l.Now-1;l.Tick(l.Now+.1,false);
        Check(l.Pose=="desk","work actually brings out laptop");
        l.Tick(l.Now+2,true);l.Sense(Signal.Neutral,0);
        Check(l.WorkingWithYou,"short switching ignored");
        m.NextBallAt=l.Now-1;m.Rest=86;m.Food=72;m.Attention=54;m.Strain=10;m.Mood=68;
        Check(!l.CanRollBall(),"don't interrupt a fresh working block");
        l.Tick(l.Now+6,true);l.Sense(Signal.Tool,0);m.Strain=46;
        Check(l.CanRollBall(),"ball can appear after accumulated work");
        m.Quiet=true;Check(!l.CanRollBall(),"quiet");m.Quiet=false;
        m.Invitations=false;Check(!l.CanRollBall(),"invitations");m.Invitations=true;
        m.PassBall=false;Check(!l.CanRollBall(),"roll off");m.PassBall=true;
        m.Sleeping=true;Check(!l.CanRollBall(),"sleep");m.Sleeping=false;
        l.ManualWork();Check(!l.CanRollBall(),"manual session");l.ManualWork();
        l.NextBall();Check(!l.CanRollBall()&&m.NextBallAt-l.Now>=1800,"cooldown");
        l.SetSense(false);Check(!l.WorkingWithYou,"sensor off resets immediately");
        m.Bag=true;m.Outfit=3;art.Wear(m.Outfit,m.Bag);
        PlayBridge b=new PlayBridge(l);b.Begin();var w=new PlayDeck(b,new Rect(0,0,1600,900),365,698,true,true);
        Check(!w.ShowActivated&&b.Inviting,"no keyboard focus on offer");
        var c=b.C;double oldX=c.X;Steps(b,.42);
        Check(Math.Abs(c.X-oldX)>5,"walks to ball first");Steps(b,.85);
        Check(c.Ball==Court.BallState.Roll&&c.Bv>0,"rolls ball unprompted");
        w.Snapshot(Path.Combine(folder,"roll.png"));
        Check(!w.AdvanceInvitation(15)&&b.Alone,"ignored invitation converts to solo play");
        Check(w.AdvanceInvitation(26),"unattended overlay retires");b.Finish();w.Close();
        b.Begin();w=new PlayDeck(b,new Rect(0,0,1600,900),1360,698,true,true);
        Steps(b,1.28);Check(c.Bv<0,"ball travels left at right edge");
        c.Begin(c.Bx,c.By);b.Accepted();Check(c.Drag==1&&!b.Inviting&&!w.AdvanceInvitation(26),"accept by touching actual ball");
        c.End(true);w.Select(1);Steps(b,.4);w.Snapshot(Path.Combine(folder,"tugDressed.png"));
        w.Select(4);Steps(b,.4);w.Snapshot(Path.Combine(folder,"swingDressed.png"));w.Close();b.Finish();
        art.Wear(0,false);
        string tmp=Path.Combine(folder,"outfit.json");Store.Save(tmp,m);
        var restored=Store.Load(tmp);Check(restored.Outfit==3&&restored.Bag&&restored.PassBall,"wardrobe and permission persist");
        var shots=new[]{"blink","spin","walk","grump","lift","stretcharm","juggle","ice","slump","desk","notes","pout","doze","calm","beam","read"};
        int[] indices={34,15,31,29,24,43,23,38,24,44,40,24,55,44,30,41};
        for(int page=0;page<2;page++){
          var sheet=new UniformGrid{Columns=8,Rows=8,Background=Brushes.FloralWhite};
          for(int n=0;n<8;n++){
            art.Wear(n,n==1||n==5);
            for(int j=page*8;j<page*8+8;j++){
               art.Show(shots[j],indices[j]);var icon=BitmapSource.Create(192,208,96,96,PixelFormats.Bgra32,null,art.Pixels(),768);
               sheet.Children.Add(UI.Pic(icon,151));
            }
          }
          Export(sheet,1120,1220,Path.Combine(folder,"wear"+page+".png"));
        }
        art.Wear(0,false);
        int previous=art.Decoded;art.Show("blink",34);art.Wear(3,false);art.Show("blink",34);Check(art.Decoded-previous==2,"outfit invalidates cached frame");
        art.Wear(0,false);
        var ask=fresh();ask.Cancel();ask.Play("blink");ask.Sense(Signal.Neutral,1);ask.M.NextBallAt=ask.Now-1;
        Check(ask.CanRollBall()&&!ask.OfferToy(),"first invitation is a ball");
        ask.M.OfferAnother=true;
        Check(ask.OfferToy()&&ask.Offer=="yard/1","foreground does not need a manual menu");
        ask.Tap(true);Check(ask.JoinToy==1,"direct acceptance opens intended prop");
        foreach(int toy in new[]{2,3,4}){
           ask=fresh();ask.Cancel();ask.Play("blink");ask.Sense(Signal.Neutral,1);ask.M.NextBallAt=ask.Now-1;
           ask.M.OfferAnother=true;ask.M.Rest=55;ask.M.Food=toy==3?88:55;ask.M.Strain=toy==4?48:6;
           Check(ask.OfferToy()&&ask.Offer=="yard/"+toy,"specific invitation "+toy);
           ask.Tick(ask.Now+19,false);Check(ask.JoinToy==0&&ask.Offer=="","unanswered invitations expire");
        }
        var autoLife=fresh();autoLife.M.Outfit=4;autoLife.M.Bag=true;
        art.Wear(4,true);
        var auto=new PlayBridge(autoLife);auto.Begin();var intro=new PlayDeck(auto,new Rect(0,0,1500,900),210,633,true,true);
        string captures=Path.Combine(folder,"invitation");Directory.CreateDirectory(captures);
        for(int frame=0;frame<69;frame++){
           double time=frame/15.0;
           if(frame==35){auto.C.Begin(auto.C.Bx,auto.C.By);auto.Accepted();Check(auto.C.Drag==1,"live invitation ball accepts a drag");}
           if(frame>35&&frame<=45){
              double u=(frame-35)*.1;
              auto.C.Move(451+(auto.C.X-451)*u,304-64*Math.Sin(u*Math.PI*.5));
           }
           if(frame==45)auto.C.End(false);
           Steps(auto,1.0/15);intro.Snapshot(Path.Combine(captures,frame.ToString("000")+".png"));
        }
        Check(auto.C.Returned==1,"ball thrown back after spontaneous invitation");intro.Close();auto.Finish();art.Wear(0,false);
        File.WriteAllText(Path.Combine(folder,"suite.txt"),"PASS automated invitation, work signals, access, outfits, scene tests.");
    }
 }
}
