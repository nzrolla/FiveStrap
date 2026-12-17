const el=id=>document.getElementById(id),post=op=>window.webkit.messageHandlers.five.postMessage({op});
let key='',time=0,total=0,playing=false,last=0,lines=[],track,expanded=false,consent=false,request=0;
const stamp=s=>Math.floor(s/60)+':'+String(Math.floor(s%60)).padStart(2,'0');
function display(a,b=''){
 if(el('line').textContent!==a)el('line').animate([{opacity:.3,transform:'translateY(6px)'},{opacity:1,transform:'translateY(0)'}],250);
 el('line').textContent=a;el('following').textContent=b;
}
async function lookup(){
 const id=++request;lines=[];el('permit').hidden=true;
 if(!expanded)return display('Spotify controls','Select ♫ for synced lyrics.');
 if(!consent){el('permit').hidden=false;return display('Use LRCLIB for this session?','Sends song, artist, album and length for lyrics.')}
 if(!track)return display('Waiting for Spotify');
 display('Finding lyrics…');
 try{
 const params=new URLSearchParams({track_name:track[0],artist_name:track[1],album_name:track[6],duration:Math.round(total)});
 const res=await fetch('https://lrclib.net/api/get?'+params);
 if(!res.ok)throw Error();
 const data=await res.json();if(id!==request)return;
 for(const row of (data.syncedLyrics||'').split('\n')){const m=row.match(/^\[(\d+):(\d+(?:\.\d+)?)\](.*)$/);if(m)lines.push([60*Number(m[1])+Number(m[2]),m[3]])}
 if(!lines.length)display('No synced lyrics available')
 }catch{if(id===request)display('Lyrics unavailable','Close and reopen ♫ to retry.')}
}
for(const name of ['toggle','prev','next','loop','hide'])el(name).onclick=()=>post(name);
el('lyrics').onclick=()=>{expanded=!expanded;el('lyrics').classList.toggle('on',expanded);lookup()};
el('permit').onclick=()=>{consent=true;lookup()};
function receive(msg){
 track=msg.song;el('title').textContent=track?track[0]:msg.title;el('artist').textContent=track?track[1]:msg.artist;
 time=track?Number(track[2])||0:0;total=track?Number(track[3])/1000||0:0;playing=track&&track[4]==='true';last=performance.now();
 el('toggle').textContent=playing?'Ⅱ':'▶︎';el('loop').classList.toggle('on',!!track&&track[5]==='true');
 const current=track?JSON.stringify([track[0],track[1],track[6]]):'';
 if(current!==key){key=current;lookup()}
}
const ctx=el('wave').getContext('2d');
setInterval(()=>{
 const p=Math.min(total,time+(playing?Math.min(1.5,(performance.now()-last)/1000):0));
 el('now').textContent=stamp(p);el('duration').textContent=total?stamp(total):'–:––';
 ctx.clearRect(0,0,540,48);
 for(let i=0;i<90;i++){const h=5+Math.abs(Math.sin(i*.13)*Math.cos(.048*i))*(16+18*Math.abs(Math.sin(i*1.6+p*2)));ctx.fillStyle=i<90*p/total?'#ff8c31':'#805037';ctx.fillRect(i*6,24-h/2,4,h)}
 if(expanded&&lines.length){let i=lines.length-1;while(i>=0&&lines[i][0]>p)i--;display(lines[i]?.[1]||'♪',lines[i+1]?.[1]||'')}
},120);
post('ready');
