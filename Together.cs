using System;
using System.Linq;
using System.Collections.Generic;

namespace LuluLife
{
    public partial class Life
    {
        public Memo Active
        {
            get
            {
                return M.Notes.FirstOrDefault(x => x.Id == M.ActiveMemo && !x.Done);
            }
        }

        public int OpenCount
        {
            get
            {
                return M.Notes.Count(x => !x.Done);
            }
        }

        public string WorkTitle
        {
            get
            {
                return Active == null ? "这一轮" : Short(Active.Name, 16);
            }
        }

        public string TimeLabel
        {
            get
            {
                return Timed ? (M.Paused ? "已暂停" : Busy ? "专注" : "休息") + "  " + ClockText(Remaining) : State;
            }
        }

        public Memo Note(int id)
        {
            return M.Notes.FirstOrDefault(x => x.Id == id);
        }

        public void Add(string text)
        {
            string name = Clean(text, 60);
            if (name == "")
                return;
            var m = new Memo
            {
                Id = ++M.Sequence,
                Name = name
            };
            M.Notes.Insert(0, m);
            if (!Timed)
                M.ActiveMemo = m.Id;
            Dirty = true;
            if (!Timed && !M.Sleeping && !Away)
            {
                Cancel();
                Play("paper", "记好啦。只做一件也很好。");
            }
        }

        public void PickTask(int id)
        {
            Memo note = Note(id);
            if (note == null || note.Done || Busy)
                return;
            M.ActiveMemo = id;
            Dirty = true;
        }

        public void Remind(int id, int minutes)
        {
            Memo note = Note(id);
            if (note == null || note.Done)
                return;
            note.Due = minutes == 0 ? 0 : Now + 60 * minutes;
            nextReminder = 0;
            Dirty = true;
        }

        public void Complete(int id)
        {
            var todo = Note(id);
            if (todo == null)
                return;
            if (todo.Done)
            {
                todo.Done = false;
                M.TodayDone = Math.Max(0, M.TodayDone - 1);
                if (!Timed)
                    M.ActiveMemo = id;
                Dirty = true;
                return;
            }

            if (Busy && M.ActiveMemo == id)
                StopWork(false);
            todo.Done = true;
            todo.Due = 0;
            M.TodayDone++;
            if (M.ActiveMemo == id)
                M.ActiveMemo = 0;
            Log("完成了「" + Short(todo.Name, 24) + "」。");
            Bond(3);
            if (!Timed && !M.Sleeping)
            {
                Cancel();
                Play(M.TodayDone == 1 || M.TodayDone % 3 == 0 ? "offer" : "clap", M.TodayDone == 1 ? "第一件完成！这朵花给你。" : "今天划掉第 " + M.TodayDone + " 件啦。");
                if (M.TodayDone == 1 || M.TodayDone % 3 == 0)
                {
                    M.Pocket[6]++;
                    M.Flowers++;
                    M.Treasures++;
                }
            }
        }

        public void DeleteDone(int id)
        {
            var t = Note(id);
            if (t != null && t.Done)
            {
                M.Notes.Remove(t);
                Dirty = true;
            }
        }

        public void BeginWork(int minutes)
        {
            if (Busy || DeepSleep)
                return;
            ForgetBed();
            M.UnwindUntil=0;
            M.Sleeping = false;
            Away = false;
            Cancel();
            minutes = Math.Max(1, Math.Min(180, minutes));
            M.Mode = "work";
            M.Duration = minutes;
            M.Length = minutes * 60;
            M.End = Now + M.Length;
            M.Left = 0;
            M.Paused = false;
            Dirty = true;
            if (Active != null)
                Active.Due = 0;
            Log("一起专注 " + minutes + " 分钟" + (Active == null ? "。" : "，做「" + WorkTitle + "」。"));
            Play(First("sand", "paper", "desk"), Name + Line("start"));
        }

        public void Pause()
        {
            if (!Timed)
                return;
            if (!M.Paused)
            {
                M.Left = Remaining;
                M.Paused = true;
                M.End = 0;
            }
            else
            {
                M.End = Now + M.Left;
                M.Left = 0;
                M.Paused = false;
            }

            Dirty = true;
            Cancel();
            Study();
            Speak(M.Paused ? "先放一放，我在这儿等你。" : "回来啦，接着来。");
        }

