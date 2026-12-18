using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Net;
using System.Diagnostics;
using System.Globalization;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Threading.Tasks;

namespace LuluLife
{
    public static class Distribution
    {
#if PREVIEW
        public static readonly bool IsPreview = true;
#else
        public static readonly bool IsPreview = false;
#endif
        public const string Repo = "https://github.com/Thriphenakob/LuluDay";
        public const string Latest = "https://api.github.com/repos/Thriphenakob/LuluDay/releases/latest";
        public const string Asset = "LuluDay.exe";
        public static readonly Version Current = new Version(1,6,1);
        public static string Label {get{return "v"+Current+(IsPreview?" 相处手册预览":"");}}
        public static string Gate {get{return IsPreview?@"Local\LuluLife-16-GuidePreview":@"Local\LuluLife-Capybara-4";}}
        public static Version ParseTag(string tag)
        {
            if(tag==null||!Regex.IsMatch(tag,@"\Av[0-9]{1,5}\.[0-9]{1,5}\.[0-9]{1,5}\z"))return null;
            Version v;
            return Version.TryParse(tag.Substring(1),out v)?v:null;
        }
        public static bool Newer(string tag,bool preview)
        {
            Version v=ParseTag(tag);
            return v!=null && (v>Current || preview && v==Current);
        }
        public static string Page(string tag)
        {
            return Repo+"/releases"+(ParseTag(tag)==null?"":"/tag/"+tag);
        }
        public static string ParseRelease(string text)
        {
            var obj=new JavaScriptSerializer{MaxJsonLength=1048576}.DeserializeObject(text) as Dictionary<string,object>;
            if(obj==null || !obj.ContainsKey("draft") || !obj.ContainsKey("prerelease") ||
               !object.Equals(obj["draft"],false) || !object.Equals(obj["prerelease"],false))
                throw new InvalidDataException("Not a stable release");
            string tag=obj["tag_name"] as string;
            if(ParseTag(tag)==null)throw new InvalidDataException("Invalid release version");
            var assets=obj["assets"] as object[];
            if(assets==null)throw new InvalidDataException("No assets");
            foreach(var a in assets.OfType<Dictionary<string,object>>())
            {
                if(!a.ContainsKey("name")||!object.Equals(a["name"],Asset))continue;
                string expected=Repo+"/releases/download/"+tag+"/"+Asset;
                if(!object.Equals(a["state"],"uploaded") || Convert.ToInt64(a["size"])<=0 ||
                   !object.Equals(a["browser_download_url"],expected))throw new InvalidDataException("Invalid download");
                return tag;
            }
            return ""; // This release has no Windows build.
        }

        static HttpWebRequest Request(string url)
        {
            var req=(HttpWebRequest)WebRequest.Create(url);
            req.UserAgent="LuluDay-Windows/1.6";
            req.Timeout=9000;req.ReadWriteTimeout=9000;
            req.AllowAutoRedirect=false;
            req.UseDefaultCredentials=false;
            req.AutomaticDecompression=DecompressionMethods.GZip | DecompressionMethods.Deflate;
            return req;
        }
        // No account, credentials, save contents, system information or dynamic download host.
        public static string Fetch()
        {
            // The legacy Framework target rejects SystemDefault on some Windows
            // installations. Use TLS 1.2 and the operating system's certificate checks.
            ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
            try
            {
                var req=Request(Latest);
                req.Accept="application/vnd.github+json";
                using(var response=(HttpWebResponse)req.GetResponse())
                using(var stream=response.GetResponseStream())
                using(var buffer=new MemoryStream())
                {
                    if(response.StatusCode!=HttpStatusCode.OK)throw new InvalidDataException("Unexpected response");
                    byte[] block=new byte[8192];int n;
                    while((n=stream.Read(block,0,block.Length))>0){
                        if(buffer.Length+n>1048576)throw new InvalidDataException("Too large");
                        buffer.Write(block,0,n);
                    }
                    return ParseRelease(Encoding.UTF8.GetString(buffer.ToArray()));
                }
            }
            catch(WebException e)
            {
                using(var resp=e.Response as HttpWebResponse){
                    if(resp==null || ((int)resp.StatusCode!=403 && (int)resp.StatusCode!=429))throw;
                }
                // Shared networks can exhaust the public API allowance. Only inspect
                // GitHub's own stable tag redirect and confirm that its Windows asset exists.
                string prefix=Repo+"/releases/tag/";
                var req=Request(Repo+"/releases/latest");req.Method="HEAD";
                using(var response=(HttpWebResponse)req.GetResponse()){
                    string location=response.Headers["Location"]??"";
                    if(!location.StartsWith(prefix,StringComparison.Ordinal))throw new InvalidDataException();
                    string tag=location.Substring(prefix.Length);
                    if(ParseTag(tag)==null)throw new InvalidDataException();
                    var file=Request(Repo+"/releases/download/"+tag+"/"+Asset);file.Method="HEAD";
                    using(var available=(HttpWebResponse)file.GetResponse()){
                        int code=(int)available.StatusCode;
                        if(code!=200 && code!=302 && code!=307)throw new InvalidDataException();
                        return tag;
                    }
                }
            }
        }
    }

