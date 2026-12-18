using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Diagnostics;

namespace LuluLife {
 internal sealed class Lesson {
    internal readonly string Tab,Title,Tip,Action;
    internal readonly string[] Steps;
    internal readonly double A,B,Duration;
    Lesson(string tab,string title,double a,double b,double duration,string instructions,string tip,string action){
        Tab=tab;Title=title;A=a;B=b;Duration=duration;Steps=instructions.Split('|');Tip=tip;Action=action;
    }
    internal int Phase(double s){return s<A?0:s<B?1:2;}
    internal static readonly int[] First={0,4,8,14,18};
    internal static readonly string[] Groups={"亲近噜噜","鼠标互动","一起玩","日常"};
    internal static readonly Lesson[] All={
      new Lesson("牵手","牵着小手走一走",1.2,4.1,5.6,"对准身体两侧的小手，按住左键|慢慢往旁边带，等它迈步跟上|松开左键，它就停下来",
        "收起玩具，等它空闲。轻点小手也能短暂跟随。点「去牵手」，按住金色小圈试试。","去牵手"),
      new Lesson("摸头","摸摸头，消消气",1.15,3.65,5.1,"在耳朵之间按住左键|在头顶轻轻左右来回摸|松开手，看看它的表情",
        "手不要离开头顶太远。往上拖出一段距离，就会变成把它抱起来移动。","去摸摸头"),
      new Lesson("抱抱","让我靠一会儿",1.45,3.85,5.45,"按住肚子中间，停半秒|别急着移动，让它靠一靠|松开左键，轻轻放下",
        "按在小手上会牵手。想看到托住它的绒绒手套，可以在百宝箱里打开。","去抱抱"),
      new Lesson("轻抛","轻轻把它抛起来",1.32,2.05,4.7,"先在百宝箱打开「快速甩动时抛起」|按住身体，斜向上甩|还在移动时松开，看看它怎么落地",
        "慢慢移动，停稳再松手，就会安放在新位置。它累了或连续被抛，也会不高兴。","去试轻抛"),
      new Lesson("碰一下","小爪子碰一下",1.15,2.12,4.45,"把鼠标移进金色小圆圈|停住半秒，别点鼠标|等它伸手碰一碰",
        "点下方按钮会在桌面上显示圆圈，10 秒内移进去。平时也可以把指针停在它身旁。","去碰一下"),
      new Lesson("抱指针","借我抱一下你的鼠标",1.15,3.35,5.1,"把鼠标停进它身边的小圆圈|不用按键，让它抱一小会儿|移开指针，随时都能松开",
        "它不会锁住你的鼠标。主动互动共用约 30～50 分钟的间隔，想马上看就试一次。","去试抱指针"),
      new Lesson("顶橘子","橘子也想玩",1.15,2.25,4.6,"让橘子露出来，指针移到头顶|在金色小圆圈里停一停|别点，看它把橘子顶起来",
        "草莓睡衣和纸箱恐龙会遮住橘子。先换身衣服，再来试试。","去顶橘子"),
      new Lesson("走来靠靠","你等我，我自己走过来",1.35,3.18,6.15,"在同一屏幕往旁边移开一段距离|停住鼠标，给它一点时间走过来|等它站定，可以摸摸头",
        "这一招没有圆圈。平时它累了或委屈时也可能来找你。自动陪工、计时和安静模式下会暂停。","等它走来"),
      new Lesson("小球","把球传回它怀里",1.2,2.44,5.2,"按住薄荷球|提起来，朝它怀里移动|接近小手时松开，等它传回来",
        "玩球时也能挪动噜噜，按住身体轻放就能换高度。想收起玩具，右键点它。","拿出薄荷球"),
      new Lesson("拔河","拉住绳环比力气",1.12,1.85,5.9,"按住绳子末端的圆环|往远离噜噜的方向拉|拉到虚线附近稳住，看看谁赢了",
        "普通难度先拉紧再稳住。也可以来回拉几次，红旗越过你这侧的线就赢了。","拿出拔河绳"),
      new Lesson("甜筒","这口甜筒给你",1.15,2.56,5.05,"按住草莓甜筒|慢慢带到它嘴边|停一会儿，让它自己咬一口",
        "一直拿开，它也会闹小脾气。真想给它吃，就在嘴边多等一会儿。","拿出甜筒"),
      new Lesson("羽毛","小肚皮怕痒吗",1.65,3.42,5.02,"把小羽毛拖到肚皮上|轻轻左右扫，换几次方向|松手，让它缓一缓",
        "只点一下或一直按着都挠不到痒处。动作轻一点，挠久了它会往旁边躲。","拿出羽毛"),
      new Lesson("秋千","推它荡个秋千",1.15,2.29,6.05,"按住座板，或按住噜噜|慢慢向一侧拉开|松手，让秋千自己摆起来",
        "想荡高一点，顺着摆动方向再推一下。想停下来，可以反向轻轻托住。","挂上秋千"),
      new Lesson("投喂","今天吃米饭还是西瓜",1.2,2.55,5.25,"按住刚端上来的食物|把食物送到嘴巴旁边|稍微停一停，让它接过去",
        "每次随机端出一碗米饭或一片西瓜。刚吃过或已经很饱时，等一会儿再喂。","去随机投喂"),
      new Lesson("换衣服","挑一身新衣服",1.4,3.3,5.25,"点小屋首页的「换衣服」|选喜欢的一套，点一下就穿上|换好后看看它怎么亮相",
        "小包可以单独搭配。睡衣和恐龙服会收起小包，有些动作遮挡较多，会短暂换回原装。","打开衣橱"),
      new Lesson("陪工","你忙，我也忙",1.45,3.4,5.6,"从首页打开「自动陪工」|开启「本机识别工作状态」|持续工作约 90 秒，它也会开工",
        "识别默认关闭，只在本机判断前台程序名和空闲时长。也可以直接选手动陪工 25 分钟。","查看陪工"),
      new Lesson("作息","睡着了，轻点儿",1.6,3.1,5.9,"在偏好里打开「作息与午睡」|设好睡觉和起床时间|深睡时拖动也不会吵醒它",
        "默认深睡时段是 23:30 到次日 07:30。真要叫醒它，右键打开小屋，选「叫醒噜噜」。","查看作息"),
      new Lesson("心情","有点委屈，哄一哄",1.6,3.25,5.6,"它累了，也会耷拉着脑袋|把指针移到头顶，按住轻轻摸|松手后给它一点时间",
        "工作久了会累，玩耍也会消耗体力。忙的时候让它自己休息就好，不用一直照顾。","查看心情")
    };
 }