        public void StopWork(bool explain)
        {
            if (Busy)
            {
                double worked = Math.Max(0, M.Length - Remaining);
                M.TodaySeconds += worked;
                if (worked >= 30)
                    Log("记下了 " + Math.Floor(worked / 60) + " 分 " + (int)(worked % 60) + " 秒的专注。");
            }

            M.Mode = "home";
            M.End = M.Left = M.Length = 0;
            M.Paused = false;
            Dirty = true;
            M.NextBreak = Now + 2700;
            Cancel();
            Idle();
            if (explain)
                Speak(Active != null ? "没做完的，我给你留着。" : "好，时间记下了。");
        }

        public void StartBreak(int minutes)
        {
            if(DeepSleep)return;
            if (Timed)
                StopWork(false);
            ForgetBed();
            M.Sleeping = false;
            Away = false;
            Cancel();
            M.Mode = "break";
            M.Gap = Math.Max(1, Math.Min(45, minutes));
            M.Length = M.Gap * 60;
            M.End = Now + M.Length;
            M.Paused = false;
            Dirty = true;
            Play(First("drink", "tea", "calm"), Line("break"));
            Log("一起歇 " + M.Gap + " 分钟。");
        }

        void TimeUp()
        {
            bool finished = Busy;
            if (finished)
            {
                M.TodaySeconds += M.Length;
                M.FocusCount++;
                M.TodayCount++;
                Bond(2);
                Log("今天的第 " + M.TodayCount + " 段专注结束了。");
            }

            M.End = M.Left = M.Length = 0;
            M.Mode = "home";
            M.Paused = false;
            M.Rest = Clamp(M.Rest + (finished ? -3 : 9));
            M.NextBreak = Now + 2700;
            Dirty = true;
            Cancel();
            if (finished)
            {
                bool crane = M.TodayCount % 2 == 0;
                if (crane)
                {
                    M.PaperCranes++;
                    M.Treasures++;
                    Follow("paperReturn",R.Next(240,450));
                    Log("第 " + M.PaperCranes + " 只纸鹤，留给一起认真做事的今天。");
                }

                bool grumpy=M.DailyLife && M.Strain>=68;
                bool tired=M.DailyLife && (M.Rest<35 || M.Strain>=43);
                Play(crane?"focusbird":grumpy?First("sulk","puzzled"):tired?First("slump","rub"):"edge");
                Ask("rest", Line(crane?"crane":grumpy?"sulk":tired?"tired":"finish")+" 点我歇 "+M.Gap+" 分钟。",28);
            }
            else
            {
                Play(First("beam","wave"));
                Ask("resume", Active != null ? "回来做「" + Short(Active.Name, 9) + "」吗？点我继续。" : Line("resume"), 24);
            }
        }

        void Study()
        {
            if (M.Paused)
            {
                Play(First("companion", "resting", "blink"), "", 18);
                return;
            }

            if (Break)
            {
                previousStudy = Any(previousStudy, "drink", "tea", "calm", "doze", "pause", "resting", "read");
                Play(previousStudy, "", R.Next(12, 33));
                return;
            }

            if(M.DailyLife && M.Strain>=38 && previousStudy!="pause" && R.Next(3)==0){
                previousStudy="pause";
                Play(M.Strain>=68 ? First("sulk","hmm","pause") : First("slump","pause"),"",1.5);
                return;
            }
            previousStudy = Any(previousStudy, "desk", "paper", "read", "brush", "desk", "notes");
            Play(previousStudy, "", Math.Min(Remaining, R.Next(52, 116)));
        }

        public void NapLoop()
        {
            Play(BedPose, "", 86400);
        }

        public void Wake()
        {
            LeaveBed(false);
        }

