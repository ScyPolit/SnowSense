const fs=require('fs'),path=require('path'),crypto=require('crypto');
const deps='C:/Users/刘艳芳/.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules/';
const {chromium}=require(deps+'playwright'),sharp=require(deps+'sharp');
const root=path.resolve(__dirname,'..'),source=root+'/handoff/design/ui-audio-preview-01',evidence=root+'/handoff/integration/v006/approved-ui',reference=evidence+'/reference',actual=evidence+'/unity';
fs.mkdirSync(reference,{recursive:true});const doc=JSON.parse(fs.readFileSync(root+'/Assets/Presentation/Approved/approved-ui.json','utf8'));
(async()=>{
 const browser=await chromium.launch({channel:'msedge',headless:true});const page=await browser.newPage({viewport:{width:1672,height:941},deviceScaleFactor:2});await page.goto('file:///'+source+'/index.html');await page.evaluate(()=>document.fonts.ready);
 await page.evaluate(require('./ApprovedUiExtensions.cjs'));
 await page.addStyleTag({content:'.scene[data-screen=paused]{background:transparent!important}'});
 await page.addStyleTag({content:'html,body{background:#5a8ab4!important}.review-shell{padding:0!important;margin:0!important;width:1672px!important;max-width:none!important}.review-header,.review-nav,.review-caption,.sound-lab,.review-footer{display:none!important}.viewport{width:1672px!important;height:941px!important;border-radius:0!important;background:#5a8ab4!important}.scene:after{display:none!important}*,*::before,*::after{transition:none!important;animation:none!important}'});
 const report={source:'Unchanged accepted HTML/CSS/font, rendered at identical 1672 × 941 logical resolution; flat identical background isolates UI differences.',sourceHashes:doc.sourceHashes,checks:[]};
 const specs=[...doc.variants,{key:'skiing-complete',screen:'skiing',caption:true}];
 for(const spec of specs){
  await page.evaluate(s=>{settings={...defaults,...s.settings};currentView=s.screen;mode=s.mode||'sport';equipment=s.equipment||'all_mountain';category=s.category||'display';displayGroup=s.display||'basic';calibrationStep=s.step||0;coachState='待命';coachSubtitle=s.caption?(s.captionLines>1?'雪'.repeat(24*s.captionLines):'前方插杖可以减速，扳机可紧急刹车。'):'';render();
   if(s.category==='following'){window.followGroup=s.follow||'menus';render();}
   if(s.cluster){const sel={head:'.hud-top-left',speed:'.hud-speed',coach:'.hud-coach',data:'.hud-data',tutorial:'.tutorial-cue'}[s.cluster];for(const e of [...document.querySelector('#scene').children])if(!e.matches(sel))e.remove();}
   if(s.screen==='calibration'&&s.step===2){document.querySelectorAll('.measurements small').forEach((e,i)=>e.textContent=i?'右杆':'左杆');}
   if(s.screen==='device_test')document.querySelectorAll('.ok').forEach(e=>e.textContent='等待追踪');
  },spec);await page.evaluate(()=>document.fonts.ready);
  // Match GPU bilinear sampling of the 2× paint at a 1× target: average the same 2×2 samples.
  const png=await page.locator('#viewport').screenshot();const high=await sharp(png).removeAlpha().raw().toBuffer();const ref=Buffer.alloc(1672*941*3);for(let y=0;y<941;y++)for(let x=0;x<1672;x++)for(let c=0;c<3;c++){let sum=0;for(let dy=0;dy<2;dy++)for(let dx=0;dx<2;dx++)sum+=high[((y*2+dy)*3344+x*2+dx)*3+c];ref[(y*1672+x)*3+c]=Math.round(sum/4);}await sharp(ref,{raw:{width:1672,height:941,channels:3}}).png().toFile(reference+'/'+spec.key+'.png');
  if(!fs.existsSync(actual+'/'+spec.key+'.png')){report.checks.push({key:spec.key,missingActual:true});continue;}
  const img=await sharp(actual+'/'+spec.key+'.png').removeAlpha().raw().toBuffer();let total=0,max=0,changed=0,foreground=0,foregroundTotal=0;const diff=Buffer.alloc(ref.length);for(let i=0;i<ref.length;i+=3){let m=0;const fg=Math.abs(ref[i]-90)+Math.abs(ref[i+1]-138)+Math.abs(ref[i+2]-180)>3;for(let c=0;c<3;c++){const delta=Math.abs(ref[i+c]-img[i+c]);total+=delta;max=Math.max(max,delta);m=Math.max(m,delta);diff[i+c]=Math.min(255,delta*5);if(fg)foregroundTotal+=delta;}if(m>5)changed++;if(fg)foreground++;}
  const row={key:spec.key,meanAbsoluteChannelError:total/ref.length,foregroundMeanError:foreground?foregroundTotal/(foreground*3):0,maxChannelError:max,pixelsDifferingAbove5:changed,percentPixelsWithin5:100*(1-changed/(1672*941))};report.checks.push(row);
  await sharp(diff,{raw:{width:1672,height:941,channels:3}}).png().toFile(evidence+'/'+spec.key+'-difference.png');
 }
 fs.writeFileSync(evidence+'/comparison.json',JSON.stringify(report,null,2));console.log(JSON.stringify(report.checks,null,2));await browser.close();
})().catch(e=>{console.error(e);process.exit(1);});
