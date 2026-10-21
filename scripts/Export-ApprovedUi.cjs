// The accepted HTML is the design source. Export its actual browser paint and hit geometry.
// No hand-drawn replacement shapes, substitute fonts, or edited review sources.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const deps='C:/Users/刘艳芳/.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules/';
const {chromium}=require(deps+'playwright'),sharp=require(deps+'sharp');
const root=path.resolve(__dirname,'..'),source=path.join(root,'handoff/design/ui-audio-preview-01'),out=path.join(root,'Assets/Presentation/Approved');
fs.mkdirSync(out+'/Paint',{recursive:true});fs.mkdirSync(out+'/Fonts',{recursive:true});
const manifest={width:1672,height:941,exportRevision:4,source:'ui-audio-preview-01',extensions:['Per-page head following controls requested after approval'],variants:[],fonts:[]},fontStyles=new Map();
const prior=fs.existsSync(out+'/approved-ui.json')?JSON.parse(fs.readFileSync(out+'/approved-ui.json','utf8')):null;
let nextFontId=prior?Math.max(...prior.fonts.map(f=>Number(f.id.replace('font',''))))+1:0;
let page;
async function paint(clip){
 const buffer=await page.screenshot({omitBackground:true,clip:{x:Math.max(0,Math.floor(clip.x)),y:Math.max(0,Math.floor(clip.y)),width:Math.ceil(clip.width),height:Math.ceil(clip.height)}});
 const name=crypto.createHash('sha256').update(buffer).digest('hex').slice(0,20);if(!fs.existsSync(out+'/Paint/'+name+'.png'))fs.writeFileSync(out+'/Paint/'+name+'.png',buffer);return name;
}
async function configure(spec){
 await page.evaluate(s=>{settings={...defaults,...s.settings};currentView=s.screen;mode=s.mode||'sport';equipment=s.equipment||'all_mountain';category=s.category||'display';displayGroup=s.display||'basic';calibrationStep=s.step||0;coachState='待命';coachSubtitle=s.caption?(s.captionLines>1?'雪'.repeat(24*s.captionLines):'前方插杖可以减速，扳机可紧急刹车。'):'';render();},spec);
 await page.evaluate(s=>{window.followGroup=s.follow||'menus';if(s.category==='following')render();},spec);
 await page.evaluate(()=>document.fonts.ready);
}
async function capture(spec,selector='#scene'){
 await configure(spec);
 if(spec.cluster)await page.evaluate(sel=>{for(const e of [...document.querySelector('#scene').children])if(!e.matches(sel))e.remove();},selector);
 await page.evaluate(()=>{
  // Mark only live values. All other typography is exported verbatim from the accepted DOM.
  const mark=(selector,key)=>{const e=document.querySelector(selector);if(e){e.dataset.live=key;}};
  const wrap=(selector,key)=>{const e=document.querySelector(selector);if(!e)return;const span=document.createElement('span');for(const n of [...e.childNodes])if(n.nodeType===3||n.nodeName==='BR')span.appendChild(n);e.appendChild(span);span.dataset.live=key;};
  mark('.speed-number','speed');mark('.speed-unit','speed_unit');mark('.time-face strong','elapsed');mark('.hud-top-left small','mode');mark('.coach-name em','coach_status');wrap('.coach-caption','subtitle');wrap('.tutorial-cue','hint');
  for(const e of document.querySelectorAll('output'))e.dataset.live=e.id.replace('out-','setting:');
  document.querySelectorAll('.hud-data-row').forEach(e=>{if(e.querySelector('.icon path')?.getAttribute('d')===iconPaths.flag){mark('.hud-data-row strong','gates_passed');const n=e.lastChild;if(n.nodeType===3){const span=document.createElement('span');span.textContent=n.textContent;span.dataset.live='gates_total';n.replaceWith(span);}}else{const p=e.querySelector('.icon path')?.getAttribute('d');const key=p===iconPaths.body?'body_source':p===iconPaths.arrow?'next_gate':e.textContent.includes('左杖')?'pole_contact':'pole_force';for(const node of [...e.childNodes])if(node.nodeType===3&&node.textContent.trim()){const span=document.createElement('span');span.textContent=node.textContent;span.dataset.live=key;node.replaceWith(span);}}});
  const screen=document.querySelector('#scene').dataset.screen;
  if(screen==='track_select')mark('.stat-row:last-of-type b','mode');
  if(screen==='paused'){mark('.right-panel>p','mode');const b=document.querySelectorAll('.stat-row b');if(b[0])b[0].dataset.live='elapsed';if(b[1])b[1].dataset.live='gates';}
  if(screen==='results'){mark('.result-number','result_time');const b=document.querySelectorAll('.stat-row b');['result_gates_short','result_penalty_short','result_kind_short'].forEach((k,i)=>{if(b[i])b[i].dataset.live=k;});mark('.right-panel>p','result_summary');}
  if(screen==='calibration'&&document.querySelector('.measurements')){const b=document.querySelectorAll('.measurements b');b[0].dataset.live='left_length';b[1].dataset.live='right_length';mark('.stat-row b','eye_height');document.querySelectorAll('.measurements small').forEach((e,i)=>e.textContent=i?'右杆':'左杆');}
  if(screen==='device_test'){document.querySelectorAll('.ok').forEach((e,i)=>{e.dataset.live='device:'+i;e.textContent='等待追踪';});}
 });
 const data=await page.evaluate(sel=>{
  const boundary=document.querySelector('#viewport').getBoundingClientRect(),container=document.querySelector(sel);
  const box=e=>{const r=e.getBoundingClientRect();return {x:r.x-boundary.x,y:r.y-boundary.y,width:r.width,height:r.height};};
  const live=[...container.querySelectorAll('[data-live]')].map((e,i)=>{e.dataset.exportLive=i;const c=getComputedStyle(e),r=box(e);const marker=document.createElement('span');marker.style.cssText='display:inline-block;width:0;height:0;padding:0;border:0';e.prepend(marker);const baseline=marker.getBoundingClientRect().y-boundary.y-r.y;marker.remove();if(['subtitle','hint'].includes(e.dataset.live)){const p=e.parentElement,pc=getComputedStyle(p),pr=p.getBoundingClientRect();r.width=pr.right-parseFloat(pc.paddingRight)-parseFloat(pc.borderRightWidth)-(boundary.x+r.x);}return {key:e.dataset.live,id:i,rect:r,baseline,text:e.textContent,font:{family:c.fontFamily,size:parseFloat(c.fontSize),weight:c.fontWeight,style:c.fontStyle,lineHeight:parseFloat(c.lineHeight)||parseFloat(c.fontSize)*1.2,color:c.color,spacing:parseFloat(c.letterSpacing)||0,align:c.textAlign}};});
  const controls=[...container.querySelectorAll('button,input')].map((e,i)=>{e.dataset.exportControl=i;return {id:i,tag:e.tagName,type:e.type,rect:box(e),data:{...e.dataset},min:Number(e.min),max:Number(e.max),step:Number(e.step)||.01};});
  let rect=box(container);if(sel==='#scene')rect={x:0,y:0,width:1672,height:941};
  return {rect,live,controls};
 },selector);
 for(const live of data.live){if(live.key.startsWith('setting:')||live.key==='speed'){live.rect.x-=100;live.rect.width+=100;live.font.align='right';}}
 await page.evaluate(()=>{for(const e of document.querySelectorAll('[data-live]')){if(['coach_status','pole_contact','body_source','pole_force','next_gate'].includes(e.dataset.live)){const p=e.closest('.hud-coach,.hud-data'),c=getComputedStyle(p),r=p.getBoundingClientRect();e.dataset.availableWidth=r.right-parseFloat(c.paddingRight)-parseFloat(c.borderRightWidth)-e.getBoundingClientRect().left;}}});
 for(const live of data.live){const width=await page.locator('[data-export-live="'+live.id+'"]').getAttribute('data-available-width');if(width)live.rect.width=Number(width);}
 // The static layer contains backgrounds and static text; dynamic controls and values are separate alpha layers.
 await page.addStyleTag({content:'[data-export-control],[data-export-live]{visibility:hidden!important}'});
 const region={x:Math.max(0,Math.floor(data.rect.x)-48),y:Math.max(0,Math.floor(data.rect.y)-48)};region.width=Math.min(1672-region.x,Math.ceil(data.rect.x+data.rect.width)+48-region.x);region.height=Math.min(941-region.y,Math.ceil(data.rect.y+data.rect.height)+48-region.y);
 const full=await paint(region),trimmed=await sharp(out+'/Paint/'+full+'.png').trim({background:'#00000000',threshold:0}).toBuffer({resolveWithObject:true});
 const base=crypto.createHash('sha256').update(trimmed.data).digest('hex').slice(0,20);fs.writeFileSync(out+'/Paint/'+base+'.png',trimmed.data);
 const v={...spec,rect:data.rect,base,baseRect:{x:region.x+(trimmed.info.trimOffsetLeft||0)/-2,y:region.y+(trimmed.info.trimOffsetTop||0)/-2,width:trimmed.info.width/2,height:trimmed.info.height/2},live:data.live,controls:[]};
 if(selector==='#scene'){
  v.baseLayers=[];
  const children=await page.evaluate(()=>{const scene=document.querySelector('#scene');return [...scene.children].map((e,i)=>{e.dataset.paintChild=i;const r=e.getBoundingClientRect();e.style.opacity='0';return {i,x:r.x,y:r.y,width:r.width,height:r.height};});});
  const background=await page.evaluate(()=>getComputedStyle(document.querySelector('#scene')).backgroundColor);
  if(background!=='rgba(0, 0, 0, 0)')v.baseLayers.push({paint:await paint({x:0,y:0,width:1672,height:941}),rect:{x:0,y:0,width:1672,height:941}});
  await page.evaluate(()=>document.querySelector('#scene').style.background='transparent');
  for(const child of children){const e=page.locator('[data-paint-child="'+child.i+'"]');await e.evaluate(e=>e.style.opacity='1');const r={x:Math.max(0,Math.floor(child.x)-48),y:Math.max(0,Math.floor(child.y)-48)};r.width=Math.min(1672-r.x,Math.ceil(child.x+child.width)+48-r.x);r.height=Math.min(941-r.y,Math.ceil(child.y+child.height)+48-r.y);const full=await paint(r);const stat=await sharp(out+'/Paint/'+full+'.png').stats();if(stat.channels[3].max>0){const trimmed=await sharp(out+'/Paint/'+full+'.png').trim({background:'#00000000',threshold:0}).toBuffer({resolveWithObject:true});const name=crypto.createHash('sha256').update(trimmed.data).digest('hex').slice(0,20);fs.writeFileSync(out+'/Paint/'+name+'.png',trimmed.data);v.baseLayers.push({paint:name,rect:{x:r.x-(trimmed.info.trimOffsetLeft||0)/2,y:r.y-(trimmed.info.trimOffsetTop||0)/2,width:trimmed.info.width/2,height:trimmed.info.height/2}});}await e.evaluate(e=>e.style.opacity='0');}
  await page.evaluate(()=>{document.querySelector('#scene').style.background='';document.querySelectorAll('[data-paint-child]').forEach(e=>e.style.opacity='');});
 }
 for(const item of data.live){const key=JSON.stringify(item.font);if(!fontStyles.has(key)){const same=prior?.fonts.find(f=>Object.keys(item.font).every(k=>f[k]===item.font[k]));fontStyles.set(key,{id:same?.id||'font'+nextFontId++,...item.font,fullCjk:item.key==='subtitle'||item.key==='result_summary'||item.key==='hint',corpus:''});}const f=fontStyles.get(key);f.corpus+=item.text+(item.key.startsWith('device:')?'追踪正常未追踪':'');if(['subtitle','result_summary','hint'].includes(item.key))f.fullCjk=true;item.fontId=f.id;delete item.font;}
 for(const c of data.controls){
  const cached=prior?.variants.find(v=>v.key===spec.key)?.controls.find(p=>p.id===c.id);
  if(cached&&prior.exportRevision>=2&&(c.type!=='checkbox'||prior.exportRevision>=4)&&!c.data.set&&JSON.stringify(cached.data)===JSON.stringify(c.data)&&cached.rect.width===c.rect.width&&cached.rect.height===c.rect.height){Object.assign(c,{normal:cached.normal,hover:cached.hover,on:cached.on,off:cached.off,frames:cached.frames});v.controls.push(c);continue;}
  const loc=page.locator('[data-export-control="'+c.id+'"]');
  await loc.evaluate(e=>e.style.setProperty('visibility','visible','important'));
  await loc.evaluate(e=>{for(let p=e.parentElement;p;p=p.parentElement){p.dataset.savedPaint=p.getAttribute('style')||'';p.style.setProperty('background','transparent','important');p.style.setProperty('border-color','transparent','important');p.style.setProperty('box-shadow','none','important');}});
  await page.addStyleTag({content:'[data-export-control="'+c.id+'"] [data-export-live]{visibility:hidden!important}'});
  if(c.type==='range'){
   c.frames=[];for(let i=0;i<=100;i++){await loc.evaluate((e,n)=>e.value=Number(e.min)+(Number(e.max)-Number(e.min))*n/100,i);c.frames.push(await paint(c.rect));}
  }else if(c.type==='checkbox'){
   await loc.evaluate(e=>e.checked=false);c.off=await paint(c.rect);await loc.evaluate(e=>e.checked=true);c.on=await paint(c.rect);
  }else{
   c.normal=await paint(c.rect);await loc.hover();c.hover=await paint(c.rect);await page.mouse.move(1668,938);
   if(c.data.set){await loc.evaluate(e=>e.classList.remove('active'));c.off=await paint(c.rect);await loc.hover();c.offHover=await paint(c.rect);await page.mouse.move(1668,938);await loc.evaluate(e=>e.classList.add('active'));c.on=await paint(c.rect);await loc.hover();c.onHover=await paint(c.rect);await page.mouse.move(1668,938);}
  }
  await loc.evaluate(e=>{for(let p=e.parentElement;p;p=p.parentElement){p.setAttribute('style',p.dataset.savedPaint);delete p.dataset.savedPaint;}e.style.setProperty('visibility','hidden','important');});v.controls.push(c);
 }
 manifest.variants.push(v);console.log(spec.key+' '+data.controls.length+' controls '+data.live.length+' live labels');
}
async function makeFont(f){
 const cached=prior?.fonts.find(p=>p.id===f.id&&p.family===f.family&&p.size===f.size&&p.weight===f.weight&&p.style===f.style);const covered=cached?new Set(cached.glyphs.map(g=>g.code)):null;if(cached&&[...f.corpus].every(c=>c.codePointAt(0)<32||covered.has(c.codePointAt(0)))){for(const k of ['ascent','descent','pad','scale','glyphs','atlasCount'])f[k]=cached[k];delete f.corpus;manifest.fonts.push(f);return;}
 const result=await page.evaluate(async f=>{
  const font=`${f.style} ${f.weight} ${f.size}px ${f.family}`;await document.fonts.load(font);
  const scale=2,pad=3,w=2048,h=2048,can=document.createElement('canvas');can.width=w;can.height=h;let ctx=can.getContext('2d');
  const setup=()=>{ctx.font=`${f.style} ${f.weight} ${f.size*scale}px ${f.family}`;ctx.fillStyle='white';ctx.textBaseline='alphabetic';};setup();
  const m=ctx.measureText('国Mg'),ascent=m.fontBoundingBoxAscent/scale,descent=m.fontBoundingBoxDescent/scale,rowH=Math.ceil((ascent+descent+pad*2)*scale);
  const unique=new Set([...f.corpus+'0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz :./%×°—+·前后左右杖触雪悬空身体倾角摇杆头显姿态无下一旗门往终点等待数据教练关闭连接中正在听监听识别思考播报已断离线错误未知本地记录练习成绩通过就绪追踪失']);
  if(f.fullCjk){for(let n=0x4e00;n<=0x9fff;n++)unique.add(String.fromCharCode(n));for(let n=0x3000;n<=0x303f;n++)unique.add(String.fromCharCode(n));for(let n=0xff00;n<=0xffef;n++)unique.add(String.fromCharCode(n));}
  let x=0,y=0,index=0;const glyphs=[],images=[];
  for(const ch of unique){const metrics=ctx.measureText(ch),advance=metrics.width/scale,cellW=Math.ceil((Math.max(advance,metrics.actualBoundingBoxRight/scale)+pad*2)*scale);if(x+cellW>w){x=0;y+=rowH;}if(y+rowH>h){images.push(can.toDataURL('image/png').split(',')[1]);ctx.clearRect(0,0,w,h);x=y=0;index++;setup();}
   ctx.fillText(ch,x+pad*scale,y+(pad+ascent)*scale);glyphs.push({code:ch.codePointAt(0),atlas:index,x,y,w:cellW,h:rowH,advance});x+=cellW;
  }images.push(can.toDataURL('image/png').split(',')[1]);return {ascent,descent,pad,scale,glyphs,images};
 },f);
 const images=result.images;delete result.images;delete f.corpus;f.atlasCount=images.length;Object.assign(f,result);images.forEach((s,i)=>fs.writeFileSync(out+'/Fonts/'+f.id+'-'+i+'.png',Buffer.from(s,'base64')));manifest.fonts.push(f);console.log(f.id+' '+f.glyphs.length+' glyphs '+images.length+' atlases');
}
(async()=>{
 const browser=await chromium.launch({channel:'msedge',headless:true});page=await browser.newPage({viewport:{width:1672,height:941},deviceScaleFactor:2});await page.goto('file:///'+source.replaceAll('\\','/')+'/index.html');await page.evaluate(()=>document.fonts.ready);
 await page.evaluate(require('./ApprovedUiExtensions.cjs'));
 await page.addStyleTag({content:'.scene[data-screen=paused]{background:transparent!important}'});
 await page.addStyleTag({content:'html,body{background:transparent!important} .review-shell{padding:0!important;margin:0!important;width:1672px!important;max-width:none!important}.review-header,.review-nav,.review-caption,.sound-lab,.review-footer{display:none!important}.viewport{width:1672px!important;height:941px!important;border-radius:0!important;background:transparent!important}.scene:after{display:none!important}*,*::before,*::after{transition:none!important;animation:none!important}'});
 const sourceHashes={};for(const file of ['preview.js','preview.css','images/NotoSansSC-VF.ttf'])sourceHashes[file]=crypto.createHash('sha256').update(fs.readFileSync(source+'/'+file)).digest('hex');manifest.sourceHashes=sourceHashes;
 for(const screen of ['main_menu','mode_select','track_select','calibration','paused','results','equipment','settings','device_test']){
  let variants=[{key:screen,screen}];
  if(['mode_select','track_select','paused','results'].includes(screen))variants=['sport','tutorial','competition'].map(mode=>({key:screen+'-'+mode,screen,mode}));
  if(screen==='calibration')variants=[0,1,2].map(step=>({key:screen+'-'+step,screen,step}));
  if(screen==='equipment')variants=['all_mountain','carving','racing'].map(equipment=>({key:screen+'-'+equipment,screen,equipment}));
  if(screen==='settings')variants=['display','audio','controls','comfort','coach','devices'].map(category=>({key:'settings-'+category,screen,category})).concat({key:'settings-display-help',screen,category:'display',display:'help'},...['menus','activity'].map(follow=>({key:'settings-following-'+follow,screen,category:'following',follow})));
  for(const spec of variants)await capture(spec);
 }
 // HUD clusters are independent and collapse with their exact original CSS layout.
 const clusters=[['head','.hud-top-left',['hudMode','hudKeys']],['speed','.hud-speed',['hudSpeed','hudTime']],['coach','.hud-coach',['hudCoach','hudKeys','hudSubtitles']],['data','.hud-data',['hudGates','hudNext','hudPoleContact','hudBody','hudPoleForce']]];
 for(const [cluster,selector,fields]of clusters)for(let mask=1;mask<(1<<fields.length);mask++){
  const displayFields=await page.evaluate(()=>Object.keys(defaults).filter(k=>k.startsWith('hud')));
  const settings=Object.fromEntries([...displayFields.map(k=>[k,false]),...fields.map((k,i)=>[k,!!(mask&(1<<i))])]);
  // Coach subtitles alone require content; other clusters don't contain captions.
  await capture({key:'hud-'+cluster+'-'+mask,screen:'skiing',cluster,mask,fields,settings,caption:cluster==='coach'&&settings.hudSubtitles},selector);
  if(cluster==='coach'&&settings.hudSubtitles)for(let lines=2;lines<=8;lines++)await capture({key:'hud-'+cluster+'-'+mask+'-lines-'+lines,screen:'skiing',cluster,mask,fields,settings,caption:true,captionLines:lines},selector);
  if(cluster==='coach'&&settings.hudSubtitles&&(settings.hudCoach||settings.hudKeys))await capture({key:'hud-'+cluster+'-'+mask+'-empty',screen:'skiing',cluster,mask,fields,settings,caption:false},selector);
 }
 await capture({key:'hud-tutorial',screen:'skiing',cluster:'tutorial',mode:'tutorial'},'.tutorial-cue');
 for(const f of fontStyles.values())await makeFont(f);
 fs.writeFileSync(out+'/approved-ui.json',JSON.stringify(manifest));await browser.close();console.log('Exported '+manifest.variants.length+' variants from unchanged approved sources.');
})().catch(e=>{console.error(e);process.exit(1);});