        public void Launch(string id)
        {
            Cancel();
            if (!Art.Clips.ContainsKey(id))
            {
                Idle();
                return;
            }

            Scene = "";
            Play(id);
            var c = Art.Clips[id];
            if (id == "walk" && !M.Roaming)
                WalkCode = 0;
            if (c.At > 0)
            {
                Scene = id;
                switch (id)
                {
                    case "daisy":
                        break;
                    case "sorry":
                        follow = "戳我一下，还能抱抱吗？";
                        break;
                    case "yam":
                        follow = "嘴上沾灰了？点我擦一下。";
                        break;
                    case "peek":
                        follow = "我躲好啦。找到我就点一下。";
                        break;
                    case "flop":
                        follow = "这里好舒服。点我拉一把？";
                        break;
                    case "edge":
                        follow = "想歇一歇吗？点我一起休息。";
                        break;
                    case "tea":
                        follow = "这一杯给你，点我接住。";
                        break;
                    case "plane":
                        follow = "下一轮想做什么？点我先记下。";
                        break;
                    case "offer":
                        follow = "送你的小花。点我夹进手帐。";
                        break;
                    case "invite":
                        follow = "等你一句话，点我陪你专注。";
                        break;
                    case "ball":
                        follow = "我把球传过去啦，点我接住！";
                        break;
                    case "parcel":
                        follow = "有份小礼物。点我拆开。";
                        break;
                    default:
                        if(!Moments.ContainsKey(id))Scene = "";
                        break;
                }
                if(Scene!="" && Phrases.Lines.ContainsKey(id+"Ask"))follow=Line(id+"Ask");
            }

            // The gallery plays footage. Only deliberate feeding changes hunger.
            if (id=="ball"||id=="jump"||id=="spin"){
                if(Now-M.LastPlayTime>24 && M.DailyLife)M.Rest=Clamp(M.Rest-3);
                M.LastPlayTime=Now;
            }

            if (id == "soak" || id == "pine")
                M.Rest = Clamp(M.Rest + 6);
            M.RecentPlay = id;
            Dirty = true;
        }

        void ResumeScene()
        {
            if (!ReactionHold)
                return;
            Since = Now - Art.Clips[Pose].At / 24.0;
            Until = Since + Art.Clips[Pose].Duration;
            ReactionHold = false;
            Scene = "";
            follow = "";
            SpeechEnd = 0;
            Offer = "";
        }

        void Expire()
        {
            if (ReactionHold)
            {
                if(Scene=="daisy"||Scene=="card"||Scene=="star"||Scene=="drawing"||Scene=="toy"||Scene=="boat"){
                    string folding=Scene;
                    Cancel();
                    Play(folding);
                    retracting=true;
                    Until=Now+(Art.Clips[folding].At+1)/24.0;
                    return;
                }
                bool moody=Scene=="grump" && M.DailyLife && M.SelfPlay && EnabledOwn;
                ResumeScene();
                if(moody){
                    M.LastSulking=Now;Dirty=true;
                    Episode="sulk";Part=1;
                }
                return;
            }

            string choice = Offer;
            Offer = "";
            SpeechEnd = 0;
            if (choice == "plant")
            {
                Play("blink");
                return;
            }

            if (choice == "ball")
                Play("calm", "我捡回来啦。");
            else if (Now >= Until)
                Idle();
        }

        public bool OpenNotes;
        public void Answer()
        {
            string a = Offer, id = Scene;
            Offer = "";
            SpeechEnd = 0;
            Dirty = true;
            if(a.StartsWith("yard/",StringComparison.Ordinal)){
                int which;
                if(AvailableForPlay&&!M.Quiet&&M.PassBall&&M.Invitations&&M.ExtraToys&&M.SelfPlay&&Now<=offerUntil&&int.TryParse(a.Substring(5),out which)&&which>=1&&which<=4)JoinToy=which;
                Idle();return;
            }
            if(a=="food"){OpenFood=true;Idle();return;}
            if(a=="update"){OpenUpdates=true;Idle();return;}
            if (a == "rest")
            {
                StartBreak(M.Gap);
                return;
            }

            if (a == "five")
            {
                int prior = M.Duration;
                BeginWork(5);
                M.Duration = prior;
                return;
            }

            if (a == "resume")
            {
                BeginWork(M.Duration);
                return;
            }

            if (a == "due")
            {
                int k;
                if (int.TryParse(deadlineAction, out k))
                    PickTask(k);
                BeginWork(M.Duration);
                return;
            }

            if (a == "bloom")
            {
                PlantAction();
                return;
            }

            if (a == "plant")
            {
                PlantAction();
                return;
            }

            if (a == "scene")
            {
                ResumeScene();
                Bond(1);
                if(ShareMoment(id))return;
                switch (id)
                {
                    case "daisy":
                        M.PoutUntil=Now+75;M.Mood=Clamp(M.Mood-7);
                        After=First("pout","puzzled");
                        Log("闻了闻小雏菊，一个喷嚏，花瓣全飞啦。");
                        return;
                    case "edge":
                        StartBreak(M.Gap);
                        return;
                    case "invite":
                        BeginWork(M.Duration);
                        return;
                    case "plane":
                        OpenNotes = true;
                        return;
                    case "sorry":
                        Play(First("arms", "grin"), "还好你在。");
                        Log("给了噜噜一个拥抱。");
                        return;
                    case "peek":
                        Play("wave", Line("found"));
                        Log("在小门后找到了噜噜。");
                        return;
                    case "yam":
                        Play(First("soft", "grin"), "这下干净啦。");
                        Log("帮噜噜擦掉了红薯灰。");
                        return;
                    case "flop":
                        Speak("嘿咻，起来啦。");
                        Log("轻轻拉了噜噜一把。");
                        return;
                    case "tea":
                        Speak(Line("sharedTea"));
                        Log("一起喝了一杯茶。");
                        return;
                    case "offer":
                        M.Pocket[6]++;
                        M.Treasures++;
                        M.Flowers++;
                        Log("收下了一朵小花。");
                        Speak("我把这朵夹在手帐里。");
                        return;
                    case "parcel":
                        Find();
                        return;
                    case "ball":
                        M.Rounds++;
                        Log("接到了第 " + M.Rounds + " 个球。");
                        Play(First("heart","bashful","soft"), Line("caught"));
                        Follow("game",R.Next(90,181));
                        return;
                }
            }

            Idle();
        }