    public partial class Memory
    {
        public bool CheckForUpdates=true;
        public double LastCheck, LastSuccess, DeferUpdate;
        public string RemoteTag="", NotifiedTag="", IgnoreTag="";
    }
    public partial class Life
    {
        public bool OpenUpdates;
        public bool NewBuild {get{return Distribution.Newer(M.RemoteTag,Distribution.IsPreview);}}
        public bool DueForCheck {
            get {return M.CheckForUpdates && (M.LastCheck<=0 || M.LastCheck>Now+300 || Now-M.LastCheck>=86400);}
        }
        public void GotRelease(string tag)
        {
            if(M.RemoteTag!=tag){M.DeferUpdate=0;M.NotifiedTag="";}
            M.RemoteTag=tag;M.LastSuccess=Now;Dirty=true;
        }
        public bool NotifyUpgrade()
        {
            if(!M.CheckForUpdates || !NewBuild || Timed || M.Sleeping || M.Quiet || Away || NightOffDuty ||
                 Offer!="" || Scene!="" || Episode!="" || SpeechEnd>Now || settling!="" || Now<M.DeferUpdate ||
               M.NotifiedTag==M.RemoteTag || M.IgnoreTag==M.RemoteTag)return false;
            Ask("update","有新版本 "+M.RemoteTag+"，点我看看。",16);
            M.NotifiedTag=M.RemoteTag;Dirty=true;return true;
        }
        public void Defer(bool skip)
        {
            M.IgnoreTag=skip?M.RemoteTag:"";
            M.DeferUpdate=skip?0:Now+86400;M.NotifiedTag="";
            if(Offer=="update")Cancel();
            Dirty=true;
        }
    }
    public partial class Desktop
    {
        double nextUpdateCheck=Life.Clock+12,manualAfter;
        public string UpdateStatus="";
        bool checking;
        public void CheckRelease(bool manual)
        {
            if(Distribution.IsPreview){UpdateStatus="本地互动预览不联网检查更新。";return;}
            if(testing || closed || checking || Store.FileName!=Path.Combine(Store.Folder,"companion.json"))return;
            if(!manual && !L.DueForCheck)return;
            if(manual && Life.Clock<manualAfter){UpdateStatus="刚查过了，稍等片刻再试。";return;}
            checking=true;manualAfter=Life.Clock+20;
            UpdateStatus="正在连接 GitHub…";
            M.LastCheck=Life.Clock;L.Dirty=true;
            Task.Run(delegate {
                string tag=null;
                try{tag=Distribution.Fetch();}catch(Exception){}
                if(Dispatcher.HasShutdownStarted)return;
                Dispatcher.BeginInvoke(new Action(delegate{
                    if(closed)return;
                    checking=false;
                    if(tag==null)UpdateStatus="暂时没连上 GitHub。可以稍后再查，或打开发行页。";
                    else{
                        L.GotRelease(tag);
                        UpdateStatus=tag==""?"最新发布尚无 Windows 文件。":L.NewBuild?"有新版本 "+tag+" 可用。":"已是当前最新版本。";
                    }
                    if(!manual && M.CheckForUpdates && IsVisible && !held && !flying && panel==null)L.NotifyUpgrade();
                    if(panel!=null)panel.UpgradeChanged();
                    Save();
                }));
            });
        }
        void UpdateTick(bool paused)
        {
            if(Distribution.IsPreview || testing || L.Now < nextUpdateCheck)return;
            nextUpdateCheck=L.Now+20;
            if(L.DueForCheck)CheckRelease(false);
            if(!paused)L.NotifyUpgrade();
        }
        public void OpenRelease()
        {
            try {
                Process.Start(new ProcessStartInfo(Distribution.Page(M.RemoteTag)){UseShellExecute=true});
            }catch(Exception){UpdateStatus="请在浏览器中打开 "+Distribution.Repo+"/releases";if(panel!=null)panel.UpgradeChanged();}
        }
    }
}
