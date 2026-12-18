using System;
using System.IO;
using System.Windows;
namespace LuluLife {
 public static partial class Test {
    static void HandTests(Art art,string dir){
       double t=(DateTime.Today.AddHours(12).ToUniversalTime()-Life.Epoch).TotalSeconds;
       Func<Life> newPet=()=>{var q=new Life(new Memory(),art,t,302);q.Cancel();q.Play("blink");return q;};
       var l=newPet();
       Check(l.CanHoldHand&&HandStroll.HitsPalm(44,149,"blink")&&HandStroll.HitsPalm(-44,145,"blink")&&!HandStroll.HitsPalm(25,142,"blink")&&!HandStroll.HitsPalm(44,100,"blink"),"distinct paw, hug and pet zones");
       var walk=new HandStroll();
       foreach(int size in new[]{112,154,204}){
          walk.Begin(470,544,size,470+size*.26,500,0);
          for(int i=1;i<90;i++)walk.Follow(i/60.0,1.0/60,470+size*.26+i*1.7,495,85,895,81);
          Check(walk.X>520&&walk.Flip&&walk.Pose=="walk"&&walk.Ground==544,"right hand gait at "+size);
          for(int i=90;i<200;i++)walk.Follow(i/60.0,1.0/60,405,492,85,895,82);
          Check(walk.X<500&&!walk.Flip&&walk.Pose=="invite"&&walk.Travel>.7,"reverse and stop");
          walk.Begin(250,500,size,250+size*.23,500-size*.36,1);
          // Sudden target jump leaves both feet on the ground and the far paw withdrawn.
          for(int n=0;n<11;n++)walk.Follow(1+n*.016,.016,1680,440,55,1770,82);
          Check(walk.Pose=="walk"&&walk.Reach<.05&&walk.Ground==500,"fast drag cannot grow the paw");
          for(int n=0;n<74;n++)walk.Follow(2+n*.016,.016,walk.X+HandStroll.PalmOffset*walk.Scale,500-70*walk.Scale,55,1770,82);
          Check(walk.Reach>.9,"contact resumes when close");
          walk.Begin(260,520,size,215,470,1);Check(walk.CanLatch(216,1.15),"tap to lead");walk.Latched=true;
          walk.Follow(3.6,.05,215,470,50,670,80);Check(!walk.Active,"tap automatically releases");
       }
       l.WalkBond(1.45);Check(l.M.Mood>76&&l.M.PlayMemoryUntil>t,"short walk recorded");
       l=newPet();Check(!l.MayComeCloser(false),"no needy walk when content");
       l.M.Mood=43;Check(l.MayComeCloser(false),"downcast approach");
       l.M.Mood=74;l.M.Strain=48;Check(l.MayComeCloser(false),"tired approach");
       l.M.PlayWithPointer=false;Check(!l.MayComeCloser(false),"pointer opt-out includes approaches");l.M.PlayWithPointer=true;
       var gate=new VisitorGate();gate.Observe(3,720,-50,true,true,4);gate.Observe(3.1,315,-83,true,true,4);
       Check(gate.Observe(4.3,315,-83,true,true,4)==0&&gate.Observe(4.71,315,-83,true,true,4)==4,"stationary nearby pointer required");
       l.M.Quiet=true;Check(!l.MayComeCloser(false),"quiet suppresses approaches");l.M.Quiet=false;
       l.M.Paused=true;Check(!l.MayComeCloser(false),"paused suppresses approaches");l.M.Paused=false;
       l.ManualWork();Check(!l.MayComeCloser(false),"no approaches while working");l.ManualWork();
       l.M.Sleeping=true;Check(!l.MayComeCloser(true)&&!l.CanHoldHand,"no waking");l.M.Sleeping=false;
       foreach(var side in new[]{-1,1}){
         var v=new CursorMoment(4,side*340,-94){Tired=side<0};
         v.Sample(2.8,side*340,-94);
         Check(v.Met&&v.Waiting&&Math.Abs(v.AnchorU-v.DX)==79&&v.Clip==(side<0?"slump":"pout"),"stops by pointer at a safe distance");
         v.Sample(2.92,side*505,-120);Check(Math.Abs(v.DX)==261,"never chases a moving pointer");
         v.Sample(v.EndTime+.1,0,0);Check(v.Done&&v.DX==0,"returns when left alone");
         var miss=new CursorMoment(4,side*340,-94);miss.Sample(.5,side*340,-94);miss.Sample(.6,side*205,-94);miss.Sample(2,0,0);
         Check(miss.Done&&!miss.Met&&miss.DX==0,"early retreat");
       }
       foreach(int size in new[]{112,154,204})foreach(int side in new[]{1,-1}){
          double anchor=side>0?124:1796;
          double target=side>0?1740:180;
          double scale=size/192.0,dx=(target-anchor)/scale;
          Check(CursorMoment.Destination(new Rect(0,0,1920,1080),new Point(target,860),anchor,size),"same screen long destination");
          Check(!CursorMoment.Destination(new Rect(0,0,1920,1080),new Point(2014,1040),anchor,size),"adjacent monitor excluded");
          var far=new CursorMoment(4,dx,-80);
          double max=0;
          for(double time=0;time<=far.EndTime+.15;time+=.016){
             far.Sample(time,dx,-80);max=Math.Max(max,Math.Abs(far.DX)*scale);
             if(far.Frame<0||far.Frame>=art.Clips[far.Clip].Offsets.Length||!new Rect(0,0,1920,1080).Contains(new Point(anchor+far.DX*scale,875)))throw new Exception("walking excursion out of safe display range");
          }
          Check(far.Done&&far.Met&&Math.Abs(max-(1616-79*scale))<.01&&far.DX==0,"long approach distance and return: "+size+" / "+side);
          var during=new CursorMoment(4,dx,-80);during.Sample(1,dx,-80);during.Sample(1.1,dx+90,-80);during.Sample(6,dx+110,-80);
          Check(during.Done&&!during.Met&&during.DX==0,"far gesture interrupted by target motion");
       }
       var distant=new VisitorGate();distant.Observe(8,0,25,true,true,4);distant.Observe(8.1,1320,-82,true,true,4);
       Check(distant.Observe(10.1,1320,-82,true,true,4)==4,"automatic gate no longer capped at 660");
       l=newPet();int rice=0;
       for(int i=0;i<128;i++)if(l.SurpriseDish()=="rice")rice++;
       Check(rice>37&&rice<91,"both random dishes");
       foreach(string id in new[]{"rice","melon"}){
         l=newPet();l.M.Food=30;
         var p=new PlayBridge(l);p.Begin();p.Select(5);var c=p.C;c.Dish=id;
         var deck=new PlayDeck(p,new Rect(0,0,1600,900),440,720,true,false,5);
         for(int rep=0;c.Dish!=id&&rep<40;rep++)p.Select(5);
         Check(c.Dish==id&&p.Bubble.Contains(id=="rice"?"白米饭":"西瓜"),"dish matches its caption");
         Steps(p,.1);deck.Snapshot(Path.Combine(dir,id+"Serve.png"));
         Check(c.Toy==5&&c.HitToy(c.HX,c.HY)&&l.M.Food==30,"spawning food does not feed");
         c.Begin(c.HX,c.HY);c.Move(556,200);c.End(false);Steps(p,.5);Check(!c.Taken&&l.M.Food==30,"drop away ignored");
         c.Begin(c.HX,c.HY);c.Move(c.X,262);Steps(p,.08);
         Check(l.M.Food==30&&!c.Taken,"no claim on first contact");
         if(id=="rice")c.End(false);
         Steps(p,.82);Check(c.Taken&&l.M.LastFood==id&&l.M.Food>(id=="rice"?85:49)&&l.M.Food<=(id=="rice"?86:50),"diet uses unified satiety "+id);
         deck.Snapshot(Path.Combine(dir,id+"Eat.png"));double food=l.M.Food;Steps(p,.6);
         Check(l.M.Food<=food&&l.M.Food>food-.2,"one portion once");deck.Close();p.Finish();
         Check(l.Pose==id,"finishes the real eating shot");
       }
       File.WriteAllText(Path.Combine(dir,"hands.txt"),"PASS walk, latch, return, sad and tired visits, both foods, persistent state.");
    }
 }
}