        void PlantAction()
        {
            Cancel();
            if (Stage < 0)
            {
                M.Plant = Now;
                M.PlantNotice = 0;
                Log("今天一起种下一粒小种子。");
                Play(First("leaf", "offer"), "等它慢慢长大。过一分钟再来看看。");
            }
            else if (Stage == 3)
            {
                M.Plant = 0;
                M.Flowers++;
                M.Treasures++;
                M.Pocket[6]++;
                Bond(3);
                Log("第 " + M.Flowers + " 朵花夹进了手帐。");
                Play("offer", "这一朵，送给今天的你。");
            }
            else
                Play(First("leaf", "think"), "开花还要 " + ClockText(M.Plant + 360 - Now) + "。");
        }

        void Find()
        {
            Cancel();
            int n = R.Next(8);
            for (int j = 0; j < 8; j++)
            {
                if (M.Pocket[n] == 0)
                    break;
                n = (n + 1) % 8;
            }

            M.Pocket[n]++;
            M.Treasures++;
            M.LastOuting = Now;
            Bond(2);
            Log("噜噜带回了一枚" + Items[n] + "。");
            Play(First("focusbird", "offer"), "今天捡到了" + Items[n] + "，给你收好。");
        }

        public void Surprise(bool direct)
        {
            if (Timed || Away || M.Sleeping)
                return;
            if(!direct && NightOffDuty){NightRoutine(false);return;}
            Cancel();
            var bag = new List<string>();
            Action<string, int> put = (key, v) =>
            {
                if (key != LastRandom && Art.Clips.ContainsKey(key))
                    for (int i = 0; i < v; i++)
                        bag.Add(key);
            };
            put("peek", 1+M.Activity/14);
            InviteDetails(put,direct);
            put("tea", 4);
            put("flop", 3);
            put("sorry", 2);
            put("invite", OpenCount > 0 ? 5 : 2);
            put("tidy", 3);
            put("ball", 1+M.Activity/12);
            put("plane", 2);
            put("light", 2);
            put("focusbird", 2);
            put("spin", 1+M.Activity/18);
            put("edge", 3);
            put("pine", 2);
            put("puzzled", 2);
            put("heart", 1+M.Affection/16);
            put("arms",1+(int)(M.Affection*M.Attention/1400));
            put("hmm",2);put("scratch",2);
            if((direct||CanChat()) && M.PoutUntil<Now)put("daisy",3);
            put("listen", 2);
            put("bashful", 1);
            put("snooze", Local.Hour >= 20 || Local.Hour < 7 ? 5 : 1);
            put("soak", 2);
            if (M.DailyLife && M.Food < 35)put("rumble",6);
            if (M.DailyLife && M.Strain>=60){put("sulk",8);put("slump",6);}

            if (M.Friends > 3)
            {
                put("clap", 2);
                put("offer", 3);
            }

            if(!direct && (IsDrowsy || M.Rest<32 || M.Strain>64 || M.UnwindUntil>Now))bag.RemoveAll(key=>key=="spin"||key=="ball"||key=="jump");
            var fresh=bag.Where(k=>!M.Motions.Contains(k)&&k!=Pose).ToList();
            if(fresh.Count>0)bag=fresh;
            string id = bag[R.Next(bag.Count)];
            LastRandom = id;
            Launch(id);
            Remember(id);
            if(!direct && Scene!=""){
                if(CanChat()){RegisterSpeech();}else{follow=""; Scene="";}
            }
            if(Scene==""){
                string topic=id=="rumble"?"hungry":id=="slump"?"tired":id;
                if(Phrases.Lines.ContainsKey(topic)){
                    if(direct)Speak(Line(topic));else Chat(topic);
                }
            }
        }

