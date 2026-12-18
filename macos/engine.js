// The macOS app runs this file locally in JavaScriptCore. All times are Unix seconds.
(function (global) {
'use strict';
const gifts=['鹅卵石','白贝壳','银杏叶','玻璃珠','橘子邮票','松果船','小雏菊','金铃铛'];
const questions={
  sorry:'戳我一下，还能抱抱吗？', yam:'点我帮忙擦掉红薯灰。',peek:'我躲好啦。找到我就点一下。',
  flop:'这里好舒服。点我拉一把？',edge:'想歇一歇吗？点我一起休息。',tea:'这一杯给你，点我接住。',
  plane:'下一轮想做什么？点我先记下。',offer:'送你的小花。点我夹进手帐。',invite:'点我陪你专注。',
  ball:'我把球传过去啦，点我接住！',
  daisy:'闻到小花的香味了吗？',cheeks:'谁先忍不住笑？',bash:'捂住脸，你还认得我吗？',
  grump:'哼……你哄我一下嘛。',bubble:'快来戳一下泡泡！',windmill:'一起吹一口气吧。',
  blocks:'快帮我扶一下！',boat:'要一起送小船出发吗？',toy:'小熊也想抱抱。',star:'一起许个愿吧。',
  card:'收件人是你，点我拆开。',drawing:'我画的太阳像不像？',tailor:'帮我量一量肚皮。',juggle:'我能接住吗？'
};
const extraReplies={
  daisy:['soft','一起闻了闻小花。'],cheeks:['phew','一起鼓起脸又松了口气。'],bash:['heart','在小手后面找到了噜噜。'],
  grump:['arms','和闹别扭的噜噜和好了。'],bubble:['startle','一起戳破了一颗泡泡。'],windmill:['cheeks','小风车转起来了。'],
  blocks:['puzzled','积木哗啦倒了一地。'],boat:['wave','目送小纸船出发。'],toy:['arms','和小熊一起抱了抱。'],
  star:['proud','一起许了个小心愿。'],card:['bash','拆开了噜噜的信。'],drawing:['proud','收下了它画的小太阳。'],
  tailor:['patshorts','量好肚皮，裤子还穿得下。'],juggle:['proud','小球接住啦。']
};
const currentVersion='1.2.0';
function hasUpdate(v){
  if(!/^(0|[1-9][0-9]{0,4})(\.(0|[1-9][0-9]{0,4})){2}$/.test(v||''))return false;
  const a=v.split('.').map(Number),b=currentVersion.split('.').map(Number);
  for(let i=0;i<3;i++)if(a[i]!==b[i])return a[i]>b[i];
  return false;
}
const pick=(a,avoid)=>{const b=a.filter(x=>x!==avoid);return b.length?b[Math.floor(Math.random()*b.length)]:a[0]};
const clean=(s,n)=>Array.from(String(s||'').replace(/[\r\n]+/g,' ').trim()).slice(0,n).join('');
const pad=x=>String(x).padStart(2,'0');
function day(t){const d=new Date(t*1000);return [d.getFullYear(),pad(d.getMonth()+1),pad(d.getDate())].join('-')}
function clock(seconds){let x=Math.ceil(Math.max(0,seconds));return pad(Math.floor(x/60))+':'+pad(x%60)}
class Life {
  constructor(library,saved,now){
    this.lib=library;this.now=now;
    const init={first:now,last:now,day:day(now),notes:[],serial:0,active:0,diary:[],nick:'',friends:0,
      plant:0,announced:0,cranes:0,rounds:0,pocket:gifts.map(()=>0),today:0,done:0,minutes:0,all:0,
      mode:'home',duration:25,gap:5,end:0,left:0,length:0,paused:false,sleep:false,zoom:1,pace:1,
      quiet:false,roam:true,pin:true,welcome:true,remind:true,showTime:false,fling:false,lastSnack:0,
      autoUpdate:true,lastCheck:0,lastSuccess:0,macVersion:'',notified:'',skip:'',remindAfter:0};
    let restored=null;
    try{restored=JSON.parse(saved||'null')}catch(_){}
    if(!restored||!Array.isArray(restored.notes)||!Array.isArray(restored.diary)||
       !Array.isArray(restored.pocket)||restored.pocket.length!==8)restored=null;
    const s=this.s=Object.assign(init,restored||{});
    this.updateState='';this.autoOffer=true;
    if(!hasUpdate(s.macVersion))s.macVersion='';
    this.away=false;this.nextBreak=now+2700;this.lastTap=0;this.dirty=true;
    this.page=-1;this.lastRandom='';this.nextDue=0;this.clear();this.roll();
    if(!restored)this.log('带着一颗小橘子，搬进了你的桌面。');
    if(this.timed()){
      if(!s.paused&&this.left()<=0)this.timeUp();else this.study();
    }else if(s.sleep)this.nap();
    else{
      this.play('wave');
      if(!s.quiet){
        const n=s.nick?s.nick+'，':'';
        if(this.active())this.ask('resume',n+'上次的便签还在，接着做吗？',13);
        else this.say(n+(restored?'回来啦。':'你好呀！右键打开小屋。'));
      }
    }
  }
  roll(){
    const s=this.s;
    if(s.day!==day(this.now)){s.day=day(this.now);s.today=s.minutes=s.done=0;this.dirty=true}
  }
  log(text){
    const d=new Date(this.now*1000);
    this.s.diary.unshift(pad(d.getMonth()+1)+'/'+pad(d.getDate())+'  '+pad(d.getHours())+':'+pad(d.getMinutes())+'   '+text);
    this.s.diary.length=Math.min(96,this.s.diary.length);this.dirty=true;
  }
  timed(){return this.s.mode!=='home'}
  left(){return this.s.paused?this.s.left:Math.max(0,this.s.end-this.now)}
  active(){return this.s.notes.find(n=>!n.done&&n.id===this.s.active)}
  ready(){return !this.timed()&&!this.s.sleep&&!this.away}
  stage(){const a=this.now-this.s.plant;return !this.s.plant?-1:a<60?0:a<180?1:a<360?2:3}
  schedule(){
    const p=this.s.pace;
    this.eventAt=this.now+[620,270,96][p]+Math.random()*[400,234,114][p];
    this.soloAt=this.now+[105,35,16][p]+Math.random()*[60,35,21][p];
  }
  clear(){this.offer='';this.held=false;this.scene='';this.text='';this.sayUntil=0;this.schedule()}
  say(text,seconds=4){this.text=text;this.sayUntil=this.now+seconds}
  ask(kind,text,seconds){this.offer=kind;this.say(text,seconds)}
  play(id,hold=0){
    this.pose=this.lib[id]?id:'blink';this.since=this.now;this.hold=hold;
    this.until=this.now+this.lib[this.pose].count/24+hold;
    this.direction=this.pose==='walk'&&this.s.roam?(Math.random()<.5?1:-1):0;
  }
  idle(){
    if(this.s.sleep||this.away)return this.nap();
    if(this.timed())return this.study();
    this.play(pick(['resting','blink','calm'],this.pose),3+Math.random()*4);
  }
  study(){
    if(this.s.paused)return this.play('resting',16);
    const working=this.s.mode==='work';
    this.play(pick(working?['desk','paper','read','brush','desk']:['drink','tea','calm','doze','pause','read'],this.pose),
      Math.min(this.left(),working?50+Math.random()*55:12+Math.random()*20));
  }
  nap(){this.play('sleep',86400)}
  stop(){
    const s=this.s;
    if(s.mode==='work')s.minutes+=Math.max(0,s.length-this.left())/60;
    s.mode='home';s.paused=false;s.end=s.length=s.left=0;
    this.nextBreak=this.now+2700;this.clear();this.idle();this.dirty=true;
  }
  start(work,min){
    const s=this.s;
    if(this.timed())this.stop();
    this.away=false;s.sleep=false;this.clear();s.mode=work?'work':'break';
    s.length=min*60;s.end=this.now+s.length;s.left=0;s.paused=false;
    if(work&&this.active())this.active().due=0;
    this.log(work?'一起专注 '+min+' 分钟'+(this.active()?'，做「'+this.active().name+'」。':'。'):'一起歇 '+min+' 分钟。');
    this.play(work?'sand':'drink');this.say(work?'这一轮我陪你。':'你也喝口水吧。');
  }
  timeUp(){
    const s=this.s,work=s.mode==='work';
    this.stop();
    if(work){
      s.today++;s.all++;s.friends+=2;
      const crane=s.today%2===0;
      this.log('今天第 '+s.today+' 轮专注结束。');
      if(crane){s.cranes++;this.log('第 '+s.cranes+' 只纸鹤，留给一起认真做事的今天。')}
      this.play(crane?'focusbird':'edge');this.ask('rest',(crane?'纸鹤送给你！':'到点啦！')+'点我歇 '+s.gap+' 分钟。',28);
    }else{this.play('wave');this.ask('resume','休息好啦？点我再来一轮。',24)}
  }
  add(text){
    const name=clean(text,60),s=this.s;
    if(!name)return;
    const note={id:++s.serial,name,done:false,due:0};
    s.notes.unshift(note);
    if(!this.timed())s.active=note.id;
    if(this.ready()){this.clear();this.play('paper');this.say('记好啦。只做一件也很好。')}
    this.dirty=true;
  }
  complete(note){
    const s=this.s;if(!note)return;
    if(note.done){note.done=false;s.done=Math.max(0,s.done-1);if(!this.timed())s.active=note.id;return}
    if(s.mode==='work'&&s.active===note.id)this.stop();
    if(s.active===note.id)s.active=0;
    note.done=true;note.due=0;s.done++;s.friends+=3;
    this.log('完成了「'+note.name+'」。');
    if(this.ready()){
      const flower=s.done===1||s.done%3===0;
      if(flower)s.pocket[6]++;
      this.clear();this.play(flower?'offer':'clap');this.say(flower?'这朵花给你。':'今天划掉第 '+s.done+' 件啦。');
    }
  }
  launch(id){
    if(!this.ready()||!this.lib[id])return;
    this.clear();this.play(id);
    if(questions[id]&&this.lib[id].cue)this.scene=id;
    if(['yam','melon','ice'].includes(id)){this.s.lastSnack=this.now;this.dirty=true}
  }
  surprise(){
    const s=this.s;
    const bag=['peek','tea','flop','tidy','ball','plane','light','spin','edge','pine','puzzled','grin','sorry','soak','focusbird','walk','think'];
    bag.push(...Object.keys(extraReplies),'tangerine','ear','fold','excited','pocket','stash','nibble','glasses','mug','pillowhug');
    if(s.notes.some(n=>!n.done))bag.push('invite','invite','invite');
    if(this.now-s.lastSnack>240)bag.push('yam','melon','ice');
    if(s.friends>3)bag.push('offer','clap');
    const h=new Date(this.now*1000).getHours();
    if(h>=20||h<7)bag.push('snooze','snooze','doze');
    this.lastRandom=pick(bag.filter(x=>this.lib[x]&&(x!=='walk'||s.roam)),this.lastRandom);
    this.launch(this.lastRandom);
    if(this.pose==='tidy')this.say('边边角角我来收拾。');
    if(this.pose==='light')this.say('想到一个办法了！');
  }
  plant(){
    const s=this.s;this.clear();
    if(!s.plant){s.plant=this.now;s.announced=0;this.play('leaf');this.log('一起种下了一粒种子。');this.say('等它慢慢长大。')}
    else if(this.stage()===3){s.plant=0;s.pocket[6]++;s.friends+=3;this.play('offer');this.log('小花夹进了手帐。');this.say('这一朵，送给今天的你。')}
    else{this.play('leaf');this.say('还有 '+clock(s.plant+360-this.now)+' 开花。')}
  }
  release(){
    if(this.held){
      this.since=this.now-this.lib[this.pose].cue/24;this.until=this.since+this.lib[this.pose].count/24;
    }
    this.clear();
  }
  answer(){
    const choice=this.offer,id=this.scene,s=this.s;this.release();this.dirty=true;
    if(choice==='update'){this.page=6;return}
    if(choice==='rest')this.start(false,s.gap);
    if(choice==='resume')this.start(true,s.duration);
    if(choice==='five')this.start(true,5);
    if(choice==='bloom')this.plant();
    if(choice==='due'){s.active=this.dueID;this.start(true,s.duration)}
    if(choice!=='scene')return;
    s.friends++;
    if(id==='edge')this.start(false,s.gap);
    if(id==='invite')this.start(true,s.duration);
    if(id==='plane')this.page=1;
    const replies={...extraReplies,
      sorry:['arms','给了噜噜一个拥抱。'],peek:['wave','在小门后找到了噜噜。'],
      yam:['soft','帮噜噜擦掉了红薯灰。'],flop:['grin','轻轻拉了噜噜一把。'],
      tea:['soft','一起喝了一杯茶。'],offer:['grin','收下了一朵小花。'],ball:['grin','接球成功！']
    };
    if(replies[id]){
      if(id==='offer')s.pocket[6]++;
      if(id==='ball')s.rounds++;
      const [pose,text]=replies[id];this.play(pose);this.log(text);this.say(text);
    }
  }
  tap(where){
    const s=this.s;
    if(s.sleep||this.away){this.wake();return}
    if(this.offer){this.answer();return}
    if(this.timed()){this.say((s.paused?'已暂停，还剩 ':'还剩 ')+clock(this.left()));return}
    if(this.scene)return;
    const again=this.now-this.lastTap<4;this.lastTap=this.now;
    if(!again)s.friends++;
    this.clear();
    this.play(where==='long'?'arms':again?'grin':where==='head'?pick(['soft','grin','invite']):pick(['jump','spin','puzzled']));
    if(where==='long')this.say('嗯，抱一下。');
  }
  wake(){
    this.away=false;this.s.sleep=false;this.clear();this.play('wave');this.say('回来啦。');this.dirty=true;
  }
  act(type,value,now){
    this.now=now;this.roll();
    const s=this.s;
    if(this.timed()&&!s.paused&&this.left()<=0)this.timeUp();
    const n=s.notes.find(e=>e.id===Number(value));
    this.dirty=true;
    switch(type){
      case 'checking':
        s.lastCheck=now;this.updateState='checking';this.autoOffer=value==='auto';break;
      case 'checked':
        if(!value){this.updateState='failed';break}
        if(value!==s.macVersion){s.remindAfter=0;s.notified=''}
        s.macVersion=value;s.lastSuccess=now;this.updateState='ok';break;
      case 'skipVersion':case 'later':
        s.skip=type==='skipVersion'?s.macVersion:'';s.remindAfter=type==='later'?now+86400:0;
        s.notified='';this.autoOffer=true;if(this.offer==='update')this.release();break;
      case 'tap':this.tap(value);break;
      case 'add':this.add(value);break;
      case 'select':if(n&&!n.done&&!this.timed())s.active=n.id;break;
      case 'done':this.complete(n);break;
      case 'remove':if(n&&n.done)s.notes=s.notes.filter(e=>e!==n);break;
      case 'remind':if(n&&!n.done){n.due=n.due?0:now+600;if(this.dueID===n.id&&this.offer==='due')this.clear()}break;
      case 'focus':if(!this.timed()){this.add(value);this.start(true,s.duration)}break;
      case 'pause':if(this.timed()){
        if(!s.paused){s.left=this.left();s.end=0}else s.end=this.now+s.left;
        s.paused=!s.paused;this.clear();this.study();this.say(s.paused?'我在这儿等你。':'接着来。');
      }break;
      case 'stop':if(this.timed())this.stop();break;
      case 'rest':this.start(false,s.gap);break;
      case 'wake':if(s.sleep||this.away)this.wake();break;
      case 'nick':s.nick=clean(value,9);break;
      case 'toggle':
        if(['quiet','roam','pin','welcome','remind','showTime','fling','autoUpdate'].includes(value)){
          s[value]=!s[value];
          if(value==='autoUpdate'&&!s.autoUpdate&&this.offer==='update')this.release();
          if((value==='quiet'&&s.quiet)||(value==='welcome'&&!s.welcome)){this.away=false;this.clear();this.idle()}
          if(value==='roam'&&!s.roam)this.direction=0;
        }break;
      case 'duration':if([5,15,25,45].includes(+value)&&!this.timed())s.duration=+value;break;
      case 'gap':if([3,5,10].includes(+value))s.gap=+value;break;
      case 'zoom':case 'pace':if([0,1,2].includes(+value)){s[type]=+value;this.schedule()}break;
      default:
        if(!this.ready())return;
        if(type==='play')this.launch(value);
        if(type==='plant')this.plant();
        if(type==='random')this.surprise();
        if(type==='feed'){
          if(now-s.lastSnack<20){this.launch('soft');this.say('肚子圆了，先给你留着。')}
          else this.launch(pick(['yam','melon','ice']));
        }
        if(type==='find'){
          const empty=gifts.map((_,i)=>i).filter(i=>!s.pocket[i]);
          const k=empty.length?pick(empty):Math.floor(Math.random()*8);
          s.pocket[k]++;s.friends+=2;this.launch('focusbird');this.log('带回一枚'+gifts[k]+'。');this.say('捡到一枚'+gifts[k]+'，给你收好。');
        }
        if(type==='sleep'){s.sleep=true;this.clear();this.nap();this.log('蜷成一团，睡着了。')}
        if(type==='stuck'){this.launch('light');this.ask('five','先做五分钟？点我开始。',14)}
        if(type==='tired'){this.clear();this.play('tea');this.ask('rest','点我一起歇一会儿。',15)}
    }
  }
  step(now,inactive,blocked){
    this.now=now;this.roll();const s=this.s;
    if(this.timed()&&!s.paused&&this.left()<=0){this.timeUp();return}
    if(blocked)return;
    if(!this.timed()&&!s.sleep&&!s.quiet&&s.welcome&&inactive>=185&&!this.away){
      this.clear();this.away=true;this.nap();return;
    }
    if(this.away&&inactive>=0&&inactive<3){this.wake();this.nextBreak=now+2700;return}
    if(s.sleep||this.away){if(now>=this.until)this.nap();return}
    if(this.offer&&now>=this.sayUntil)this.release();
    if(this.held||this.offer)return;
    if(!s.quiet&&!this.timed()&&now>=this.nextDue){
      this.nextDue=now+5;
      const due=s.notes.find(n=>!n.done&&n.due&&n.due<=now);
      if(due){
        this.clear();this.dueID=due.id;due.due=0;this.dirty=true;this.play('paper');
        this.ask('due','要开始「'+clean(due.name,13)+'」吗？',18);return;
      }
    }
    if(this.scene&&(now-this.since)*24>=this.lib[this.pose].cue&&now<this.until){
      this.held=true;this.ask('scene',questions[this.pose],6.5);return;
    }
    if(this.autoOffer&&s.autoUpdate&&!this.timed()&&!s.quiet&&!this.scene&&!this.offer&&this.sayUntil<=now&&
       hasUpdate(s.macVersion)&&s.notified!==s.macVersion&&s.skip!==s.macVersion&&s.remindAfter<=now){
      s.notified=s.macVersion;this.dirty=true;
      this.ask('update','Mac 有新版本 v'+s.macVersion+'，点我看看。',16);return;
    }
    if(now<this.until)return;
    this.scene='';
    if(this.timed()){this.study();return}
    if(!s.quiet){
      if(s.remind&&now>=this.nextBreak){this.nextBreak=now+2700;this.play('tea');this.ask('rest','忙了好一阵，陪我歇会儿？',16);return}
      const stage=this.stage();
      if(stage>s.announced&&(stage===1||stage===3)){
        s.announced=stage;this.dirty=true;this.play(stage===1?'leaf':'offer');
        if(stage===3)this.ask('bloom','小花开了，点我收下吧。',12);else this.say('有两片小叶子了！');
        return;
      }
      if(now>=this.eventAt){this.surprise();return}
      if(now>=this.soloAt){
        this.soloAt=now+[105,39,16][s.pace]+Math.random()*[60,39,21][s.pace];
        this.play(pick(['think','doze','read','soft','calm','edge','paper','tidy','bashful','scratch','notes','glance','phew','mug','fingers','towel','ear','swayhead','droop','sigh','patbelly','proud','stretcharm',s.roam?'walk':'blink'],this.pose));return;
      }
    }
    this.idle();
  }
  frame(now,carried){
    const s=this.s;
    const lift=carried>=0&&!this.s.sleep;
    const id=lift?'lift':this.pose,clip=this.lib[id],len=clip.b-clip.a;
    let f=Math.max(0,(now-this.since)*24);
    if(lift)f=len?clip.b-Math.abs(Math.floor(carried*24)%(2*len)-len):clip.a;
    else if(this.held)f=clip.cue;
    else if(this.hold&&f>=clip.a){
      const span=this.hold*24;
      if(f<clip.a+span){
        const cycles=Math.max(1,Math.round(span/(2*Math.max(len,1))));
        const p=(f-clip.a)*cycles/span;
        f=clip.a+Math.round(len*(1-Math.abs(2*(p-Math.floor(p))-1)));
      }else f-=span;
    }
    const index=Math.max(0,Math.min(clip.count-1,Math.floor(f+1e-5)));
    let message=this.sayUntil>now?this.text:'';
    if(!message&&this.timed()&&this.s.showTime)message=(this.s.paused?'已暂停  ':this.s.mode==='work'?'专注  ':'休息  ')+clock(this.left());
    return {id,index,message,checkDue:s.autoUpdate&&(!s.lastCheck||s.lastCheck>now+300||now-s.lastCheck>=86400),direction:this.direction,zoom:this.s.zoom,pin:this.s.pin,fling:this.s.fling&&!this.timed()&&!this.s.sleep,dirty:this.dirty,page:this.page};
  }
  snapshot(){
    const s=this.s;
    const date=new Date(this.now*1000),first=new Date(s.first*1000);
    const days=1+Math.max(0,Math.round((Date.UTC(date.getFullYear(),date.getMonth(),date.getDate())-Date.UTC(first.getFullYear(),first.getMonth(),first.getDate()))/86400000));
    const rank=['刚认识','熟面孔','好朋友','老搭档','最好的家人'][[8,25,60,140].filter(n=>s.friends>=n).length];
    const status=s.sleep?'睡着了':this.away?'在等你回来':s.paused?'已暂停':s.mode==='work'?'陪你专注':s.mode==='break'?'一起休息':this.offer?'在等你回应':'悠闲自在';
    return {s,days,rank,status,gifts,currentVersion,updateState:this.updateState,upgrade:hasUpdate(s.macVersion),active:this.active()||null,left:this.left(),time:clock(this.timed()?this.left():s.duration*60),stage:this.stage()};
  }
  save(){this.dirty=false;this.s.last=this.now;return JSON.stringify(this.s)}
}
global.LuluLife=Life;
})(globalThis);
