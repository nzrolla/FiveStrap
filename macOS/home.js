'use strict';
const $=id=>document.getElementById(id),post=(op,fields={})=>window.webkit.messageHandlers.five.postMessage({op,...fields});
let old={},custom={},picking=false;
const tell=s=>$('state').textContent=s;
let currentTab=0;
function tab(i){
 if(currentTab===i)return;
 document.querySelector('main').style.setProperty('--slide',i>currentTab?'46px':'-46px');
 document.querySelector('nav').style.setProperty('--tab',String(i));
 currentTab=i;
 document.querySelectorAll('section').forEach((s,k)=>s.hidden=i!==k);
 document.querySelectorAll('nav button').forEach((s,k)=>s.classList.toggle('on',i===k));
 document.querySelector('main').scrollTop=0;
}
document.querySelectorAll('nav button').forEach((b,i)=>b.onclick=()=>tab(i));
$('choose').onclick=()=>tab(2);
for(const n of [30,60,120,144,165,240]){
 const b=document.createElement('button');b.textContent=n;b.onclick=()=>{ $('fps').value=n;sync() };$('caps').append(b)
}
const options=FS.groups.map(([name])=>{
 const label=document.createElement('label'),el=document.createElement('input');el.type='checkbox';el.onchange=sync;label.append(el,name);$('options').append(label);return el
});
function values(){return {compat:$('compat').checked,fps:Number($('fps').value),low:$('low').checked,options:options.flatMap((el,i)=>el.checked?[i]:[]),custom:JSON.stringify(custom),music:$('music').checked,full:$('full').disabled?null:$('full').checked}}
function active(){return Object.assign({},...values().options.map(i=>FS.groups[i][1]),custom)}
function sync(){
 const p=values();$('fps').style.width=(Math.max(1,$('fps').value.length)*.65+.31)+'em';
 $('scale').value=FS.capPosition(p.fps);$('scale').setAttribute('aria-valuetext',p.fps+' FPS');[...$('caps').children].forEach(el=>el.classList.toggle('on',Number(el.textContent)===p.fps));
 const size=Object.keys(active()).length;
 $('quality').textContent=Object.keys(custom).length?'Custom graphics':p.options.length===8?'Lowest graphics':size?'Custom graphics':'Standard graphics';
 $('summary').textContent=size+' flags selected'+(p.low?'   /   Level 1 once':'');
 $('custom').textContent='Custom FastFlags'+(Object.keys(custom).length?' ('+Object.keys(custom).length+')':'');
}
$('fps').oninput=()=>{$('fps').value=$('fps').value.replace(/\D/g,'');sync()};
$('scale').onkeydown=e=>{
 const delta={ArrowRight:1,ArrowUp:1,ArrowLeft:-1,ArrowDown:-1,PageUp:100,PageDown:-100}[e.key];
 if(!delta)return;
 e.preventDefault();
 $('fps').value=Math.min(5000,Math.max(1,Number($('fps').value)+delta));sync();
};
$('scale').oninput=()=>{$('fps').value=FS.capAt($('scale').value);sync()};
$('low').onchange=sync;
function preset(n){
 options.forEach((el,i)=>el.checked=n===2||(n===1&&[1,2,3].includes(i)));$('low').checked=n===2;if(!n)custom={};sync();
 tell(n===2?'Level 1 applies once. Your in-game slider stays adjustable.':'Apply or launch to save your changes.');
}
document.querySelectorAll('.lowest').forEach(b=>b.onclick=()=>preset(2));$('balanced').onclick=()=>preset(1);$('clear').onclick=()=>preset(0);
function validate(){
 try{const {accepted,skipped}=FS.parse($('json').value);$('report').textContent=Object.keys(accepted).length+' accepted'+(skipped.length?' · Skipped '+skipped.join(', '):'');$('accept').disabled=!!skipped.length&&!Object.keys(accepted).length}
 catch(e){$('report').textContent=e.message;$('accept').disabled=true}
}
function edit(read){
 $('heading').textContent=read?'Selected flags':'Custom FastFlags';
 $('description').textContent=read?'These values will be merged with your preferences.':'Paste a JSON object. Custom values win. Unsupported flags and the quality lock are skipped.';
 $('json').readOnly=read;$('json').value=JSON.stringify(read?active():custom,null,2);$('modal').hidden=false;$('accept').hidden=read;
 $('json').focus();$('json').select();validate()
}
$('json').oninput=validate;$('custom').onclick=()=>edit(false);$('preview').onclick=()=>edit(true);
$('accept').onclick=()=>{custom=FS.parse($('json').value).accepted;sync();$('modal').hidden=true;tell('Apply or launch to save your flags.')};
$('cancel').onclick=()=> $('modal').hidden=true;
document.onkeydown=e=>{if(e.key==='Escape')$('modal').hidden=true};
$('autoUpdate').onchange=()=>post('autoUpdate',{on:$('autoUpdate').checked});
$('checkUpdate').onclick=()=>post('checkUpdate');
$('browser').onchange=()=>post('browser',{on:$('browser').checked});
$('meter').onchange=()=>post('meter',{on:$('meter').checked});
$('resetMeter').onclick=()=>post('resetMeter');
$('showMeter').onclick=()=>post('showMeter');
let installed='',live='checking';
function displayVersion(){
 $('check').textContent=FS.comparePlayer(installed,live);
 $('path').textContent=$('check').textContent;
}
$('inspect').onclick=()=>post('inspect');
$('testCap').onclick=()=>{$('fps').value='30';sync();tell('30 FPS selected. Quit Roblox, then click Launch Roblox. Use Shift + F5 in a game.')};
$('discord').onchange=()=>post('discord',{on:$('discord').checked});
$('autoPlayer').onchange=()=>post('autoPlayer',{on:$('autoPlayer').checked});
function receive(msg){
 if(typeof msg.discord==='boolean'){$('discord').checked=msg.discord;$('discordState').textContent=msg.discordStatus;return}
 if(typeof msg.autoPlayer==='boolean'){$('autoPlayer').checked=msg.autoPlayer;return}
 if(msg.fresh){
  const data=msg.fresh;
  if((data.profile||'')!==(old.profile||'')){post('load');tell('Profile changed. Review and retry.');return}
  try{
   const p=values();
   if(p.full!==null&&old.xml&&FS.field(old.xml,'Fullscreen')===String(p.full))p.full=null;
   post('save',{data:FS.apply(data,p),beforeProfile:data.profile||'',beforeXML:data.xml,beforeFlags:data.flags||'',launch:msg.launch});
  }catch(e){tell(e.message)}
  return;
 }
 if(msg.disk){
  try{$('diskState').textContent=FS.inspect(msg.disk)+' · '+msg.display}catch(e){$('diskState').textContent=e.message}
  $('launchState').textContent=msg.launchState||'File values cannot confirm the in-game frame rate. Compare with Shift + F5.';
  return;
 }
 if(typeof msg.live==='string'){live=msg.live;displayVersion();return}
 if(typeof msg.meter==='boolean'){
  $('meter').checked=msg.meter;$('meterStatus').textContent=msg.meterStatus;
  $('showMeter').hidden=!msg.meterHidden;$('resetMeter').disabled=!msg.meter;
  return;
 }
 if(typeof msg.browser==='boolean'){$('browser').checked=msg.browser;return}
 if(msg.updates){$('autoUpdate').checked=msg.auto;$('updateState').textContent=msg.updates;return}
 if(msg.status)tell(msg.status);
 if(!msg.load)return;
 old=msg.load;
 try{
 const profile=FS.obj(old.profile||'{}');
 custom=FS.parse(JSON.stringify(profile.custom||{})).accepted;
 $('build').textContent=msg.version||'Select Roblox.app';$('path').title=msg.player||'Choose the installed Player in Settings';installed=msg.version||'';displayVersion();
 $('version').textContent=msg.player?msg.version+'   /   '+msg.player:'Roblox Player missing. Choose Roblox.app or get Roblox.';
 $('go').disabled=!msg.player;$('restore').disabled=!msg.undo;
 $('music').checked=!!profile.music;post('music',{on:$('music').checked});
 options.forEach((el,i)=>el.checked=(profile.options||[]).includes(i));$('low').checked=false;
 $('full').disabled=true;
 if(old.xml){
 $('fps').value=FS.fpsTarget(old,profile);
 $('compat').checked=!!profile.compat;
 try{$('full').checked=FS.field(old.xml,'Fullscreen')==='true';$('full').disabled=false}catch{}
 }
 sync();tell(old.xml?'Ready. Quit Roblox before applying changes.':'Launch Roblox once, quit it, then refresh in Settings.');
 }catch(e){tell(e.message)}finally{post('loaded')}
}
function save(launch){
 if(Number($('fps').value)>240)tell('Above 240 FPS is experimental on Mac.');
 if(launch&&!old.xml){post('first');return}
 post('fresh',{launch});
}
$('save').onclick=()=>save(false);$('go').onclick=()=>save(true);
$('music').onchange=()=>{post('music',{on:$('music').checked});tell('Apply to remember this on the next launch. Spotify may ask for Automation access.')};
$('show').onclick=()=>{$('music').checked=true;post('music',{on:true});post('show');tell('Switch to Roblox to see the player.')};
for(const name of ['browse','download','folder','refresh'])$(name).onclick=()=>post(name==='refresh'?'load':name);
$('restore').onclick=()=>{
 if(!picking){picking=true;$('restore').textContent='Confirm restore';tell('Restore the last backup? Later changes will be lost.');setTimeout(()=>{picking=false;$('restore').textContent='Restore last backup'},5000)}
 else{picking=false;$('restore').textContent='Restore last backup';post('undo')}
};
$('live').onclick=()=>post('checkPlayer');
post('load');
