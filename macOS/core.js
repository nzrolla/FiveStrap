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
 const re=new RegExp('(<(?:int|token|bool)\\s+name=["\x27]'+name+'["\x27]\\s*>)([^<]*)(</(?:int|token|bool)>)','g');
 const hits=[...xml.matchAll(re)];if(hits.length!==1)throw Error('Player preference unavailable: '+name);
 return val===undefined?hits[0][2].trim():xml.replace(re,(_,a,b,c)=>a+val+c);
}
function apply(old,p){
 if(!old.xml)throw Error('Open Roblox once, quit it, then refresh.');
 if(!Number.isInteger(p.fps)||p.fps<1||p.fps>1000)throw Error('Enter a frame limit from 1 to 1000.');
 let xml=field(old.xml,'FramerateCap',p.fps);
 if(p.full!==null)xml=field(xml,'Fullscreen',p.full);
 if(p.low)xml=field(xml,'SavedQualityLevel',1);
 const existing=obj(old.flags||'{}'),prior=obj(old.profile||'{}'),original={},picked={};
 for(const [key,entry] of Object.entries(prior.original||{})){
 if(keys.has(key)&&entry&&existing[key]===entry.applied){if(entry.present)existing[key]=entry.value;else delete existing[key]}
 }
 for(const index of p.options)Object.assign(picked,groups[index][1]);
 const custom=parse(p.custom).accepted;Object.assign(picked,custom);
 for(const [key,value] of Object.entries(picked)){
 original[key]={present:Object.prototype.hasOwnProperty.call(existing,key),value:existing[key],applied:value};existing[key]=value
 }
 let data={xml,profile:JSON.stringify({original,options:p.options,custom,music:p.music})};
 if(old.flags||Object.keys(existing).length)data.flags=JSON.stringify(existing,null,2);
 return data;
}
return {parse,groups,apply,field,obj}
})();
if(typeof module!=='undefined')module.exports=FS;
