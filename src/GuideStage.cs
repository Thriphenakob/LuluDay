using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Globalization;

namespace LuluLife {
 // A second, non-interactive scene. Only the explicit action button may hand off
 // to the live desktop. Never use the real cursor, input capture, or the real save.
 internal sealed class GuideStage : Canvas, IDisposable {
    const double W=346,H=200,Base=184,Tick=1.0/60;
    readonly Canvas actors=new Canvas{Width=W,Height=H};
    readonly Image body=new Image{Width=192,Height=208,Stretch=Stretch.Fill};
    readonly Ellipse shadow=new Ellipse{Fill=UI.Paint("31AC783F"),Height=9};
    readonly Cuddle rear=new Cuddle(true),front=new Cuddle(false);
    readonly TinySpark spark=new TinySpark();
    readonly ShortPaw paw=new ShortPaw();
    readonly GuidePointer tip=new GuidePointer();
    readonly Art art;
    readonly int id;
    readonly Lesson lesson;
    readonly double scale;
    readonly HandStroll walk=new HandStroll();
    CursorMoment visit;
    PlayBridge game;
    PlayDeck deck;
    TextBlock sampleText;
    Border choice;
    Props mitten;
    int ticks;
    bool first,second,melon,disposed;
    double releasedAt,stopX,stopY,mx,my,hx,hy,launchX,launchY,speedX,speedY,landed;
    internal double Time {get;private set;}
    internal bool Success {get;private set;}
    internal string State {get{return game==null?art.Current:game.C.Pose;}}
    internal GuideStage(int n,Art decoder){
       id=n;lesson=Lesson.All[id];art=decoder;
       Width=W;Height=H;IsHitTestVisible=false;Focusable=false;
       Clip=new RectangleGeometry(new Rect(0,0,W,H+15),16,16);
       scale=id==3?.50:id==0||id==7?.78:id>=14&&id<17?.76:.84;
       RenderOptions.SetBitmapScalingMode(body,BitmapScalingMode.HighQuality);
       Children.Add(actors);actors.Children.Add(shadow);actors.Children.Add(rear);
       actors.Children.Add(paw);actors.Children.Add(body);actors.Children.Add(front);
       if(id==0){paw.SetArt(art);paw.Grip=walk;}
       if(id==1||id==17){
          mitten=new Props(false){C=new Court(art,new Mind(91)),Glove=true};
          actors.Children.Add(mitten);
       }
       if(id>=14&&id<17){
           sampleText=UI.Text("",12,"415F4C",true);sampleText.HorizontalAlignment=HorizontalAlignment.Center;
           choice=UI.Box("FFFEF6",10);choice.Width=128;choice.Height=38;
           choice.BorderBrush=UI.Paint("C3CDA9");choice.BorderThickness=new Thickness(1);
           choice.Child=sampleText;actors.Children.Add(choice);SetLeft(choice,191);SetTop(choice,98);
       }
       actors.Children.Add(spark);actors.Children.Add(tip);Restart();
    }
    static readonly Geometry hill=Geometry.Parse("M0 145 Q47 116 94 144 T214 139 Q285 111 346 135 V200 H0 Z");
    static readonly Geometry floor=Geometry.Parse("M0 159 Q64 151 177 157 T346 153 V205 H0 Z");
    static readonly Geometry cloud=Geometry.Parse("M0 12 Q-2 6 6 6 C9 -3 23 -5 27 5 Q39 2 40 12 Q22 16 0 12Z");
    static readonly Geometry sprig=Geometry.Parse("M1 2 Q-13 -17 -18 -8 Q-17 -2 1 2 M1 2 Q12 -14 13 -4 Q9 1 1 2 M1 2 Q-9 -21 0 -18 Q4 -16 1 2Z");
    protected override void OnRender(DrawingContext g){
       bool night=id==16;
       var sky=new LinearGradientBrush(night?Color.FromRgb(128,142,175):Color.FromRgb(218,239,231),
            night?Color.FromRgb(246,217,198):Color.FromRgb(255,248,218),90);
       g.DrawRectangle(sky,null,new Rect(0,0,W,H));
       g.DrawEllipse(UI.Paint(night?"FFF4C7":"FFF1B9"),null,new Point(295,38),18,18);
       foreach(Point pt in new[]{new Point(34,59),new Point(259,41)}){
          g.PushTransform(new TranslateTransform(pt.X,pt.Y));g.DrawGeometry(UI.Paint("C8FFFFF9"),null,cloud);g.Pop();
       }
       g.DrawGeometry(UI.Paint(night?"969DAE":"C4DEC3"),null,hill);
       g.DrawGeometry(UI.Paint("F7DFB5"),null,floor);
       foreach(int x in new[]{20,325}){
          g.PushTransform(new TranslateTransform(x,156));g.DrawGeometry(UI.Paint(night?"747F91":"8EB89A"),null,sprig);
          g.DrawEllipse(UI.Paint("F8AC56"),null,new Point(-4,-12),3.6,3.6);g.Pop();
       }
       g.DrawLine(new Pen(UI.Paint("5DE4B987"),1),new Point(0,185),new Point(W,185));
    }
    static void Place(FrameworkElement el,double x,double y,double z,bool flip=false){
        el.RenderTransform=new MatrixTransform(flip?-z:z,0,0,z,x+(flip?el.Width*z:0),y);
    }
    static double Ease(double u){return Cuddle.Ease(u);}
    static double Mix(double a,double b,double u){return a+(b-a)*Ease(u);}
    void CleanDeck(){
       if(deck==null)return;
       actors.Children.Remove(deck);deck.Close();game.Finish();game=null;deck=null;
    }
    public void Dispose(){
        if(disposed)return;disposed=true;CleanDeck();
        art.UseCachedFrames(false);
    }
    internal void Restart(){
       if(disposed)return;
       CleanDeck();Time=0;ticks=0;first=second=Success=false;landed=-1;
       tip.Clear();art.UseCachedFrames(true);art.Wear(id==0?3:id==7?5:id==17?2:0,false);
       if(id==0){walk.Begin(77,Base,192*scale,77+47*scale,Base-67*scale,0);paw.Visibility=Visibility.Visible;}
       if(id>=4&&id<=7){
          double u=new double[]{82,85,0,-243}[id-4],v=new double[]{-87,-78,-196,-76}[id-4];
          visit=new CursorMoment(id-3,u,v);
       }
       if(id>=8&&id<14){
          shadow.Visibility=body.Visibility=Visibility.Collapsed;
          double noon=(DateTime.Today.AddHours(12).ToUniversalTime()-Life.Epoch).TotalSeconds;
          var l=new Life(new Memory{Food=37,Rest=88,Zoom=1,DailyRhythm=false,Quiet=true},art,noon,74);
          l.Cancel();l.Play("blink");game=new PlayBridge(l);game.Begin();
          double z=154/(192*Court.Scale);
          int toy=id-8;
          double center=(new[]{206,182,197,322,328,196}[toy]+Court.Scale)*z;
          deck=new PlayDeck(game,new Rect(0,0,656*z,362*z),center,(Court.Floor+16*Court.Scale)*z,true,false,toy);
          deck.IsHitTestVisible=false;actors.Children.Insert(0,deck);
          Place(deck,0,5,W/(656*z));
          var c=game.C;
          if(toy==5){c.Dish=melon?"melon":"rice";melon=!melon;}
          if(toy==0){c.Bx=480;c.By=Court.Floor-Court.Radius;}
          hx=toy==0?c.Bx:toy==4?c.X:c.HX;
          hy=toy==0?c.By:toy==4?c.Y:c.HY;
          art.Wear(toy==0?4:toy==5?2:toy==4?5:0,false);
       }
       Sample(0);Display();
    }
    internal void Advance(double dt){
       if(disposed||dt<=0)return;
       double goal=Time+dt;
       if(goal>=lesson.Duration-1e-8){goal=Math.Max(0,goal-lesson.Duration);Restart();}
       Time=goal;
       int n=(int)Math.Floor(goal*60+1e-6);
       while(ticks<n){ticks++;Sample(ticks*Tick);}
       Display();
    }
    void Sample(double t){
       if(game!=null){PlayStep(t);return;}
       if(id==0){
           mx=77+47*scale+179*Ease((t-1.22)/2.75);
           my=Base-68*scale+2*Math.Sin(t*4);
           if(t>=.84&&t<4.1)walk.Follow(t,Tick,mx,my,52,W-49,85);
           Success=walk.Travel>.85;
       }
       if(id==3&&t>=2.05&&landed<0){
          if(!first){first=true;launchX=151;launchY=135;speedX=330;speedY=-195;}
          speedY+=1820*Tick;launchX+=speedX*Tick;launchY+=speedY*Tick;
          if(launchX>W-42){launchX=W-42;speedX*=-.53;}
          if(launchY>Base){
              launchY=Base;speedY*=-.41;speedX*=.72;
              if(Math.Abs(speedY)<90){landed=t;Success=true;}
          }
       }
       if(visit!=null){
           double start=id==7?1.86:1.62;
           if(t>=start){
              visit.Sample(t-start,visit.AnchorU,visit.AnchorV);Success|=visit.Met;
           }
       }
    }
    void PlayStep(double t){
       var c=game.C;
       double start=.91,end=lesson.B;
       double a=Ease((t-1.09)/1.26);
       mx=hx;my=hy;
       switch(id){
          case 8:
            // Bring the ball into the real catch area and release it in motion.
            mx=480-205*Ease((t-1.19)/1.38);
            my=304-58*Ease((t-1.16)/.88)-58*Math.Sin(a*Math.PI);
            break;
          case 9:mx=Mix(hx,582,(t-1.10)/.4);my=Mix(hy,256,a);end=4.12;break;
          case 10:mx=Mix(hx,305,a);my=253-51*Math.Sin(a*Math.PI);end=3.28;break;
          case 11:
            double p=Ease((t-1.02)/.64);
            mx=Mix(hx,322,p)+28*Math.Sin(Math.Max(0,t-1.65)*11.4);
            my=Mix(hy,273,p);break;
          case 12:
            double angle=.77*Ease((t-1.14)/1.03);
            mx=328+252*Math.Sin(angle);my=38+252*Math.Cos(angle);break;
          case 13:mx=395-126*a;my=290-33*a-40*Math.Sin(a*Math.PI);end=3.12;break;
       }
       if(t>=start&&!first){c.Begin(hx,hy);first=true;}
       if(first&&!second){
          if(c.Drag!=0)c.Move(mx,my);
          if(t>=end||c.Drag==0){c.End(false);second=true;releasedAt=t;stopX=mx;stopY=my;}
       }
       if(t>0){game.L.Tick(game.L.Now+Tick,true);game.Advance(Tick);}
       Success|=id==8?c.Returned>0:id==9?c.Won>0:id==10?game.B.Snacks>0:
                id==11?c.Amused>.26:id==12?c.Swings>0:c.Taken;
    }
    void Display(){
       double t=Time,z=scale;
       double left=lesson.Duration-t;
       actors.Opacity=.18+.82*Ease(Math.Min(t+.10,left)/.19);
       if(game!=null){
          deck.Draw();double k=W/656;
          double tx=Mix(hx+63,hx,(t-.14)/.65),ty=Mix(hy-72,hy,(t-.14)/.65);
          if(first){tx=mx;ty=my;}
          if(second){double leave=(t-releasedAt)/.56;tx=Mix(stopX,542,leave);ty=Mix(stopY,116,leave);}
          tip.Set(tx*k,5+ty*k,t,first&&!second,first?second?"松开":"按住":"对准");
          return;
       }
       string pose="blink",label="对准";int frame=34;
       bool flip=false,down=false;
       double x=173,y=Base,px=263,py=103;
       if(id==0){
          x=walk.X;down=t>=.84&&t<4.1;
          label=down?"按住":t>=4.1?"松开":"对准";
          px=Mix(mx+74,mx,(t-.1)/.7)+36*Ease((t-4.13)/.5);
          py=Mix(my-48,my,(t-.1)/.7)-49*Ease((t-4.13)/.6);
          if(down){pose=walk.Pose;frame=walk.Frame;flip=walk.Flip;}
          if(t>=4.10){pose="soft";frame=Cuddle.SmileFrame(t-4.1);}
          paw.Visibility=down?Visibility.Visible:Visibility.Collapsed;
          Place(paw,x-155*z,y-208*z,z);paw.InvalidateVisual();
       }else if(id==1||id==17){
          double begin=id==1?.85:1.76,finish=lesson.B;
          double stroke=Math.Sin((t-begin)*6.9);
          down=t>=begin&&t<finish;
          px=Mix(279,x,(t-begin+.78)/.72)+27*stroke*Ease((t-begin)/.32)+94*Ease((t-finish)/.66);
          py=Mix(76,y-148*z,(t-begin+.78)/.72)+2*Math.Abs(stroke)+29*Ease((t-finish)/.5);
          var c=mitten.C;c.HandFade=Ease((t-begin)/.18)*(1-Ease((t-finish)/.17));c.HandSlope=Math.Cos((t-begin)*6.9)*.6;
          c.HandX=328+27*stroke/z;c.HandY=170;
          double f=z/Court.Scale;Place(mitten,x-328*f,y-148*z-170*f,f);
          mitten.InvalidateVisual();
          if(id==17&&t<begin+.18){pose="pout";frame=9+(int)(13*t);}
          else if(down){frame=53+(int)(10*Math.Abs(stroke));Success=true;}
          if(t>=finish){pose="soft";frame=Cuddle.SmileFrame(t-finish);}
          label=down?"轻轻摸":t>=finish?"松开":"对准";
       }else if(id==2){
          down=t>=.94&&t<3.85;label=down?"长按":t>=3.85?"松开":"对准";
          px=Mix(275,x,(t-.07)/.76)+98*Ease((t-3.85)/.55);
          py=Mix(65,y-67*z,(t-.07)/.76)-46*Ease((t-3.85)/.6);
          double age=Math.Max(0,t-1.42),p=Ease(age/.53)*(1-Ease((t-3.85)/.26));
          rear.State(p,age);front.State(p,age);
          Place(rear,x-96*z,y-208*z,z);Place(front,x-96*z,y-208*z,z);
          if(age>0){pose="heart";frame=Cuddle.HeartIndex(age);y+=Cuddle.Lift(p,age)*z;Success=true;}
          if(t>=3.90){pose="beam";frame=3+(int)((t-3.90)*20);}
       }else if(id==3){
          x=80;y=Base;down=t>=1.32&&t<2.05;label=down?"加速甩":t>=2.05?"松开":"对准";
          double f=Math.Pow(Math.Max(0,Math.Min(1,(t-1.32)/.73)),3);
          x+=71*f;y-=49*f;
          px=Mix(228,x,(t-.35)/.86)+101*Ease((t-2.05)/.27);
          py=Mix(101,y-73*z,(t-.35)/.86)-51*Ease((t-2.05)/.27);
          if(t>1.48){pose="lift";frame=15+(int)((t-1.48)*21);}
          if(first){x=launchX;y=launchY;}
          if(landed>=0){pose="soft";frame=Cuddle.SmileFrame(t-landed);}
       }else if(visit!=null){
          x=id==7?268:id==6?173:128;
          double end=id==5?3.48:id==7?5.8:3.23;
          double cx=x+visit.AnchorU*z,cy=y+visit.AnchorV*z;
          double f=Ease((t-.15)/(id==7?1.14:.9));
          px=Mix(id==7?214:280,cx,f)+(id==7?0:58)*Ease((t-end)/.52);
          py=Mix(80,cy,f)+26*Ease((t-end)/.52);
          label=t<(id==7?1.35:1.05)?"移过去":t<end?"停住":"移开";
          if(id==7&&t>end)label="等一等";
          bool ring=id!=7&&t<1.62;
          spark.Strength=ring?1:visit.Contact;spark.Shape=ring?0:visit.Kind;
          spark.Visibility=spark.Strength>0?Visibility.Visible:Visibility.Collapsed;
          Place(spark,cx-46,cy-45,1);spark.InvalidateVisual();
          if(!visit.Done&&t>=(id==7?1.86:1.62)){
             pose=visit.Clip;frame=visit.Frame;flip=visit.Flip;x+=visit.DX*z;y+=visit.DY*z;
          }
       }else{
          x=103;double start=lesson.A,end=lesson.B;
          string caption=id==14?(t<start?"换衣服":t<end?"海盐背带裤":"穿好啦"):
                         id==15?(t<start?"自动陪工":t<end?"本机识别工作状态":"约 90 秒后"):
                                (t<start?"作息与午睡":t<end?"23:30  入睡":"晚安，噜噜");
          if(sampleText.Text!=caption)sampleText.Text=caption;
          choice.Background=UI.Paint(t>=end?"D7ECCF":"FFFEF6");
          down=Math.Abs(t-start)<.13||Math.Abs(t-(end-.4))<.13;
          label=t>=end?"看一看":"点选";
          px=Mix(306,260,(t-.45)/.77)+39*Ease((t-end)/.64);
          py=Mix(61,117,(t-.45)/.77)-47*Ease((t-end)/.7);
          if(t>=end-.32){
             double u=t-(end-.32);Success=true;
             if(id==14){art.Wear(5,false);pose="proud";frame=9+(int)(u*21);}
             if(id==15){pose="desk";frame=13+(int)(24*u);}
             if(id==16){art.Wear(6,false);pose="pillow";frame=25+(int)(22*u);}
          }
       }
       shadow.Width=z*(id==3?92:82);SetLeft(shadow,x-shadow.Width*.5);SetTop(shadow,Base-14*z-4);
       var frameImage=art.Show(pose,frame,flip);if(body.Source!=frameImage)body.Source=frameImage;
       Place(body,x-96*z,y-208*z,z,flip);
       tip.Set(px,py,t,down,label);
    }
 }

