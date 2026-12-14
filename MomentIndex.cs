// Generated from the curated action list.
using System.Collections.Generic;
namespace LuluLife {
    public partial class Life {
        static readonly HashSet<string> Fresh = new HashSet<string>{"ear","cheeks","sway","stretcharm","fold","swayhead","patshorts","chin","shoulder","fingers","pocket","startle","proud","bash","phew","wait","grump","excited","patbelly","sigh","headshake","bubble","windmill","blocks","boat","biscuit","toy","star","card","drawing","apple","milk","iceoops","scarf","pillowhug","brushteeth","towel","glasses","notes","clock","mug","tailor","juggle"};
        public static bool FreshClip(string name){return Fresh.Contains(name) || name=="stash" || name=="lick" || name=="peep" || name=="nibble" || name=="guilty";}
        public static readonly Dictionary<string,Moment> Moments = new Dictionary<string,Moment>{
            {"cheeks",new Moment("phew","跟噜噜比了一次憋气。")},
            {"bash",new Moment("heart","和躲在手心里的噜噜对上了眼。")},
            {"grump",new Moment("arms","噜噜抱着胳膊生闷气，后来和好了。")},
            {"bubble",new Moment("startle","一起戳破了一颗鼻尖上的泡泡。")},
            {"windmill",new Moment("cheeks","一人吹了一口气，小风车转起来了。")},
            {"blocks",new Moment("puzzled","刚搭好的积木塔，哗啦倒成了一排。")},
            {"boat",new Moment("wave","目送一艘小纸船出发。")},
            {"toy",new Moment("arms","今天的拥抱有三份，我、你，还有小熊。")},
            {"star",new Moment("proud","偷偷把一个心愿藏进了星星里。")},
            {"card",new Moment("bash","拆开了噜噜亲手写的小信。")},
            {"drawing",new Moment("proud","把噜噜画的小太阳贴进了奇遇册。")},
            {"tailor",new Moment("patshorts","和噜噜量了量肚皮，短裤还穿得下。")},
            {"juggle",new Moment("proud","抛了一颗薄荷绿的球，差一点砸到橘子。")},
        };
    }
}
