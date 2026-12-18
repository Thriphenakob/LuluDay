using System;
using System.IO;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using System.Windows.Controls;
namespace LuluLife {
 public static class Reel {
    static void Shot(DrawingVisual dv,int w,int h,string path){
      var dest=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);dest.Render(dv);
      var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(dest));using(var s=File.Create(path))enc.Save(s);
    }
    static void Text(DrawingContext g,string s,double x,double y){
       var ft=new FormattedText(s,CultureInfo.GetCultureInfo("zh-CN"),FlowDirection.LeftToRight,new Typeface("Microsoft YaHei UI"),15,UI.Paint("56422C"),1);
       g.DrawText(ft,new Point(x-ft.Width/2,y));
    }
    static void Arrow(DrawingContext g,double x,double y){
       // Draw the demonstration pointer in this exported video only.
       g.PushTransform(new TranslateTransform(x,y));
       var a=Geometry.Parse("M0 0 L1 20 L6 15 L10 23 L14 21 L10 13 L17 13 Z");
       g.DrawGeometry(UI.Paint("FAFCF7"),new Pen(UI.Paint("302F29"),1.55),a);
       g.Pop();
    }
    static void Visual(DrawingContext g,FrameworkElement el,double x,double y,double scale){
       el.Measure(new Size(el.Width,el.Height));el.Arrange(new Rect(0,0,el.Width,el.Height));el.UpdateLayout();
       var b=new VisualBrush(el){ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(0,0,el.Width,el.Height),Stretch=Stretch.Fill};
       g.DrawRectangle(b,null,new Rect(x,y,el.Width*scale,el.Height*scale));
    }
    static ImageSource Get(Art a,string k,int i,bool flip){
       a.Show(k,i,flip);return BitmapSource.Create(192,208,96,96,PixelFormats.Bgra32,null,a.Pixels(),768);
    }
    public static void Export(Art a){
       string path="build/visit";Directory.CreateDirectory(path);a.UseCachedFrames(true);
       if(Environment.GetEnvironmentVariable("STEPS")=="1"){StepTest(a,path);return;}
       int n=0;double z=1.04,baseY=229;
       var moves=new CursorMoment[]{new CursorMoment(1,84,-87),new CursorMoment(2,84,-78),new CursorMoment(3,0,-196)};
       var l=new Life(new Memory(),a,(DateTime.Today.AddHours(12).ToUniversalTime()-Life.Epoch).TotalSeconds,11);
       l.Cancel();l.StartThrow();l.Landed();
       for(n=0;n<105;n++){
         double t=n/24.0;var dv=new DrawingVisual();
         using(var g=dv.RenderOpen()){
           g.DrawRectangle(UI.Paint("FFFAEF"),null,new Rect(0,0,852,286));g.DrawRectangle(UI.Paint("F3E6D0"),null,new Rect(0,210,852,76));
           for(int j=0;j<3;j++){
             var f=moves[j];double home=j*284+(j==2?142:j==1?98:118),u=f.AnchorU,v=f.AnchorV;
             double begin=.69+Math.Abs(j-1)*.21;
             double dt=t-begin;
             double mouseX=u+Math.Min(1,Math.Max(0,-dt*2.7))*52,mouseY=v-Math.Min(1,Math.Max(0,-dt*2.7))*21;
             if(dt>1.89&&j==1){mouseX+=Cuddle.Ease((dt-1.89)*2.7)*67;mouseY-=Cuddle.Ease((dt-1.89)*2.7)*30;}
             if(dt>=0)f.Sample(dt,mouseX,mouseY);
             bool active=dt>=0&&!f.Done;
             double x=home+(active?f.DX:0)*z,y=baseY+(active?f.DY:0)*z;
             g.DrawEllipse(UI.Paint("DEC9A8"),null,new Point(x,baseY-15),46,6);
             a.Wear(j==0?3:j==1?0:4,false);
             var im=Get(a,active?f.Clip:"blink",active?f.Frame:34,active&&f.Flip);
             g.PushTransform(new ScaleTransform(active&&f.Flip?-1:1,1,x,0));g.DrawImage(im,new Rect(x-96*z,y-208*z,192*z,208*z));g.Pop();
             if(active&&f.Contact>.01){
               var s=new TinySpark{Shape=j+1,Strength=f.Contact,Visibility=Visibility.Visible};
               Visual(g,s,home+u*z-46,baseY+v*z-45,1);
             }
             Arrow(g,home+mouseX*z,baseY+mouseY*z);Text(g,new[]{"碰一下","抱住指针","橘子顶一下"}[j],j*284+142,247);
           }
         }
         Shot(dv,852,286,Path.Combine(path,"pointer"+n.ToString("000")+".png"));
         var hug=new DrawingVisual();double age=Math.Max(0,t-.58),p=Cuddle.Ease(age/.53)*(1-Cuddle.Ease((t-3.05)/.24));
         using(var g=hug.RenderOpen()){
           g.DrawRectangle(UI.Paint("FFFAEF"),null,new Rect(0,0,810,306));g.DrawRectangle(UI.Paint("F3E6D0"),null,new Rect(0,231,810,75));
           for(int j=0;j<3;j++){
              double x=135+270*j;const double y=248;const double scale=1.22;
              g.DrawEllipse(UI.Paint("E4CDAC"),null,new Point(x,232),52,7);
              a.Wear(j==1?6:0,false);
              var rect=new Rect(x-96*scale,y-208*scale,192*scale,208*scale);
              if(j<2){
                 var rear=new Cuddle(true);var fore=new Cuddle(false);rear.State(p,age);fore.State(p,age);
                 if(p>.002)Visual(g,rear,rect.X,rect.Y,scale);
                 var frame=t<.58?Get(a,"blink",34,false):t<3.05?Get(a,"heart",Cuddle.HeartIndex(age),false):Get(a,"beam",Math.Min(27,(int)((t-3.05)*24)),false);
                 rect.Y+=Cuddle.Lift(p,age)*scale;g.DrawImage(frame,rect);
                 if(p>.002)Visual(g,fore,rect.X,y-208*scale,scale);
              }else{
                 double u0=t-1.27;ImageSource frame;
                 if(t<.46)frame=Get(a,"blink",34,false);
                 else if(t<1.05){double fly=(t-.46)/.59;rect.Y-=40*4*fly*(1-fly);frame=Get(a,"lift",15+(int)(fly*22),false);}
                 else if(t<1.27)frame=Get(a,"jump",10+(int)(4*Math.Sin(Math.PI*(t-1.05)/.22)),false);
                 else if(u0<1.38)frame=Get(a,"soft",Cuddle.SmileFrame(u0),false);
                 else frame=Get(a,"beam",(int)((u0-1.38)*20),false);
                 g.DrawImage(frame,rect);
              }
              Text(g,new[]{"抱在手心","穿睡衣也能抱","落地笑一下"}[j],x,264);
           }
         }
         Shot(hug,810,306,Path.Combine(path,"hug"+n.ToString("000")+".png"));
       }
       Together(a,path);
       Console.WriteLine("Preview frames "+n);
    }
    static void StepTest(Art a,string dir){
      var walk=new HandStroll();
      var hand=new ShortPaw{Grip=walk,Visibility=Visibility.Visible};hand.SetArt(a);
      walk.Begin(128,209,186,170,143,0);
      const double z=.83,baseX=726,tip=78;
      var sad=new CursorMoment(4,(tip-baseX)/z,-79);
      for(int n=0;n<240;n++){
        var dv=new DrawingVisual();
        using(var g=dv.RenderOpen()){
          g.DrawRectangle(UI.Paint("FFFAEF"),null,new Rect(0,0,824,434));
          for(int i=0;i<2;i++)g.DrawRectangle(UI.Paint("F2E6CE"),null,new Rect(0,192+i*217,824,25));
          double t=n/24.0;
          double x=170+522*Cuddle.Ease((t-.36)/2.87)-601*Cuddle.Ease((t-4.1)/3.26);
          double y=142+5*Math.Sin(5*t);
          for(int j=0;j<3;j++)walk.Follow(t,1.0/72,x,y,60,764,84);
          g.DrawEllipse(UI.Paint("DECAAA"),null,new Point(walk.X,195),46,5);
          a.Wear(3,false);
          if(t<8.28){
            hand.InvalidateVisual();Visual(g,hand,walk.X-155*walk.Scale,209-208*walk.Scale,walk.Scale);
            g.PushTransform(new ScaleTransform(walk.Flip?-1:1,1,walk.X,0));
            g.DrawImage(Get(a,walk.Pose,walk.Frame,walk.Flip),new Rect(walk.X-96*walk.Scale,209-208*walk.Scale,192*walk.Scale,208*walk.Scale));g.Pop();
          }else g.DrawImage(Get(a,"beam",Math.Min(33,6+(int)((t-8.28)*22)),false),new Rect(walk.X-96*walk.Scale,209-208*walk.Scale,192*walk.Scale,208*walk.Scale));
          Arrow(g,x-24*Cuddle.Ease((t-8.28)/.45),y-39*Cuddle.Ease((t-8.28)/.54));
          Text(g,"牵手散步",66,10);
          a.Wear(0,false);if(t>=.62)sad.Sample(t-.62,sad.AnchorU,-79);
          double foot=baseX+sad.DX*z;
          g.DrawEllipse(UI.Paint("DECAAA"),null,new Point(foot,415),38,5);
          g.DrawImage(Get(a,t>=.62?sad.Clip:"blink",t>=.62?sad.Frame:34,false),new Rect(foot-96*z,427-208*z,192*z,208*z));
          Arrow(g,tip,427-79*z);Text(g,"走来靠靠",66,227);
        }
        Shot(dv,824,434,Path.Combine(dir,"duo"+n.ToString("000")+".png"));
      }
    }
    static void Together(Art a,string dir){
      double t=(DateTime.Today.AddHours(12).ToUniversalTime()-Life.Epoch).TotalSeconds;
      var stroll=new HandStroll();stroll.Begin(105,236,192,154,166,0);
      var arm=new ShortPaw{Grip=stroll,Visibility=Visibility.Visible};arm.SetArt(a);
      var car=new CursorMoment(4,-245,-80);
      var test=new CursorMoment(4,236,-80){Tired=true};
      for(int i=0;i<142;i++){
        double s=i/24.0;
        var dv=new DrawingVisual();
        using(var g=dv.RenderOpen()){
         g.DrawRectangle(UI.Paint("FFFAEF"),null,new Rect(0,0,824,282));
         g.DrawRectangle(UI.Paint("F4E8D0"),null,new Rect(0,216,824,66));
         double x=154+189*Cuddle.Ease((s-.26)/1.49)-292*Cuddle.Ease((s-2.45)/1.87);
         double y=164+6*Math.Sin(4*s);
         for(int it=0;it<3;it++)stroll.Follow(s,1.0/72,x,y,65,358,84);
         car.Sample(Math.Max(0,s-1.1),-245,-80);
         g.DrawEllipse(UI.Paint("E4CDAC"),null,new Point(stroll.X,221),47,6);
         a.Wear(3,false);arm.InvalidateVisual();Visual(g,arm,stroll.X-155,28,1);
         g.PushTransform(new ScaleTransform(stroll.Flip?-1:1,1,stroll.X,0));
         g.DrawImage(Get(a,stroll.Pose,stroll.Frame,stroll.Flip),new Rect(stroll.X-96,28,192,208));g.Pop();
         Arrow(g,x,y);
         g.DrawLine(new Pen(UI.Paint("E2D7C3"),1),new Point(410,13),new Point(410,266));
         double xx=740+car.DX;
         g.DrawEllipse(UI.Paint("E4CDAC"),null,new Point(xx,221),47,6);
         a.Wear(0,false);
         g.DrawImage(Get(a,s<1.1?"blink":car.Clip,s<1.1?35:car.Frame,false),new Rect(xx-96,28,192,208));
         Arrow(g,495,156);
         Text(g,"牵着走，换个方向",205,242);Text(g,"有点委屈，走来靠一会儿",617,242);
        }
        Shot(dv,824,282,Path.Combine(dir,"walk"+i.ToString("000")+".png"));
      }
      for(int k=0;k<2;k++){
        var life=new Life(new Memory{Food=31},a,t,41);life.Cancel();life.Play("blink");a.Wear(k==0?2:4,false);
        var b=new PlayBridge(life);b.Begin();
        var d=new PlayDeck(b,new Rect(0,0,1600,900),440,720,true,false,5);
        var c=b.C;string name=k==0?"rice":"melon";
        for(int rep=0;rep<35&&c.Dish!=name;rep++)b.Select(5);
        for(int i=0;i<86;i++){
          double s=i/20.0;
          if(i==11)c.Begin(c.HX,c.HY);
          if(i>=11&&i<37){double u=Cuddle.Ease((s-.55)/.97);c.Move(395-126*u,290-33*u-37*Math.Sin(u*Math.PI));}
          if(i==37)c.End(false);
          for(int j=0;j<4;j++){life.Tick(life.Now+.0125,true);b.Advance(.0125);}
          d.Snapshot(Path.Combine(dir,name+i.ToString("000")+".png"));
        }
        if(!c.Taken||life.M.LastFood!=name)throw new Exception("preview feed failed: "+name);
        d.Close();b.Finish();
      }
    }
 }
}
