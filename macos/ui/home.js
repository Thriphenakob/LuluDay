'use strict';
const el=id=>document.getElementById(id);
const esc=v=>String(v??'').replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
const send=(cmd,value='')=>window.webkit.messageHandlers.lulu.postMessage({cmd,value:String(value)});
const tabs=['专注','便签','陪伴','手帐','偏好'], kinds=['play','work','rest','story'];
let current,library,license='',page=0,group=0,key='',toastID;
const drafts={task:'',memo:'',nickname:null};
const button=(label,act,value='',cl='')=>'<button type="button" class="'+cl+'" data-act="'+act+'" data-value="'+esc(value)+'">'+label+'</button>';
const wide=(label,act,val='',primary=false)=>button(label,act,val,'wide'+(primary?' primary':''));
const row=(...buttons)=>'<div class="row">'+buttons.join('')+'</div>';
const heading=t=>'<h2>'+t+'</h2>';
const hint=t=>'<div class="hint">'+t+'</div>';
const choice=(cmd,labels,values,selected)=>'<div class="choice">'+labels.map((l,i)=>button(l,cmd,values[i],selected===values[i]?'selected':'')).join('')+'</div>';
const form=(id,value,tip,title='记下')=>'<form data-id="'+id+'"><input id="'+id+'" maxlength="'+(id==='nickname'?9:60)+'" placeholder="'+tip+'" aria-label="'+tip+'" value="'+esc(value)+'"><button type="submit">'+title+'</button></form>';
const tick=(title,prop,on)=>'<button data-act="toggle" data-value="'+prop+'" class="tog'+(on?' on':'')+'" role="switch" aria-checked="'+on+'">'+title+'<i></i></button>';
function focus({s,active}){
  const busy=s.mode!=='home';
  let html='<div class="timer"><div class="between"><b>'+(busy?(s.mode==='work'?'一起专注':'歇一会儿'):'下一轮')+'</b><span>今天 '+s.today+' 轮 · '+Math.floor(s.minutes)+' 分钟</span></div><div id="clock"></div>';
  if(busy)html+='<div class="meter"><i id="bar"></i></div>';
  html+='<div class="caption">'+(s.mode==='break'?'放松一下，喝口水。':active?esc(active.name):'你忙你的，我就在旁边。')+'</div></div>';
  if(busy){
    html+=row(button(s.paused?'继续':'暂停','pause','','primary'),button('结束计时','stop'));
    if(s.mode==='work')html+=wide('先歇 '+s.gap+' 分钟','rest');
    html+=hint('轻点噜噜看时间。到点会邀请你回来，便签由你来勾掉。');
    if(s.mode==='work'&&active)html+=wide('这件事做完了','done',active.id,true);
    return html;
  }
  return html+choice('duration',[5,15,25,45].map(t=>t+' 分'),[5,15,25,45],s.duration)+
    heading(active?'留空继续上张便签，或写下一件事':'这一轮，想做点什么？')+
    form('task',drafts.task,'写一件小事，也可以留空')+
    wide(active?'继续这件事':'开始专注','focus','',true)+
    (active?wide('这件事做完了','done',active.id):'')+
    heading('此刻的我')+row(button('卡住了','stuck'),button('有点累','tired'),button('想玩一会','page',2))+
    hint('每完成两轮专注，噜噜会折一只纸鹤，收进你们的手帐。');
}
function notes({s}){
  const list=s.notes.slice().sort((a,b)=>Number(a.done)-Number(b.done));
  return heading('记下手边的事 · '+list.filter(n=>!n.done).length+' 件待办')+
    form('memo',drafts.memo,'回车记下，稍后再继续')+
    list.map(n=>{
      const active=n.id===s.active&&!n.done;
      const buttons=n.done?row(button('恢复','done',n.id),button('删除','remove',n.id)):
        row(button(active?'已选中':'选中','select',n.id,active?'primary':''),button(n.due?'取消提醒':'10 分钟提醒','remind',n.id),button('做好了','done',n.id));
      return '<div class="note '+(active?'active':n.done?'done':'')+'"><b>'+esc(n.name)+'</b>'+buttons+
        (n.due?hint('约 '+new Date(n.due*1000).toLocaleTimeString('zh-CN',{hour:'2-digit',minute:'2-digit'})+' 提醒一次'):'')+'</div>';
    }).join('')+hint('便签只存本机。计时或安静模式下，提醒会顺延。');
}
function actions({s,stage}){
  if(s.sleep||s.mode!=='home')return hint(s.sleep?'噜噜睡着了。':'正在计时。想换个玩法，可以先结束这一轮。')+wide(s.sleep?'叫醒噜噜':'结束计时',s.sleep?'wake':'stop','',true);
  const grid=Object.values(library).filter(c=>c.kind===kinds[group]).map(c=>button('<img alt="" src="thumbs/'+c.id+'.png">'+esc(c.label),'play',c.id)).join('');
  return choice('group',['找你玩','一起忙','歇一歇','小剧场'],[0,1,2,3],group)+
    '<div class="actions">'+grid+'</div>'+
    row(button('分点零食','feed'),button(stage===-1?'种花':stage===3?'收花':'看看小芽','plant'),button('睡觉','sleep'))+
    wide('今天玩什么？让噜噜来选','random','',true)+hint('看见气泡邀请时点一下噜噜。想抱抱，就按住一会儿再松手。');
}
function diary({s,gifts}){
  const collection=s.pocket.map((n,i)=>n?gifts[i]+' × '+n:'').filter(Boolean);
  if(s.cranes)collection.unshift('纸鹤 × '+s.cranes);
  return heading('我们的今天 · 累计 '+s.all+' 轮专注')+
    '<div class="stats"><div><b>'+Math.floor(s.minutes)+' 分</b>今天专注</div><div><b>'+s.done+' 件</b>完成便签</div><div><b>'+(s.pocket.reduce((a,b)=>a+b,0)+s.cranes)+' 件</b>共同收藏</div></div>'+
    (collection.length?hint(collection.join('　')):'')+
    (s.mode==='home'&&!s.sleep?wide('去找一件小东西','find'):'')+
    heading('一起走过的日子')+s.diary.map(l=>'<div class="diary"><small>'+esc(l.slice(0,12))+'</small>'+esc(l.slice(12).trim())+'</div>').join('');
}
function prefs({s}){
  return wide(current.upgrade?'检查更新 · 有新版本':'检查更新 · Mac v'+current.currentVersion,'page',6,current.upgrade)+heading('希望噜噜怎么叫你？')+form('nickname',drafts.nickname??s.nick,'留空就好','保存')+
    heading('休息时长')+choice('gap',['3 分','5 分','10 分'],[3,5,10],s.gap)+
    heading('大小')+choice('zoom',['小巧','标准','大只'],[0,1,2],s.zoom)+
    heading('主动邀请')+choice('pace',['偶尔','平常','活泼'],[0,1,2],s.pace)+'<div style="height:8px"></div>'+
    [['安静模式 · 不主动打扰','quiet'],['计时期间在头顶显示时间','showTime'],['离开时打盹，回来时迎接','welcome'],['桌前 45 分钟后邀我歇一歇','remind'],['允许自己散步','roam'],['快速甩动时抛起','fling'],['保持在其他窗口上方','pin']].map(([l,k])=>tick(l,k,s[k])).join('')+
    wide('回到主屏右下角','reset')+hint('离席判断只用系统空闲时长。昵称与便签保存在本机。')+
    '<details><summary>关于噜噜陪你 · 代码与素材许可</summary><p>水豚噜噜非官方同人桌宠。MIT 许可仅适用于程序代码，角色和动画不在授权范围内。</p><pre>'+esc(license)+'</pre></details>';
}
function updates({s,currentVersion,updateState,upgrade}){
  const version=esc(s.macVersion||'');
  const status=updateState==='checking'?'正在连接 GitHub…':
    updateState==='failed'?'暂时没连上 GitHub，请稍后再试。':
    upgrade?'有新版本 v'+version+' 可用。':s.lastSuccess?'上次检查时已是最新版本。':'还没有检查过。';
  return '<div class="timer"><b>Mac 版 · v'+esc(currentVersion)+'</b><div class="checkState">'+status+'</div>'+
    (s.lastSuccess?'<small>上次成功检查　'+new Date(s.lastSuccess*1000).toLocaleString('zh-CN')+'</small>':'')+'</div>'+
    row(button('立即检查','checkNow','',upgrade?'':'primary'),button(upgrade?'去 GitHub 下载':'查看当前发行页','openVersion','',upgrade?'primary':''))+
    (upgrade?row(button('明天提醒','later'),button('跳过此版本','skipVersion'))+
    hint(s.skip===s.macVersion?'已跳过此版本。仍可手动下载。':s.remindAfter>Date.now()/1000?'明天再提醒你。':''):'')+
    tick('自动检查 Mac 正式版本','autoUpdate',s.autoUpdate)+
    hint('开启后，默认每 24 小时向 GitHub 查询一次 Mac 正式版。不会上传便签或手帐，也不会自动下载安装。')+
    heading('更新时保留原来的进度')+hint('下载 M 系列压缩包，先在旧版选「保存并退出」，再解压并替换「应用程序」里的 LuluDay.app。')+
    wide('返回偏好','page',4);
}
function toast(s){el('toast').textContent=s;clearTimeout(toastID);toastID=setTimeout(()=>el('toast').textContent='',1800)}
function render(force=false){
  if(!current)return;
  const v=current,s=v.s;
  const stateKey=page===5?"handbook":JSON.stringify([page,group,s.autoUpdate,v.updateState,s.macVersion,s.lastSuccess,s.skip,s.remindAfter,v.stage,s.mode,s.paused,s.sleep,s.day,s.today,s.done,s.duration,s.active,s.notes,s.cranes,s.plant,s.zoom,s.quiet,s.nick,s.gap,s.pace,s.pin,s.remind,s.showTime,s.welcome,s.roam,s.fling,s.diary.length,s.diary[0]]);
  if(key!==stateKey||force){
    Handbook.stop();document.body.classList.toggle('manual',page===5);
    const old=el('body').scrollTop,focusID=document.activeElement.id,cur=document.activeElement.selectionStart;
    el('nav').innerHTML=tabs.map((s,i)=>button(s,'page',i,i===page||i===4&&page===6?'selected':'')).join('');
    const body=el('body');
    body.innerHTML=[focus,notes,actions,diary,prefs,Handbook.html,updates][page](v);
    if(page===5)Handbook.start();
    const tiles=body.querySelectorAll('.actions button').length;
    body.className=tiles?'play':page===5?'manualPage':page===6?'updates':'';
    body.style.setProperty('--rows',String(Math.ceil(tiles/4)));
    el('body').scrollTop=force?0:old;
    if(!force&&focusID&&el(focusID)&&el(focusID).tagName==='INPUT'){el(focusID).focus();el(focusID).setSelectionRange(cur,cur)}
    key=stateKey;
  }
  el('status').textContent=v.status+(s.mode!=='home'?'   '+v.time:'');
  el('bond').textContent='相伴第 '+v.days+' 天   ·   '+v.rank;
  const src='thumbs/'+(s.sleep?'sleep':s.mode==='work'?'desk':s.mode==='break'?'drink':page===1?'paper':page===3?'offer':'wave')+'.png';
  if(el('face').getAttribute('src')!==src)el('face').src=src;
  if(el('clock'))el('clock').textContent=v.time;
  if(el('bar'))el('bar').style.width=(100*Math.max(0,1-v.left/Math.max(s.length,1)))+'%';
}
window.receive=(model,next=-1,clips=null,notice='')=>{
  if(clips)library=clips;if(notice)license=notice;
  if(next>=0&&next<=6)page=next;
  current=model;render(next>=0);
};
document.addEventListener('input',e=>{if(e.target.tagName==='INPUT')drafts[e.target.id]=e.target.value});
document.addEventListener('submit',e=>{
  e.preventDefault();const id=e.target.dataset.id;
  const value=el(id).value.trim();
  if(id==='nickname'){drafts.nickname=null;send('nick',value);toast('记住啦。');return}
  if(!value){toast('写一件想做的小事吧。');return}
  el(id).value=drafts[id]='';page=1;send('add',value);toast('记好啦。');
});
document.addEventListener('click',e=>{
  const b=e.target.closest('button[data-act]');if(!b)return;
  const {act,value}=b.dataset;
  if(act==='manual'){Handbook.handle(value);return}
  if(act==='page'){if(+value===5)Handbook.origin=page;page=Number(value);el('toast').textContent='';render(true);return}
  if(act==='group'){group=Number(value);render(true);return}
  if(act==='checkNow'&&current.updateState==='checking'){toast('正在检查，请稍候。');return}
  if(act==='checkNow'&&Date.now()/1000-current.s.lastCheck<15){toast('刚检查过，稍后再试。');return}
  if(act==='select'&&current.s.mode!=='home'){toast('先结束正在进行的计时。');return}
  if(act==='focus'){const text=el('task').value;drafts.task='';send('focus',text);return}
  send(act,value);
});
document.addEventListener('keydown',e=>{if(e.key==='Escape')send('close')});
send('ready');