        public void Tap(bool head, bool longer = false, bool orange = false)
        {
            if(DeepSleep)return;
            if(!M.Sleeping && !Away && !Timed && !NightOffDuty){
                Company();
                if(TouchOwn(longer))return;
            }
            if (M.Sleeping)
            {
                Wake();
                return;
            }

            if (Away)
            {
                Wake();
                return;
            }

            if (Offer != "")
            {
                Answer();
                return;
            }

            if (Timed)
            {
                Speak((M.Paused ? "已暂停，还剩 " : Busy ? "还有 " : "休息还剩 ") + ClockText(Remaining) + "。");
                return;
            }
            if(M.PoutUntil>Now){
                if(Pose=="daisy"&&After!=""&&Now<Until)return;
                Cancel();M.PoutUntil=0;Comfort(true);Bond(1);
                Play(longer?"arms":"heart",longer?"嗯……抱一会儿就好。":"花瓣飞走了，你还在呢。");
                Log("小花的事已经哄好啦。");return;
            }

            if (Scene != "" && Art.Clips[Pose].At > 0 && Now - Since < Art.Clips[Pose].At / 24.0)
                return;
            if (settling != "")
            {
                RequestCompany();
                Cancel();
                Play(First("rub","doze"));
                return;
            }
            if(NightOffDuty && !longer)
            {
                lastHands=Now;
                Cancel();
                Play(Any(Pose,"rub","droop","doze","snooze"));
                return;
            }
            if (longer)
            {
                Cancel();
                bool tired=M.Strain>=43;
                Comfort(true);
                Play("arms",Line(tired?"comfort":"arms"));
                handlingPet = true;
                return;
            }
            if (handlingPet && Now < Until)
            {
                pendingPet = orange ? 3 : head ? 1 : 2;
                return;
            }
            PetResponse(head, Now-M.LastPat < 5,orange);
        }

        public void Do(string action)
        {
            if (action == "wake")
            {
                if(M.Sleeping || Away)Wake();
                return;
            }
            if(DeepSleep)return;

            if (action == "stop")
            {
                StopWork(true);
                return;
            }

            if (action == "pause")
            {
                Pause();
                return;
            }

            if (action == "sleep" && !Timed)
            {
                EnterSleep("manual");
                return;
            }

            if (M.Sleeping)
            {
                Wake();
                return;
            }

            if (action == "go")
            {
                BeginWork(M.Duration);
                return;
            }

            if (action == "break")
            {
                StartBreak(M.Gap);
                return;
            }

            if (action == "next")
            {
                BeginWork(M.Duration);
                return;
            }

            if (Timed)
            {
                Speak("点暂停就能歇一歇。");
                return;
            }
            if(action=="dream") { Settle("demo"); return; }
            if(action=="trycone" || action=="trysulk" || action=="trytoys"){
                if(!NightOffDuty)StartEpisode(action.Substring(3),true);
                return;
            }

            if (action == "event")
            {
                Surprise(true);
                return;
            }

            if (action == "plant")
            {
                PlantAction();
                return;
            }

            if (action == "find")
            {
                Find();
                return;
            }

            if (action.StartsWith("play/"))
            {
                string name = action.Substring(5);
                Launch(name);
                return;
            }

            if (action.StartsWith("eat/")){Eat(action.Substring(4));return;}
            if (action == "feed")
            {
                Eat(M.Food<38?First("rice","yam"):First("ice","melon"));
                return;
            }

            if (action == "stuck")
            {
                Cancel();
                Play("light", "只做第一小步？点我，先来五分钟。");
                Ask("five", Speech, 14);
                return;
            }

            if (action == "tired")
            {
                Cancel();
                Play(First("tea", "drink"));
                Ask("rest", "我也想休息。点我一起歇一会儿。", 13);
                return;
            }

            if (action == "good")
            {
                Cancel();
                Launch("offer");
                return;
            }
        }
    }
}