 public partial class Desktop {
    // The hint is drawn over the existing image. It never handles a real mouse event.
    readonly TinySpark gestureMark=new TinySpark();
    double markEnd;
    internal void MarkGesture(int id){
       if(id<0||id>3||closed||held||gameWindow!=null||!L.TouchReady||L.Episode!="")return;
       if(!canvas.Children.Contains(gestureMark))canvas.Children.Add(gestureMark);
       double z=size/192;
       Canvas.SetLeft(gestureMark,Width*.5+(id==0?47:0)*z-46);
       Canvas.SetTop(gestureMark,92+body.Height-(id==0?68:id==1?148:68)*z-45);
       gestureMark.Shape=0;gestureMark.Strength=1;
       gestureMark.Visibility=Visibility.Visible;
       markEnd=Life.Clock+8;avoidUntil=markEnd+1;
       L.Play("blink","",8);
       Draw();
    }
    void ClearGesture(){
       markEnd=0;gestureMark.Visibility=Visibility.Collapsed;
    }
    void GestureTick(double now){
       if(markEnd==0)return;
       if(now>=markEnd||held||flying||panel!=null||!L.TouchReady||L.Pose!="blink"||!IsVisible){
          ClearGesture();return;
       }
       gestureMark.Strength=(.86+.14*Math.Cos((markEnd-now)*5))*Math.Min(1,(markEnd-now)*3);
       gestureMark.InvalidateVisual();
    }
 }
 public partial class PanelWindow {
    int bookReturn,lesson,lastPhase=-1;
    GuideStage stage;
    TextBlock guideCue,guideCount,guideHint;
    Border guidePause,guideTry;
    Grid playControls;
    ScaleTransform guideProgress;
    readonly Stopwatch guideClock=new Stopwatch();
    DispatcherTimer guideTimer;
    bool guidePaused;
    static FrameworkElement BookIcon(){
        var c=new Canvas{Width=21,Height=20};
        Ink(c,"M10 5Q6 2 1 3V16Q5 15 10 18Q15 15 20 16V3Q15 2 10 5Z","FFFDF2","476F58",1.4);
        Ink(c,"M10 5V17 M4 7L7 8 M4 10L7 11",null,"65896D",1.1);
        Ink(c,"M14 3V10L16 8L18 9V2Z","E99042","BF7334",.7);return c;
    }
    Border GuideLink(){
        var row=new StackPanel{Orientation=Orientation.Horizontal};
        row.Children.Add(BookIcon());var t=UI.Text("相处手册",12,"3A5845",true);t.Margin=new Thickness(4,0,0,0);row.Children.Add(t);
        var b=UI.Click(row,()=>{bookReturn=page;Go(16);},"FFFAE8","FFFFFF",11);
        b.Padding=new Thickness(8,3,9,3);b.HorizontalAlignment=HorizontalAlignment.Right;b.VerticalAlignment=VerticalAlignment.Bottom;
        b.ToolTip="看动画，学会牵手、抱抱和陪它玩";return b;
    }
    static int Chapter(int i){return i<4?0:i<8?1:i<14?2:3;}
    void ChooseLesson(int index){
       lesson=(index+Lesson.All.Length)%Lesson.All.Length;
       Go(16);
    }
    void StopGuide(){
       if(guideTimer!=null){guideTimer.Stop();guideTimer.Tick-=GuideTick;guideTimer=null;}
       guideClock.Reset();
       if(stage!=null){stage.Dispose();stage=null;}
    }
    void GuideTick(object sender,EventArgs args){
       if(stage==null||guidePaused||!IsVisible)return;
       double dt=guideClock.Elapsed.TotalSeconds;
       if(dt<1.0/42)return;
       guideClock.Restart();stage.Advance(Math.Min(.12,dt));RefreshGuide();
    }
    void RefreshGuide(){
       var s=Lesson.All[lesson];int phase=s.Phase(stage.Time);
       if(phase!=lastPhase){
          lastPhase=phase;guideCue.Text=s.Steps[phase];guideCount.Text=(phase+1).ToString();
       }
       guideProgress.ScaleX=stage.Time/s.Duration;
    }
    void PauseGuide(bool paused){
       guidePaused=paused;
       if(paused){guideTimer.Stop();guideClock.Stop();}
       else if(stage.IsLoaded&&stage.IsVisible){guideClock.Restart();guideTimer.Start();}
       if(guidePause!=null)playControls.Children.Remove(guidePause);
       guidePause=UI.Button(paused?"▶  继续":"Ⅱ  暂停",()=>PauseGuide(!guidePaused),"F2EDDF","554630",12);
       guidePause.Padding=new Thickness(2,4,2,4);Grid.SetColumn(guidePause,0);playControls.Children.Add(guidePause);
    }
    void ReplayGuide(){
       stage.Restart();RefreshGuide();PauseGuide(false);
    }
    void GuideBlocked(string message){
       guideHint.Text=message;guideHint.Foreground=UI.Paint("A24F23");
    }
    void TryLesson(){
       if(lesson>=14){Go(new[]{11,12,6,7}[lesson-14]);return;}
       if(lesson==0&&!m.HandWalk){Go(15);return;}
       if(lesson==3&&!m.ThrowEnabled){Go(13);return;}
       if(lesson==6&&m.Outfit>=6){Go(11);return;}
       if(!l.AvailableForPlay){GuideBlocked("噜噜正在休息或计时。等它空闲后再试，演示可以继续看。");return;}
       if(lesson<4){
           if(!l.TouchReady||l.Episode!=""||lesson==0&&!l.CanHoldHand){GuideBlocked("等它放下手里的事、站好后再来试试。");return;}
           int pick=lesson;Close();host.MarkGesture(pick);return;
       }
       if(lesson<8){
           if(!l.MayVisit(true)||lesson==7&&m.Rest<21){GuideBlocked("安静模式、陪工、犯困或正在回应邀请时，先让它歇一会儿。");return;}
           Close();host.TryMoment(lesson-3);return;
       }
       if(lesson!=13&&m.DailyLife&&m.Rest<=20){GuideBlocked("它太累啦，先让它休息，等有精神了再玩。");return;}
       if(lesson==13&&(m.Food>=94||l.Now-m.LastSnack<20)){GuideBlocked("刚刚吃过或已经很饱，过一会儿再拿吃的吧。");return;}
       Close();host.StartPlay(false,lesson-8);
    }
    void MakeGuide(StackPanel root){
       var title=new Grid{Height=40,Margin=new Thickness(2,0,2,7)};
       var home=UI.Button("‹  返回",()=>Go(bookReturn),"F5F0E4","614731",12);home.HorizontalAlignment=HorizontalAlignment.Left;home.Width=62;title.Children.Add(home);
       var label=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
       label.Children.Add(BookIcon());var name=UI.Text("相处手册",18,"4D3927",true);name.Margin=new Thickness(7,0,0,0);label.Children.Add(name);title.Children.Add(label);
       var close=UI.Button("×",()=>Close(),"F5F0E4","594732",16);close.Width=30;close.Height=30;close.Padding=new Thickness(0);close.HorizontalAlignment=HorizontalAlignment.Right;
       title.Children.Add(close);root.Children.Add(title);
       int group=Chapter(lesson),first=Lesson.First[group],count=Lesson.First[group+1]-first;
       var groups=Row(4);root.Children.Add(groups);
       for(int j=0;j<4;j++){int g=j;groups.Children.Add(Btn(Lesson.Groups[g],()=>ChooseLesson(Lesson.First[g]),g==group,12));}
       var topics=Row(count);topics.Margin=new Thickness(0,3,0,10);root.Children.Add(topics);
       for(int j=first;j<first+count;j++){
           int n=j;var tab=UI.Button(Lesson.All[j].Tab,()=>ChooseLesson(n),n==lesson?"FFE3A2":"FFFCF4",n==lesson?"754315":"725D45",12);
           tab.Padding=new Thickness(1,5,1,5);tab.Margin=new Thickness(1,1,1,1);topics.Children.Add(tab);
       }
       var data=Lesson.All[lesson];
       var top=new Grid{Margin=new Thickness(6,1,6,8)};
       top.Children.Add(UI.Text(data.Title,17,"4D3927",true));
       var number=UI.Text((lesson+1).ToString("00")+"  /  "+Lesson.All.Length,12,"907554",true);
       number.HorizontalAlignment=HorizontalAlignment.Right;top.Children.Add(number);root.Children.Add(top);
       var paper=UI.Box("FFF1D4",16);paper.Margin=new Thickness(3,0,3,0);root.Children.Add(paper);
       var film=new StackPanel();paper.Child=film;
       stage=new GuideStage(lesson,guideArt??(guideArt=new Art()));
       var pane=new Viewbox{Child=stage,Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly};
       film.Children.Add(pane);
       var line=new DockPanel{Margin=new Thickness(11,5,9,8),Height=38};
       var dot=UI.Box("396651",12);dot.Height=dot.Width=23;dot.Margin=new Thickness(0,0,8,0);
       guideCount=UI.Text("1",13,"FFFFFF",true);guideCount.HorizontalAlignment=HorizontalAlignment.Center;dot.Child=guideCount;line.Children.Add(dot);
       guideCue=UI.Text("",13,"583F27",true);guideCue.TextWrapping=TextWrapping.Wrap;line.Children.Add(guideCue);film.Children.Add(line);
       playControls=new Grid{Height=39,Margin=new Thickness(0,4,0,1)};
       playControls.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(66)});
       playControls.ColumnDefinitions.Add(new ColumnDefinition());
       playControls.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(66)});
       var rail=UI.Box("ECE3D3",3);rail.Height=5;rail.Margin=new Thickness(9,0,9,0);
       var bar=UI.Box("D78F3B",3);guideProgress=new ScaleTransform(0,1);bar.RenderTransform=guideProgress;rail.Child=bar;
       Grid.SetColumn(rail,1);playControls.Children.Add(rail);
       var replay=UI.Button("↻  重播",ReplayGuide,"F2EDDF","554630",12);replay.Padding=new Thickness(2,4,2,4);
       Grid.SetColumn(replay,2);playControls.Children.Add(replay);root.Children.Add(playControls);
       guideHint=Hint(data.Tip);guideHint.Margin=new Thickness(7,4,7,6);guideHint.MinHeight=43;root.Children.Add(guideHint);
       string action=lesson==0&&!m.HandWalk?"去开启牵手":lesson==3&&!m.ThrowEnabled?"去开启轻抛":lesson==6&&m.Outfit>=6?"先换下头套":data.Action;
       var choices=new Grid{Height=44};
       choices.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(88)});
       choices.ColumnDefinitions.Add(new ColumnDefinition());
       choices.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(88)});
       choices.Children.Add(Btn("‹ 上一招",()=>ChooseLesson(lesson-1),false,12));
       guideTry=Btn(action,TryLesson,true);Grid.SetColumn(guideTry,1);choices.Children.Add(guideTry);
       var next=Btn("下一招 ›",()=>ChooseLesson(lesson+1),false,12);Grid.SetColumn(next,2);choices.Children.Add(next);
       root.Children.Add(choices);
       lastPhase=-1;
       guideTimer=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(16)};
       guideTimer.Tick+=GuideTick;
       stage.IsVisibleChanged+=(s,e)=>{
          if(s!=stage||guideTimer==null)return;
          if(stage.IsVisible&&!guidePaused){guideClock.Restart();guideTimer.Start();}
          else{guideTimer.Stop();guideClock.Reset();}
       };
       stage.Loaded+=(s,e)=>{if(s==stage&&stage.IsVisible&&!guidePaused){guideClock.Restart();guideTimer.Start();}};
       PauseGuide(false);RefreshGuide();
    }
    // Independent decoder and playback surface. The companion's bitmap stays untouched.
    Art guideArt;
 }
}
