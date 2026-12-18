using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Collections.Generic;
using System.Web.Script.Serialization;
namespace LuluLife {
 public static partial class Test {
    internal static void GuideChecks(string folder){
       string old=Store.FileName;
       Store.FileName=Path.Combine(folder,"guide-isolated.json");
       try{
         using(var ev=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset)){
            var host=new Desktop(ev);var panel=new PanelWindow(host);
            panel.ProveGuide(folder);panel.Close();host.Close();
         }
       } finally { Store.FileName=old; }
       Check(Lesson.All.Length==18,"all guide chapters");
    }
 }
 public partial class PanelWindow {
    internal void ProveGuide(string folder){
      var json=new JavaScriptSerializer();string before=json.Serialize(m);
      var bad=new List<string>();var ok=new List<string>();
      bool film=Environment.GetEnvironmentVariable("GUIDEFILM")=="1";
      int counter=0;
      Go(0);
      Test.Export((UIElement)Content,402,(int)Math.Ceiling(Height),Path.Combine(folder,"entry-guide.png"));
      string pose=l.Pose;var oldFrame=art.Current;
      for(int i=0;i<Lesson.All.Length;i++){
         var item=Lesson.All[i];ChooseLesson(i);
         if(stage==null||lastPhase!=0||item.Steps.Length!=3||item.A>=item.B||item.B>=item.Duration)throw new Exception("incomplete guide "+i);
         double focus=(item.A+item.B)/2;
         if(i==8)focus=2.93;if(i==13)focus=3.35;if(i==7)focus=3.75;if(i==6)focus=2.55;
         int n=(int)(item.Duration*24)-1,focusFrame=(int)Math.Round(focus*24);
         for(int j=0;j<=n;j++){
             if(j>0)stage.Advance(1.0/24);
             RefreshGuide();
             if(j==focusFrame)Test.Export((UIElement)Content,402,(int)Math.Ceiling(Height),Path.Combine(folder,"guide-"+i+".png"));
             if(film&&(i==0||i==5||i==8||i==13)){
                 Test.Export((UIElement)Content,402,600,Path.Combine(folder,"sample"+(counter++).ToString("0000")+".png"));
             }
         }
         if(!stage.Success||lastPhase!=2)bad.Add(i+" "+item.Tab+" "+stage.State);
         else ok.Add(i+" "+item.Tab);
         stage.Advance(.12);RefreshGuide();
         if(stage.Time>.2||lastPhase!=0)throw new Exception("loop "+i);
         PauseGuide(true);double stopped=stage.Time;
         GuideTick(null,EventArgs.Empty);
         if(!guidePaused||stopped!=stage.Time||guideTimer.IsEnabled)throw new Exception("pause");
         ReplayGuide();if(stage.Time!=0||guidePaused)throw new Exception("replay");
         if(i==13){
             for(int j=0;j<110;j++)stage.Advance(1.0/24);
             if(!stage.Success)throw new Exception("meal demo after replay");
         }
         var prev=guideTimer;Go(0);if(prev.IsEnabled||stage!=null||guideTimer!=null)throw new Exception("guide cleanup");
      }
      if(json.Serialize(m)!=before||art.Current!=oldFrame||l.Pose!=pose)throw new Exception("guide altered live state");
      File.WriteAllLines(Path.Combine(folder,"guide.txt"),ok.ToArray());
      if(bad.Count!=0)throw new Exception("lesson did not complete: "+String.Join(",",bad.ToArray()));
    }
 }
}
