using System.Windows.Controls.Primitives;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
namespace LuluLife {
 public partial class Memory{
    public bool WaveBack=true,LittleHand=true;
 }
 public partial class Life {
    double lastToss=-200,lastTwirl=-200;
    int tosses,showcase;
    string previousLook="";
    public bool TouchReady {get{return AvailableForPlay&&!IsDrowsy&&Offer==""&&!ReactionHold&&Scene=="";}}
    public bool SpinMirror(double time){return showcase==1&&Pose=="spin"&&time-Since<1.455;}
    public double SpinOffset(double time){
       if(showcase!=1||Pose!="spin")return 0;
       double k=Math.Max(0,1-Math.Abs(time-Since-1.455)/.39);
       return k*k*(time-Since<1.455?6:-6);
    }
    public void StopShowingOff(){showcase=0;}
    public int ReactionFrame(double at){
       if(showcase==0)return -1;
       double t=Math.Max(0,at-Since);
       if(showcase==1&&Pose=="spin"){
          // The reference starts with the back to camera. Turn out, then return to the front.
          if(t<1.34)return 53-(int)Math.Round(51*(.5-.5*Math.Cos(Math.PI*t/1.34)));
          if(t<1.57)return 2;
          if(t<3.03)return 2+(int)Math.Round(51*(.5-.5*Math.Cos(Math.PI*(t-1.57)/1.46)));
          return 53;
       }
       if(showcase==2&&Pose=="soft")return Cuddle.SmileFrame(t);
       return -1;
    }
    public void ShowOff(bool accessory){
       Dirty=true;
       if(!TouchReady||M.Quiet||M.Rest<25||Episode!="")return;
       Cancel();
       string reaction;
       if(accessory)reaction="pocket";
       else if(M.Outfit==6)reaction="bashful";
       else if(M.Outfit==7)reaction="proud";
       else if(Now-lastTwirl>12&&previousLook!="spin")reaction="spin";
       else reaction=Any(previousLook,"beam","clap","proud","swayhead");
       previousLook=reaction;
       Play(reaction);
       if(reaction=="spin"){lastTwirl=Now;showcase=1;Until=Now+3.06;}
       else Until=Math.Min(Until,Now+3.45);
    }
    public void EndHug(){
       if(!TouchReady)return;
       Cancel();Comfort(true);Play("beam","",.45);Dirty=true;
    }
    public void StartThrow(){
       tosses=Now-lastToss<7?tosses+1:1;lastToss=Now;
    }
    public bool Landed(){
       if(!TouchReady)return false;
       Cancel();
       if(M.Rest<26||M.Strain>=68||tosses>=3){
          if(M.DailyLife){M.Strain=Clamp(M.Strain+3);M.Mood=Clamp(M.Mood-2);M.NeedsComfortUntil=Now+330;}
          Play(M.Rest<26?"slump":"pout","",.55);
          if(PlayVoice)Speak(M.Rest<26?"让我靠一会儿。":"慢一点，有点晕了。",2.65);
          Dirty=true;return false;
       }
       if(M.DailyLife){M.Mood=Clamp(M.Mood+2.3);M.Strain=Clamp(M.Strain-1);M.Rest=Clamp(M.Rest-.5);}
       Play("soft","",0,"beam");showcase=2;Until=Now+1.38;Dirty=true;
       return true;
    }
 }
 public partial class PanelWindow {
    FrameworkElement ToyPicture(int idx){
      if(idx==0)return UI.Pic(art.Get("juggle"),70);
      var model=new Court(art,new Mind(1));model.UseToy(idx);model.Advance(.05);
      var sheet=new Canvas{Width=656,Height=362};
      sheet.Children.Add(new Props(true){C=model,Icon=true});
      if(idx==4){
        var image=UI.Pic(art.Get("slump"),256);
        var sprite=art.Still("slump",23);image.Source=sprite;
        Canvas.SetLeft(image,model.X-95*Court.Scale);Canvas.SetTop(image,model.Y-192*Court.Scale);sheet.Children.Add(image);
      }
      sheet.Children.Add(new Props(false){C=model,Icon=true});
      Rect crop=idx==5?new Rect(338,229,114,112):idx==1?new Rect(352,201,162,141):idx==2?new Rect(418,180,153,157):idx==3?new Rect(432,194,128,114):new Rect(132,0,392,327);
      if(idx==1){model.HX=466;model.HY=257;model.Tension=.44;model.Contest=31;}
      sheet.Measure(new Size(656,362));sheet.Arrange(new Rect(0,0,656,362));sheet.UpdateLayout();
      var brush=new VisualBrush(sheet){Viewbox=crop,ViewboxUnits=BrushMappingMode.Absolute,Stretch=Stretch.Uniform};
      return new Border{Width=92,Height=70,Background=brush,IsHitTestVisible=false};
    }
    static string WaitFor(int seconds){
       return seconds<60?seconds+" 秒":(seconds/60)+" 分"+(seconds%60>0?" "+(seconds%60)+" 秒":"钟");
    }
    void HowOften(StackPanel root){
       int soft=100-m.Activity;
       int min=m.Pace==0?620:m.Pace==2?96:270,max=m.Pace==0?1019:m.Pace==2?209:503;
       root.Children.Add(Label("按当前设置估算"));
       root.Children.Add(Hint("普通小动作   "+WaitFor(25+soft*2/5)+" ～ "+WaitFor(52+soft)+"，按心情和体力挑选，尽量避开最近五个动作。"));
       root.Children.Add(Hint("自己玩玩具   "+(m.SelfPlay?WaitFor(200+3*soft)+" ～ "+WaitFor(419+3*soft):"已关闭")+"。首次等 1 ～ 2 分半，饿了或太累会推迟。"));
       root.Children.Add(Hint("随机小事   "+WaitFor(min)+" ～ "+WaitFor(max)+"。这是一次抽选机会，不保证抽到指定动作或奇遇。"));
       root.Children.Add(Hint("叫你一起玩   "+(m.PassBall&&m.Invitations&&m.SelfPlay?"首次约 8 ～ 14 分钟，后来每 30 ～ 55 分钟有一次机会。":"已暂停。")));
       root.Children.Add(Hint("偷吃甜筒   "+(m.DailyLife&&m.AutoMeal&&m.SweetTooth?"首次约 8 ～ 18 分钟后才有机会。每天最多两次，间隔至少 3 小时。":"已暂停。")));
       root.Children.Add(Hint("闹小脾气   需要累了、心情低落或想被关注，两次主动闹脾气至少隔 130 分钟。逗弄和游戏中的即时反应另算。"));
       root.Children.Add(Hint("主动说话   "+(m.Voice<=0?"已关闭。":"每小时最多 "+m.Voice+" 次。")+"安静模式、计时、休息、离开和其他互动都可能延后安排。"));
       var nav=Row(2);nav.Children.Add(Btn("返回百宝箱",()=>Go(13)));nav.Children.Add(Btn("调整偏好",()=>Go(4)));root.Children.Add(nav);
    }
    void TreasureChest(StackPanel root){
       root.Children.Add(Label("百宝箱   ·   点一件带到桌面"));
       var tiles=new UniformGrid{Columns=3,Rows=2};
       string[] names={"薄荷球","拔河绳","草莓甜筒","小羽毛","木秋千","随机投喂"};

       for(int n=0;n<6;n++){
          int id=n;
          var stack=new StackPanel{Margin=new Thickness(2,1,2,7)};
          stack.Children.Add(ToyPicture(n));
          var label=UI.Text(names[n],13,"425D4C",true);label.HorizontalAlignment=HorizontalAlignment.Center;stack.Children.Add(label);
          var tile=UI.Click(stack,()=>{
            if(!l.AvailableForPlay){Message("在睡觉或专注计时，等一会儿再玩。");return;}
            if(id!=5&&l.M.DailyLife&&l.M.Rest<=20){Message("已经没力气了，让它先睡一会儿。");return;}
            Close();host.StartPlay(false,id);
          },n==0?"E3F1E5":"F9F2E7","FFE6AC");
          tile.Margin=new Thickness(3);tiles.Children.Add(tile);
       }

       root.Children.Add(tiles);
       root.Children.Add(Hint("投喂会随机端出米饭或西瓜，拖到嘴边递给它。右键收起玩具或按 Esc。"));
       root.Children.Add(Toggle("快速甩动时抛起",m.ThrowEnabled,()=>m.ThrowEnabled=!m.ThrowEnabled));
       root.Children.Add(Toggle("抱住时显示绒绒手套",m.CuppedHands,()=>m.CuppedHands=!m.CuppedHands));
       root.Children.Add(Toggle("摸头时显示小手",m.LittleHand,()=>m.LittleHand=!m.LittleHand));
       root.Children.Add(LaunchTile("牵手与指针互动",15,3));
       root.Children.Add(Toggle("拔河使用挑战难度",m.OriginalPower,()=>m.OriginalPower=!m.OriginalPower));
       root.Children.Add(Hint("牵小手带它走，按身体约半秒抱起，摸头能安抚。想抛接时打开快速甩动。"));
       var nav=Row(2);nav.Children.Add(Btn("回到首页",()=>Go(0)));nav.Children.Add(Btn("多久主动玩？",()=>Go(14),true));root.Children.Add(nav);
    }
 }
 public sealed class WaveDetector {
    int direction,turns;double anchor,when,last;
    public bool Pass(double x,double y,double now){
       if(y<.22||y>.65||now<last){direction=turns=0;when=0;return false;}
       if(when<=0||now-when>.65){direction=turns=0;anchor=x;when=now;return false;}
       if(Math.Abs(x-anchor)<.115)return false;
       int s=x>anchor?1:-1;
       if(direction!=0&&s!=direction)turns++;
       direction=s;anchor=x;when=now;
       if(turns<3)return false;
       last=now+35;direction=turns=0;when=0;return true;
    }
 }
 public partial class Desktop {
    readonly WaveDetector waveHand=new WaveDetector();
    Props mitten;Court handState;
    bool rubbing,touchHead;Point startPoint,lastRub;
    double rubAmount,lastRubTime,nextGreet;
    void InstallMitten(){
       handState=new Court(Art,new Mind(17));mitten=new Props(false){C=handState,IsHitTestVisible=false,Visibility=Visibility.Collapsed};
       canvas.Children.Add(mitten);
    }
    void Greet(object sender,MouseEventArgs e){
       if(stroll.Active||VisitActive||held||flying||panel!=null||gameWindow!=null||!M.WaveBack||M.Quiet||!L.TouchReady||L.WorkingWithYou||M.Rest<36||L.Now<nextGreet)return;
       var pos=e.GetPosition(body);
       if(!waveHand.Pass(pos.X/size,pos.Y/body.Height,L.Now))return;
       if(L.Pose!="blink"&&L.Pose!="resting"&&L.Pose!="calm"&&L.Pose!="beam")return;
       L.Play("wave");nextGreet=L.Now+35;
    }
    void StartGrab(){
       ClearGesture();
       if(VisitActive||passing)FinishMoment(false);
       flying=false;
       if(!body.CaptureMouse())return;
       double now=Life.Clock;startPoint=lastRub=MousePoint();lastRubTime=now;
       touchHead=startPoint.Y<y-size*.69&&L.TouchReady;
       rubbing=false;rubAmount=0;
       grab.Begin(startPoint,new Point(x,y),now);velocityX=velocityY=0;
       TryHand(startPoint,now);
    }
    bool Hugging(double time){
       return held&&!rubbing&&L.TouchReady&&!L.SleepyCarry&&time-grab.T0>.48&&time-grab.SteadySince>.34;
    }