 internal sealed class GuidePointer:FrameworkElement {
    static readonly Geometry arrow=Geometry.Parse("M0 0 L1 18 L5.5 14 L9.3 21.5 L13 19.7 L9.4 12.4 L16 12 Z");
    static readonly Pen white=Stroke("FFFEF4",2.8),edge=Stroke("315747",1.1),gold=Stroke("DD9233",1.5);
    static Pen Stroke(string c,double w){var p=new Pen(UI.Paint(c),w){LineJoin=PenLineJoin.Round};p.Freeze();return p;}
    readonly Point[] path=new Point[7];
    double at,pressed;bool down;int size;
    string label="";
    FormattedText text;
    internal GuidePointer(){Width=346;Height=200;IsHitTestVisible=false;}
    internal void Clear(){size=0;down=false;}
    internal void Set(double x,double y,double time,bool held,string verb){
       at=time;if(!down&&held)pressed=time;down=held;
       if(verb!=label){
          label=verb;text=new FormattedText(label,CultureInfo.GetCultureInfo("zh-CN"),FlowDirection.LeftToRight,
          new Typeface(new FontFamily("Microsoft YaHei UI"),FontStyles.Normal,FontWeights.SemiBold,FontStretches.Normal),12,UI.Paint("FFFEF5"),1);
       }
       size=Math.Min(path.Length,size+1);
       for(int j=size-1;j>0;j--)path[j]=path[j-1];
       path[0]=new Point(x,y);InvalidateVisual();
    }
    protected override void OnRender(DrawingContext g){
       if(size==0)return;
       Point p=path[0];
       double chip=text.Width+35;
       g.DrawRoundedRectangle(UI.Paint(down?"A85D24":"376552"),null,new Rect(12,12,chip,25),12,12);
       g.DrawRoundedRectangle(null,new Pen(UI.Paint("FFF6DB"),1.1),new Rect(22,17,9,14),4.4,4.4);
       if(down)g.DrawRoundedRectangle(UI.Paint("FFD17D"),null,new Rect(23,18,3.5,6),1.6,1.6);
       else g.DrawLine(new Pen(UI.Paint("FFF6DB"),1.1),new Point(26.5,20),new Point(26.5,23));
       g.DrawText(text,new Point(37,24.5-text.Height*.5));
       for(int i=size-1;i>=1;i--)if((path[i]-p).Length>6){
          g.PushOpacity(.75-i*.095);g.DrawEllipse(UI.Paint(down?"CF7626":"367159"),null,path[i],2,2);g.Pop();
       }
       if(down){
          double u=((at-pressed)*1.3)%1;
          g.DrawEllipse(UI.Paint("51FFE991"),white,p,10,10);
          g.DrawEllipse(null,gold,p,10,10);
          g.PushOpacity(1-u);g.DrawEllipse(null,gold,p,10+u*11,10+u*11);g.Pop();
       }
       g.PushTransform(new TranslateTransform(p.X,p.Y));
       g.DrawGeometry(UI.Paint(down?"E9892F":"315747"),white,arrow);
       g.DrawGeometry(null,edge,arrow);g.Pop();
    }
 }
}
