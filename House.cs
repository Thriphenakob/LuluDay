using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
namespace LuluLife {
 public partial class Memory {
    public int Outfit;
    public bool Bag,SenseWork;
    public bool PassBall=true,ExtraToys=true,OfferAnother;
    public int LastProposed;
    public double NextBallAt;
 }

 public partial class Life {
    double lastHint=-1,lastHere=-1,manualUntil,evidence;
    bool engaged;
    string lastJob="";
    int workShot;
    public bool ManualSession {get{return manualUntil>Now;}}
    public bool WorkingWithYou {get{return ManualSession || (M.SenseWork&&engaged&&lastHint>=0&&Now-lastHint<9);}}
    public string WorkStatus{
      get{
       if(NightOffDuty||M.Sleeping)return "休息时间，暂停陪工";
       if(Timed)return "正在计时，按计时安排陪伴";
       if(ManualSession)return "手动陪工中，剩余 "+Math.Ceiling((manualUntil-Now)/60)+" 分钟";
       if(!M.SenseWork)return "自动识别已关闭";
       if(WorkingWithYou)return "已识别持续工作，正在陪你";
       if(evidence>0&&Now-lastHint<9)return "正在观察工作节奏  "+(int)Math.Min(90,evidence)+" / 90 秒";
       return "已开启，正在等工作信号";
      }
    }
    public void SetSense(bool enabled){M.SenseWork=enabled;engaged=false;lastHint=-1;evidence=0;Dirty=true;}
    public void ManualWork(){manualUntil=ManualSession?0:Now+1500;}
    public void Sense(Signal s,double idle){
       double dt=lastHint<0?0:Now-lastHint;
       if(dt<0||dt>9){dt=0;evidence=0;engaged=false;}
       lastHint=Now;
       if(idle>=0&&idle<80)lastHere=Now;
       if(M.NextBallAt<=0||M.NextBallAt>Now+3600){M.NextBallAt=Now+R.Next(480,841);Dirty=true;}
       if(!M.SenseWork||Away||M.Sleeping||NightOffDuty||s==Signal.Away){evidence=0;engaged=false;return;}
       double weight=s==Signal.Tool?1:s==Signal.Own?-.35:s==Signal.Unknown?-1:-2;
       evidence=Math.Min(165,Math.Max(0,evidence+weight*dt));
       if(!engaged&&evidence>=90)engaged=true;
       else if(engaged&&evidence<20)engaged=false;
    }
    bool FollowWork(){
       if(!WorkingWithYou||!AvailableForPlay||M.Food<30||M.PoutUntil>Now||M.UnwindUntil>Now||M.Rest<25||IsDrowsy||Episode!=""||SpeechEnd>Now)return false;
       if(M.DailyLife&&M.Strain>=61){
         M.UnwindUntil=Now+R.Next(260,440);Dirty=true;Play(Any(lastJob,"slump","mug","drink"),"",13);
         return true;
       }
       bool tired=M.DailyLife&&(M.Strain>39||M.Continuous>35);
       string shot=workShot++==0?"desk":tired?Any(lastJob,"desk","hmm","rub","paper","stretch","doze","drink","notes"):
            Any(lastJob,"desk","paper","read","notes","hmm","desk");
       lastJob=shot;Play(shot,"",shot=="desk"?R.Next(17,28):R.Next(5,15));return true;
    }
    public bool CanRollBall(){
       if(!M.PassBall||!M.Invitations||!M.SelfPlay||M.Quiet||M.Paused||!AvailableForPlay||IsDrowsy||
         M.UnwindUntil>Now||M.PoutUntil>Now||M.Rest<40||M.Food<36||M.Mood<39||ManualSession||lastHere<0||Now-lastHere>15)return false;
       if(M.NextBallAt<=0||Now<M.NextBallAt||Offer!=""||Scene!=""||Episode!=""||ReactionHold||SpeechEnd>Now||After!="")return false;
       if(WorkingWithYou&&M.Strain<41&&M.Continuous<32)return false;
       if(M.DailyLife&&M.Attention<31)return false;
       return Pose=="blink"||Pose=="resting"||Pose=="calm"||Pose=="idle"||Pose=="companion"||Pose==""||
         WorkingWithYou&&Now-Since>5;
    }
    public int JoinToy;
    public bool OfferToy(){
      if(!M.OfferAnother||!M.ExtraToys||!CanChat()||!CanRollBall())return false;
      int which=M.Rest>=62&&M.Strain<39&&M.LastProposed!=1?1:
        M.Strain>=42&&M.LastProposed!=4?4:
        M.Food<75&&Now-M.LastIce>1200&&M.LastProposed!=2?2:3;
      if(which==M.LastProposed)which=4;
      string[] names={"","ropeDate","coneDate","featherDate","swingDate"};
      string[] poses={"","stretcharm","glance","belly","sway"};
      Play(poses[which],"",6);
      if(!AutoAsk("yard/"+which,names[which],15))return false;
      M.LastProposed=which;M.OfferAnother=false;NextBall();return true;
    }
    public void NextBall(){M.NextBallAt=Now+R.Next(1800,3301);Dirty=true;}
 }
 public partial class PanelWindow {
    TextBlock workStatus;
    static readonly string[] WearNames={"经典橘裤","三角蓝裤","青柠小鳄鱼","星星蓝裤","西瓜短裤","海盐背带裤","草莓睡衣","纸箱恐龙"};
    void HomeShortcuts(StackPanel root){
      var row=Row(3);row.Margin=new Thickness(0,4,0,6);
      row.Children.Add(LaunchTile("打开百宝箱",13,0));
      row.Children.Add(LaunchTile("换衣服",11,1));
      row.Children.Add(LaunchTile("自动陪工",12,2));
      root.Children.Add(row);
    }
    void Closet(StackPanel root){
      root.Children.Add(Label("衣橱    ·    "+WearNames[Math.Max(0,Math.Min(7,m.Outfit))]));
      var slots=new UniformGrid{Columns=3,Rows=3};
      foreach(int n in new[]{2,3,4,1,5,6,7,0}){
        int index=n;var cell=new StackPanel{Margin=new Thickness(1,1,1,4)};
        cell.Children.Add(UI.Pic(art.Portrait(index,m.Bag),78));
        var label=UI.Text((index==m.Outfit?"✓ ":"")+WearNames[index],12,"4A5241",true);
        label.HorizontalAlignment=HorizontalAlignment.Center;cell.Children.Add(label);
        var card=UI.Click(cell,()=>{if(m.Outfit==index)return;m.Outfit=index;l.ShowOff(false);Refresh();},m.Outfit==index?"D7ECD7":"F8F3E9","F9DEAA");
        card.Margin=new Thickness(3);slots.Children.Add(card);
      }
      var bag=new StackPanel();bag.Children.Add(UI.Pic(art.Portrait(0,true),78));
      var text=UI.Text(m.Outfit>5?"套装不配包":m.Bag?"摘下小包":"背上小包",12,"785A36",true);
      text.HorizontalAlignment=HorizontalAlignment.Center;bag.Children.Add(text);
      var toggle=UI.Click(bag,()=>{if(m.Outfit<6){m.Bag=!m.Bag;l.ShowOff(true);Refresh();}},m.Bag?"FFDF9E":"FFF1CD","FCDDA0");
      toggle.Margin=new Thickness(3);toggle.IsEnabled=m.Outfit<6;toggle.Opacity=m.Outfit<6?1:.5;slots.Children.Add(toggle);
      root.Children.Add(slots);
      root.Children.Add(Hint("点选即穿，试试让它转身看看。套装会收包，少数遮挡镜头暂时换回原装。"));
      var nav=Row(2);nav.Children.Add(Btn("返回首页",()=>Go(0)));
      nav.Children.Add(Btn("去百宝箱",()=>Go(13),true));root.Children.Add(nav);
    }
    void WorkRoom(StackPanel root){
      root.Children.Add(Label("自动陪工"));
      workStatus=Hint(l.WorkStatus);root.Children.Add(workStatus);
      root.Children.Add(Toggle("本机识别工作状态",m.SenseWork,()=>l.SetSense(!m.SenseWork)));
      root.Children.Add(Hint("持续使用 Codex、VS Code、Word、WPS、Excel、终端等约 90 秒后，噜噜会一起干活。浏览器阅读可以手动陪工。"));
      root.Children.Add(Hint("只在本机比对当前程序名和空闲时长。不读窗口标题、键入内容或屏幕，不记录应用历史。"));
      root.Children.Add(Btn(l.ManualSession?"结束手动陪工":"手动陪我 25 分钟",()=>{l.ManualWork();Refresh();}));
      root.Children.Add(Label("主动找我玩"));
      root.Children.Add(Toggle("自己把球推过来",m.PassBall,()=>{m.PassBall=!m.PassBall;if(m.PassBall)m.NextBallAt=l.Now+l.R.Next(480,841);}));
      root.Children.Add(Toggle("推球之间也邀请我玩别的",m.ExtraToys,()=>m.ExtraToys=!m.ExtraToys));
      root.Children.Add(Hint("碰球即可玩。其他玩具会先问你，点气泡就能加入。安静、计时、休息、关闭自主玩耍或主动邀请时暂停。"));
      var controls=Row(2);
      controls.Children.Add(Btn("返回首页",()=>Go(0)));
      controls.Children.Add(Btn("预演推球",()=>{if(!l.AvailableForPlay){Message("睡眠或计时中，不能开始预演。");return;}Close();host.StartPlay(true);},true));root.Children.Add(controls);
    }
 }
}
