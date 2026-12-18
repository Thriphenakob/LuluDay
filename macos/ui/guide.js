'use strict';
// The tutorial owns only a canvas and a clock. No simulated event reaches the real pet.
const Handbook=(()=>{
  const categories=['亲近噜噜','点播陪伴','日常小屋'];
  const lessons=[
    ['轻点','跟噜噜打个招呼','soft','等它空闲，找到头顶|轻轻点一下就松开|看看它这次怎么回应','点头和点身体会有不同反应。看到气泡邀请时，点击会先回应邀请。','回桌面试试','close'],
    ['抱抱','让我靠一会儿','arms','把指针移到身体中间|原地按住约一秒，不要拖动|松手，给它一个抱抱','按住身体时尽量别挪鼠标。拖得太远，噜噜会以为你想帮它搬家。','去抱抱','close'],
    ['移动','换个地方陪你','lift','把指针移到噜噜身上|按住左键，带到喜欢的位置|停稳后松手，放好啦','触控板也能按住拖动。断开副屏后找不到它，可以点菜单栏头像，选「回到主屏右下角」。','去移动','close'],
    ['轻抛','轻轻抛起来','jump','在偏好打开「快速甩动时抛起」|按住身体，往斜上方加速拖|趁还在移动时松开','抛起开关默认关闭。想平稳放下，先停住再松手。计时和睡觉时不会抛起。','打开偏好','page',4],
    ['找动作','今天想看哪一招？','card','右键打开小屋，点「陪伴」|选择「小剧场」，上下滚动|点「一封小信」，等它递给你','按住 Control 再点击也能打开小屋。四组动作都能单独滚动，点缩略图就能播放。','去选动作','page',2],
    ['躲猫猫','在门后找到你啦','peek','点「陪伴 → 小剧场 → 躲猫猫」|等它躲好，冒出邀请气泡|点一下噜噜，回应它','没赶上也没关系，它会自己收好小门。空闲时可以再点播一次。','去躲猫猫','play','peek'],
    ['零食','分一点小零食','melon','打开「陪伴」|点动作列表下面的「分点零食」|这一次会抽到什么呢？','点一次随机分享一份零食。刚吃过需要等一会儿。想指定西瓜，可以点播「歇一歇 → 分西瓜」。','去分零食','page',2],
    ['种花','种下一颗小种子','leaf','打开「陪伴」，点「种花」|约一分钟后，会冒出小芽|约六分钟后，点「收花」','已经种下时可以点「看看小芽」。收下的花会记在手帐里。这里是加快的演示。','去看花盆','page',2],
    ['专注','先陪你专注五分钟','desk','打开「专注」，选 5 分钟|写下一件小事，或留空|点「开始专注」，一起开工','计时期间点噜噜可以看剩余时间。到点后它会邀请你休息，便签由你自己勾掉。','打开专注','page',0],
    ['便签','别忘了手边的小事','paper','打开「便签」|输入一件事，按回车保存|需要时点「10 分钟提醒」','提醒只来一次。专注、休息、安静或睡觉时会顺延。便签保存在自己的 Mac 上。','打开便签','page',1],
    ['休息','让噜噜打个盹','pillow','在「陪伴」选择「睡觉」|让它趴着休息一会儿|轻点噜噜就能叫醒它','Mac 版也可以在小屋点「叫醒噜噜」。离席打盹和安静模式都能在偏好里设置。','去陪伴','page',2],
    ['更新','看看有没有新版本','wave','打开「偏好 → 检查更新」|点「立即检查」|有新版本时，去 GitHub 下载','先在旧版选「保存并退出」，再解压并替换应用程序中的 LuluDay.app。正式版会沿用本机存档。','查看更新','page',6]
  ];
  const chips={3:['偏好','抛起　开'],4:['陪伴','小剧场','一封小信'],5:['躲猫猫','找到我了吗？'],6:['陪伴','分点零食'],7:['种花','看看小芽','收花'],8:['5 分钟','写下一件事','开始专注'],9:['便签','整理照片  ↵','10 分钟提醒'],10:['睡觉'],11:['检查更新','立即检查','GitHub 发行页']};
  let id=0,raf=0,ms=0,prev=0,playing=true,generation=0,images={},lastDraw=-1;
  const duration=6000;
  const api={origin:0,html,start,stop,handle};
  const ease=x=>{x=Math.max(0,Math.min(1,x));return x*x*(3-2*x)};
  const mix=(a,b,x)=>a+(b-a)*ease(x);
  const tab=(n,k,chosen)=>button(n,'manual',k,chosen?'selected':'');
  function html(){
    const g=Math.floor(id/4),item=lessons[id],busy=current.s.sleep||current.s.mode!=='home';
    return '<div class="bookbar">'+button('‹ 返回','page',api.origin)+'<b>相处手册</b>'+button('×','close')+'</div>'+
      '<div class="choice">'+categories.map((name,i)=>tab(name,i*4,i===g)).join('')+'</div>'+
      '<div class="choice topics">'+lessons.slice(g*4,g*4+4).map((q,i)=>tab(q[0],g*4+i,id===g*4+i)).join('')+'</div>'+
      '<div class="between"><b>'+item[1]+'</b><small>'+String(id+1).padStart(2,'0')+'　/　12</small></div>'+
      '<div class="bookstage"><canvas id="demo" width="692" height="400" aria-label="'+item[1]+'动画"></canvas><div id="bookcue"><b>1</b><span></span></div></div>'+
      '<div class="controls">'+button('Ⅱ  暂停','manual','pause')+'<div class="meter"><i id="elapsed"></i></div>'+button('↻  重播','manual','restart')+'</div>'+
      hint(item[4])+row(button('‹ 上一招','manual','prev'),busy&&item[6]==='play'?button('去陪伴','page',2,'primary'):button(item[5],item[6],item[7]??'','primary'),button('下一招 ›','manual','next'));
  }
  function stop(){
    generation++;cancelAnimationFrame(raf);raf=0;prev=0;images={};window.guideReady=false;
  }
  function start(){
    stop();playing=true;ms=0;lastDraw=-1;
    const token=generation;
    const names=new Set(['blink',lessons[id][2]]);
    if(id===2||id===3)names.add('lift');
    if(id===5||id===10)names.add('wave');
    if(id===7)names.add('offer');
    Promise.all([...names].map(k=>new Promise((resolve,reject)=>{
      const pic=images[k]=new Image();pic.onload=resolve;pic.onerror=reject;pic.src='guide/'+k+'.png';
    }))).then(()=>{
      if(token!==generation||!el('demo'))return;
      draw();window.guideReady=true;run();
    }).catch(()=>{if(token===generation)el('bookcue').textContent='画面加载失败。请重新打开手册。'});
  }
  function run(){
    cancelAnimationFrame(raf);prev=0;
    if(playing&&window.guideReady&&!document.hidden)raf=requestAnimationFrame(tickFrame);
  }
  function tickFrame(t){
    if(!playing||!el('demo'))return;
    if(prev)ms=(ms+Math.min(100,t-prev))%duration;
    prev=t;
    if(Math.floor(ms*24/1000)!==lastDraw)draw();
    raf=requestAnimationFrame(tickFrame);
  }
  document.addEventListener('visibilitychange',()=>{if(el('demo'))run()});
  function handle(k){
    if(k==='pause'||k==='restart'){
       if(k==='pause')playing=!playing;
       else{playing=true;ms=0;if(window.guideReady)draw()}
       el('body').querySelector('[data-value="pause"]').textContent=playing?'Ⅱ  暂停':'▶  继续';
       run();return;
    }
    id=k==='prev'?(id+11)%12:k==='next'?(id+1)%12:Number(k);
    render(true);
  }
  function draw(){
    const t=ms/1000,slot=t<1.65?0:t<3.55?1:2;
    const item=lessons[id],canvas=el('demo'),g=canvas.getContext('2d');
    lastDraw=Math.floor(ms*24/1000);
    canvas.dataset.frame=String(lastDraw);
    el('bookcue').firstElementChild.textContent=String(slot+1);
    el('bookcue').lastElementChild.textContent=item[3].split('|')[slot];
    el('elapsed').style.width=(ms/duration*100)+'%';
    g.setTransform(2,0,0,2,0,0);g.clearRect(0,0,346,200);
    function circle(x,y,r,c,h=r){g.fillStyle=c;g.beginPath();g.ellipse(x,y,r,h,0,0,Math.PI*2);g.fill()}
    function pill(x,y,w,h,c,label,ink){
      g.fillStyle=c;g.beginPath();const r=10;
      g.moveTo(x+r,y);g.arcTo(x+w,y,x+w,y+h,r);g.arcTo(x+w,y+h,x,y+h,r);g.arcTo(x,y+h,x,y,r);g.arcTo(x,y,x+w,y,r);g.fill();
      g.font='600 12px -apple-system, "PingFang SC","Microsoft YaHei",sans-serif';g.textAlign='center';g.textBaseline='middle';g.fillStyle=ink;g.fillText(label,x+w/2,y+h/2+.5);
    }
    const sky=g.createLinearGradient(0,0,0,180);sky.addColorStop(0,id===10?'#abb6d1':'#d8eee4');sky.addColorStop(1,'#fff3d4');
    g.fillStyle=sky;g.fillRect(0,0,346,200);circle(294,39,17,'#fff0ae');
    for(const [x,y] of [[45,60],[260,48]]){circle(x,y,20,'#fffdf4',4);circle(x,y-4,10,'#fffdf4',6)}
    circle(48,166,135,'#bad9ba',34);circle(289,166,120,'#c4dfbc',42);
    g.fillStyle='#f6e0ba';g.fillRect(0,157,346,43);
    for(const x of [18,326]){circle(x-5,152,6,'#83b394',4);circle(x+4,151,6,'#83b394',4);circle(x,145,3,'#e7a74e')}
    let clip=item[2],begin=1.65,x=id<2?163:id<4?82:98,y=185,w=151;
    let px=258,py=98,press=false,verb='点选';
    const chip=chips[id]?.[slot];
    if(id===0||id===1){
      const end=id===0?1.85:2.78;
      begin=end;press=t>=1.63&&t<end;
      px=mix(265,x,(t-.38)/1.18)+88*ease((t-end)/.56);
      py=mix(88,id===0?75:126,(t-.38)/1.18)-28*ease((t-end)/.65);
      verb=t<1.63?'对准':press?(id===0?'轻点':'按住'):'松开';
    }else if(id===2||id===3){
      w=id===3?107:144;
      const f=ease((t-1.65)/1.88);
      press=t>=1.65&&t<3.55;
      x+=f*(id===2?168:77);y-=id===2?30*Math.sin(Math.PI*f):f*30;
      px=mix(212,x,(t-.35)/1.13)+ease((t-3.55)/.5)*58;
      py=mix(62,y-w*.36,(t-.35)/1.13)-ease((t-3.55)/.6)*42;
      if(id===3){
        const u=Math.min(1,Math.max(0,(t-3.55)/.68));
        x+=u*100;y+=30*u-4*30*u*(1-u);
      }
      if(!press&&t>=3.55){clip=id===2?'blink':'jump';begin=id===2?3.55:4.23}
      if(id===3&&t>=3.55&&t<4.23){clip='lift';begin=1.65}
      if(press)clip='lift';
      verb=t<1.65?'对准':press?'按住':'松开';
    }else{
      if(chip)pill(188,88,135,35,slot===2?'#dbecd4':'#fffcf2',chip,'#365d4a');
      const u=(t-[0,1.65,3.55][slot]);
      press=!!chip&&u>.63&&u<.91;px=254+42*(1-ease(u/.6));py=105-36*(1-ease(u/.6));
      if(id===4||id===8)begin=3.5;
      if(id===5){begin=.35;if(t>3.75){clip='wave';begin=3.75}}
      if(id===7&&slot===2){clip='offer';begin=3.55}
      if(id===9)begin=1;
      if(id===10){begin=.65;if(t>4.4){clip='wave';begin=4.4}}
      if(!chip){
        const tap=id===5||id===10;
        px=tap?mix(238,101,ease((t-3.55)/.54)-ease((t-4.55)/.65)):251;
        py=tap?112:75;press=tap&&t>4.12&&t<4.4;verb=tap?'轻点':'看一看';
      }
      if(id===5&&slot===1){verb='等气泡';press=false;py=133}
    }
    if(t<begin){clip='blink';begin=0}
    const index=Math.max(0,Math.min(library[clip].count-1,Math.floor((t-begin)*24)));
    circle(x,174,37,'#d9be91',5);
    g.globalAlpha=Math.min(1,(6-t)*6);
    g.drawImage(images[clip],(index%10)*132,Math.floor(index/10)*143,132,143,x-w/2,y-w*208/192,w,w*208/192);
    g.globalAlpha=1;
    pill(12,12,65,25,press?'#ac5b20':'#33664e',verb,'#ffffff');
    if(press){circle(px,py,12,'#f9a438');circle(px,py,10,'#fff5c7')}
    g.translate(px,py);g.beginPath();g.moveTo(0,0);for(const p of [[1,19],[6,14],[10,22],[14,20],[10,12],[17,12]])g.lineTo(...p);
    g.closePath();g.lineJoin='round';g.lineWidth=2.8;g.strokeStyle='#fffdf3';g.stroke();
    g.fillStyle=press?'#bd651b':'#254f40';g.fill();
  }
  return api;
})();
