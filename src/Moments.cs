using System;
using System.Linq;
using System.Collections.Generic;

namespace LuluLife
{
    public partial class Memory
    {
        public List<string> Shared = new List<string>();
        public bool Invitations=true;
        public string ReturnTo="";
        public string Washed="", Brushed="";
        public double ReturnAt;
    }

    public sealed class Moment
    {
        public readonly string End, Note;
        public Moment(string end,string note){End=end; Note=note;}
    }

    public partial class Life
    {
        void InitMoments(){
            M.Shared=(M.Shared ?? new List<string>()).Where(k=>k!=null && Moments.ContainsKey(k)).Distinct().ToList();
            if(String.IsNullOrEmpty(M.ReturnTo) || !Moments.ContainsKey(M.ReturnTo) ||
               M.ReturnAt>Now+1200 || M.ReturnAt<Now-900)M.ReturnTo="";
        }

        bool ShareMoment(string id){
            Moment item;
            if(!Moments.TryGetValue(id,out item))return false;
            bool first=!M.Shared.Contains(id);
            if(first)M.Shared.Add(id);
            Log((first?"初次 · ":"")+item.Note);
            if(M.DailyLife){
                M.Attention=Clamp(M.Attention-20);
                if(id=="grump" || id=="toy")Comfort(true);
                else M.Strain=Clamp(M.Strain-3);
                if(M.Invitations && (id=="card" || id=="boat" || id=="star" || id=="blocks")){
                    M.ReturnTo=id;M.ReturnAt=Now+R.Next(300,721);
                }
            }
            After=item.End;
            Speak(Line(id+"Yes"),4.4);
            Dirty=true;
            return true;
        }

        bool RecallMoment(){
            if(M.ReturnTo==""||Now<M.ReturnAt)return false;
            if(M.Invitations && M.Voice>0 && Now<=M.ReturnAt+900 && !CanChat())return false;
            string id=M.ReturnTo;
            if(Now<=M.ReturnAt+900 && (M.Food<=31 || M.Strain>60))return false;
            M.ReturnTo="";Dirty=true;
            if(!M.Invitations || Now>M.ReturnAt+900 || NightOffDuty || IsDrowsy)return false;
            string next=id=="card"?"paper":id=="boat"?"glance":id=="star"?"swayhead":"proud";
            Play(next);Remember(next);
            Chat(id+"Later");
            return true;
        }

        bool WashUp(){
            if(!M.DailyRhythm || NightOffDuty || M.Food<=31 || M.Strain>=68)return false;
            int morning=(Minute-M.RiseMinute+1440)%1440;
            int evening=(M.BedMinute-Minute+1440)%1440;
            if(morning<65 && M.Washed!=M.Day){
                M.Washed=M.Day;Play("towel");Remember("towel");Dirty=true;return true;
            }
            if(evening>=3 && evening<=24 && M.Brushed!=M.Day){
                M.Brushed=M.Day;Play("brushteeth","",0,"pillowhug");Remember("brushteeth");Dirty=true;return true;
            }
            return false;
        }

        void IdleDetails(Action<string,int> add,bool tired,int active,int still){
            add("glasses",OpenCount>0?12:4);
            add("notes",OpenCount>0?11:4);
            add("mug",tired?13:5);
            if(!tired)add("tailor",3);
            foreach(string id in new[]{"ear","headshake","fold","swayhead","fingers","chin","patshorts","pocket","stretcharm"})
                add(id,3+still/2);
            if(M.Food>73 && Now-M.LastMeal<1000)add("patbelly",24);
            if(M.Attention>=53)add("wait",8+M.Affection/8);
            if(tired){
                add("pillowhug",14);
                add("phew",14);add("sigh",10);
                if(M.Strain>54 && Now-M.LastSulking>=7800)add("grump",6);
                if(M.Rest<38)add("wait",5);
            }else{
                if(Local.Month==12 || Local.Month<3)add("scarf",7);
                add("sway",active+5);add("cheeks",active);add("proud",4);add("excited",active/2);
                add("windmill",4);add("bash",2+M.Affection/14);
            }
        }

        void TouchDetails(List<string> pool,bool head,bool again){
            if(IsDrowsy || NightOffDuty){pool.AddRange(new[]{"phew","chin","wait"});return;}
            if(head)pool.AddRange(new[]{"ear","fold","swayhead","fingers","headshake"});
            else pool.AddRange(new[]{"sway","pocket","patshorts","startle"});
            if(M.Strain>54)pool.AddRange(new[]{"sigh","phew","chin"});
            if(again)pool.AddRange(new[]{"startle","headshake","swayhead"});
            if(!M.Quiet && M.Invitations){
                if(head)pool.Add("bash");else pool.Add("cheeks");
                if(again&&!head || M.Strain>58)pool.AddRange(new[]{"grump","grump"});
            }
            if(M.Food>76 && !head)pool.AddRange(new[]{"patbelly","patbelly"});
        }

        void InviteDetails(Action<string,int> put,bool direct){
            bool tired=IsDrowsy || M.Rest<32 || M.Strain>64 || M.UnwindUntil>Now;
            if(!direct && (!M.Invitations || !CanChat()))return;
            foreach(string id in Moments.Keys){
                bool gentle=id=="toy" || id=="card" || id=="star" || id=="bash" || id=="grump" || id=="boat";
                if(tired&&!gentle&&!direct)continue;
                if(id=="grump" && (M.Strain<42 || Now-M.LastSulking<7800)&&!direct)continue;
                int weight=gentle ? 2+M.Affection/16 : 2+M.Activity/14;
                if(!M.Shared.Contains(id))weight+=4;
                if(id=="star" && Local.Hour>=18)weight+=9;
                if(id=="grump" && M.Strain>55)weight+=13;
                put(id,weight);
            }
        }
    }
}