    bool TryRub(Point m,double now){
       if(grab.Moved||!touchHead||!L.TouchReady)return false;
       Vector v=m-startPoint;
       if(!rubbing&&Math.Abs(v.X)>Math.Max(6,size*.045)&&Math.Abs(v.Y)<size*.12&&Math.Abs(v.X)>Math.Abs(v.Y)*1.6)rubbing=true;
       if(!rubbing)return false;
       double dt=Clamp(now-lastRubTime,.001,.08);lastRubTime=now;
       double dist=Math.Abs(m.X-lastRub.X);lastRub=m;
       bool inside=Math.Abs(m.X-x)<size*.37&&Math.Abs(v.Y)<size*.19;
       if(!inside){
          rubbing=touchHead=false;rubAmount=handState.HandFade=0;
          return false;
       }
       rubAmount=Clamp(rubAmount+Math.Min(.11,dist/size)-dt*.39,0,1);
       handState.HandFade=Clamp(handState.HandFade+(inside?dt*8:-dt*9),0,1);
       handState.HandX=328+Clamp((m.X-x)*236/size,-48,48);
       handState.HandY=171;handState.HandSlope=Clamp(v.X/size,-.3,.3);
       mitten.InvalidateVisual();return true;
    }
    void EndRub(){
       rubbing=false;
       if(rubAmount>.18&&L.TouchReady){L.Comfort(false);L.Play("beam");}
       rubAmount=0;
    }
    void DrawGlove(){
       bool show=held&&rubbing&&M.LittleHand&&handState.HandFade>.01;
       body.Cursor=show?Cursors.None:Cursors.Hand;
       mitten.Visibility=show?Visibility.Visible:Visibility.Collapsed;
       if(!show)return;
       double z=size/(192*Court.Scale);
       mitten.RenderTransform=new ScaleTransform(z,z);
       Canvas.SetLeft(mitten,Width*.5-328*z);
       Canvas.SetTop(mitten,92+size*.3-171*z);
    }
 }
}
