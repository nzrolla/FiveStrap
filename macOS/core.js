const FS=(()=>{
const keys=new Set(['DFIntCSGLevelOfDetailSwitchingDistance','DFIntCSGLevelOfDetailSwitchingDistanceL12','DFIntCSGLevelOfDetailSwitchingDistanceL23','DFIntCSGLevelOfDetailSwitchingDistanceL34','DFFlagTextureQualityOverrideEnabled','DFIntTextureQualityOverride','FIntDebugForceMSAASamples','DFFlagDisableDPIScale','FFlagDebugSkyGray','DFFlagDebugPauseVoxelizer','FIntFRMMaxGrassDistance','FIntFRMMinGrassDistance','FIntGrassMovementReducedMotionFactor']);
const groups=[
['Lowest textures',{DFFlagTextureQualityOverrideEnabled:true,DFIntTextureQualityOverride:0}],
['Reduce anti-aliasing',{FIntDebugForceMSAASamples:1}],
['Remove grass',{FIntFRMMaxGrassDistance:0,FIntFRMMinGrassDistance:0}],
['Reduce grass motion',{FIntGrassMovementReducedMotionFactor:0}],
['Simplify distant geometry',Object.fromEntries([...keys].filter(k=>k.startsWith('DFIntCSG')).map(k=>[k,0]))],
['Plain grey sky',{FFlagDebugSkyGray:true}],['Pause voxel lighting',{DFFlagDebugPauseVoxelizer:true}],['Allow DPI scaling',{DFFlagDisableDPIScale:false}]];
function obj(s){const d=JSON.parse(s);if(!d||Array.isArray(d)||typeof d!=='object')throw Error('Expected a JSON object.');return d}
function parse(s){
 const accepted={},skipped=[];
 for(let [k,v] of Object.entries(obj(s))){
 if(!keys.has(k)){skipped.push(k);continue}
 if(k.includes('Flag')){
 if(!/^(true|false)$/i.test(String(v))||!['string','boolean'].includes(typeof v))throw Error(k+' requires true or false.');
 v=String(v).toLowerCase()==='true'
 }else{
 if(!/^-?\d+$/.test(String(v))||!['number','string'].includes(typeof v)||Number(v)<-2147483648||Number(v)>2147483647)throw Error(k+' requires a 32-bit integer.');
 v=Number(v)
 }
 accepted[k]=v
 }
 return {accepted,skipped}
}
function field(xml,name,val){
 if(!['FramerateCap','Fullscreen','SavedQualityLevel'].includes(name))throw Error('Unknown preference.');
 const re=new RegExp('<!--[\\s\\S]*?-->|(<(int|int64|token|bool|float|double)\\b(?=[^>]*\\sname\\s*=\\s*["\\x27]'+name+'["\\x27])[^>]*>)([^<]*)(</\\2\\s*>)', 'g');
 const hits=[...xml.matchAll(re)].filter(m=>m[1]);
 if(!hits.length){
  if(val===undefined&&name==='FramerateCap')return '0';
  if(val!==undefined&&name!=='Fullscreen'){
   const props=[...xml.matchAll(/<Properties\b[^>]*>/g)];
   const target=props.length===1?props[0]:props.find(m=>/<Item\b[^>]*class=["']UserGameSettings["'][^>]*>\s*$/.test(xml.slice(0,m.index)));
   if(target){
    const pos=target.index+target[0].length,tag=name==='FramerateCap'?'int':'token';
    return xml.slice(0,pos)+'\n\t<'+tag+' name="'+name+'">'+val+'</'+tag+'>'+xml.slice(pos);
   }
  }
 }
 if(hits.length!==1)throw Error('Player preference unavailable: '+name);
 const [match,open,tag,content,close]=hits[0];
 if(val===undefined)return content.trim();
 const pos=hits[0].index;
 return xml.slice(0,pos)+open+val+close+xml.slice(pos+match.length);
}
function fpsTarget(old,profile){
 const current=Number(field(old.xml,'FramerateCap'));
 const saved=profile.fps;
 return [saved,current].find(n=>Number.isInteger(n)&&n>0&&n<=5000)||60;
}
function flagText(value){
 return typeof value==='boolean'?(value?'True':'False'):String(value);
}
// Rebuild only owned overrides from the saved UI choices, against the latest Player files.
function replay(old){
 const profile=obj(old.profile||'{}');
 const fps=fpsTarget(old,profile);
 const data=apply(old,{fps,full:null,low:false,compat:!!profile.compat,
  options:profile.options||[],custom:JSON.stringify(profile.custom||{}),music:!!profile.music});
 if(!profile.fps){data.xml=old.xml;const updated=obj(data.profile);delete updated.fps;data.profile=JSON.stringify(updated)}
 return data;
}
function inspect(old){
 const profile=obj(old.profile||'{}'),entries=Object.entries(profile.original||{});
 const flags=obj(old.flags||'{}');
 const matched=entries.filter(([k,v])=>keys.has(k)&&Object.prototype.hasOwnProperty.call(flags,k)&&String(flags[k]).toLowerCase()===String(v.applied).toLowerCase()).length;
 const target=Number(profile.fps)||0,current=Number(field(old.xml||'','FramerateCap'))||0;
 const cap=current>0?String(current):'default';
 return 'Target '+(target||'unset')+' · Player file '+cap+
  (target&&current!==target?' (differs)':'')+' · Preferences '+matched+'/'+entries.length+' flags';
}
function apply(old,p){
 if(!old.xml)throw Error('Open Roblox once, quit it, then refresh.');
 if(!Number.isInteger(p.fps)||p.fps<1||p.fps>5000)throw Error('Enter a frame limit from 1 to 5000.');
 let xml=field(old.xml,'FramerateCap',p.fps);
 if(p.full!==null)xml=field(xml,'Fullscreen',p.full);
 if(p.low)xml=field(xml,'SavedQualityLevel',1);
 const existing=obj(old.flags||'{}'),prior=obj(old.profile||'{}'),original={},picked={};
 for(const [key,entry] of Object.entries(prior.original||{})){
 if(keys.has(key)&&entry&&String(existing[key]).toLowerCase()===String(entry.applied).toLowerCase()){if(entry.present)existing[key]=entry.value;else delete existing[key]}
 }
 for(const index of p.options)Object.assign(picked,groups[index][1]);
 const custom=parse(p.custom).accepted;Object.assign(picked,custom);
 for(const [key,value] of Object.entries(picked)){
 original[key]={present:Object.prototype.hasOwnProperty.call(existing,key),value:existing[key],applied:flagText(value)};existing[key]=flagText(value)
 }
 let data={xml,profile:JSON.stringify({original,fps:p.fps,compat:!!p.compat,options:p.options,custom,music:p.music})};
 if(old.flags||Object.keys(existing).length)data.flags=JSON.stringify(existing,null,2);
 return data;
}
function comparePlayer(installed,live){
 if(live==='checking')return 'Checking Roblox LIVE…';
 if(!/^\d+(?:\.\d+){1,3}$/.test(live))return 'LIVE check unavailable';
 if(!/^\d+(?:\.\d+){1,3}$/.test(installed))return 'LIVE '+live;
 const a=installed.split('.').map(Number),b=live.split('.').map(Number);
 for(let i=0;i<Math.min(a.length,b.length);i++){
  if(a[i]<b[i])return 'Update available · LIVE '+live;
  if(a[i]>b[i])return 'Newer than LIVE '+live;
 }
 return a.length===b.length?'Up to date on LIVE':'LIVE '+live;
}
const stops=[1,60,120,180,240,360,500,1000,2000,3500,5000];
function capPosition(value){
 const n=Math.max(1,Math.min(5000,value));
 let i=0;while(stops[i+1]<n)i++;
 return (i+(n-stops[i])/(stops[i+1]-stops[i]))*500;
}
function capAt(position){
 const t=Math.max(0,Math.min(5000,position))/500,i=Math.min(9,Math.floor(t));
 return Math.round(stops[i]+(t-i)*(stops[i+1]-stops[i]));
}
return {parse,groups,apply,replay,inspect,field,obj,fpsTarget,comparePlayer,capPosition,capAt}
})();
if(typeof module!=='undefined')module.exports=FS;
