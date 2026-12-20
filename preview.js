const select=s=>document.querySelector(s);
const root=document.documentElement;
function theme(p) {
  for(const key of ['primary','background','foreground','card','comment','sidebar'])root.style.setProperty('--'+key,p[key]);
  root.style.colorScheme=p.mode;
  root.dataset.depth=p.mode;
  select('#palette span').textContent=p.title;
  document.body.dataset.look=p.id;
  for(const button of select('#colors').children)button.setAttribute('aria-pressed',String(button.dataset.mode===p.id));
  select('#colors').hidePopover();
  displayed=-1;showTier(saved);
}
for(let i=0;i<4;i++)for(const p of [palettes[i],palettes[i+4]]){
  const b=document.createElement('button');
  b.dataset.mode=p.id;
  b.innerHTML='<i class="swatch"></i>'+p.title;
  for(const [key,v] of Object.entries({side:p.sidebar,page:p.background,tone:p.primary}))b.style.setProperty('--'+key,v);
  b.onclick=()=>theme(p);
  select('#colors').append(b);
}
const reason=select('#reason'), model=select('#model'), slider=select('#effort');
const tiers=['低','中','高','极高'], ticks=Array.from(reason.querySelectorAll('.ticks i'));
const field=select('#field').getContext('2d');
const still=matchMedia('(prefers-reduced-motion: reduce)');
let pointer=null, saved=1, displayed=-1, animation=0;
function place(){
  const box=model.querySelector('span').getBoundingClientRect();
  const width=Math.min(264,innerWidth*.96);
  reason.style.left=Math.max(6,Math.min(innerWidth-width-6,box.x+(box.width-width)/2))+'px';
  const below=innerWidth<640 && box.bottom+134<=innerHeight;
  reason.style.top=Math.max(6,Math.min(innerHeight-118,below||box.top<133?box.bottom+10:box.top-122))+'px';
}
function dots(ms){
  animation=0;
  if(!reason.matches(':popover-open') || displayed!==3)return;
  field.clearRect(0,0,460,52);
  const wave=still.matches?105:ms*.09%390-60;
  for(let col=0;col<46;col++)for(let row=0;row<5;row++){
    const x=col*5+2.5, y=row*5+3;
    const d=(x-wave+row*3)/29;
    const shine=Math.exp(-d*d);
    field.fillStyle='rgba(145,73,248,'+(.2+.46*((col*1297+row*751+col*row*419+col*col*187)%997)/996+.32*shine)+')';
    field.fillRect(x*2-3,y*2-3,6,6);
  }
  if(!still.matches)animation=requestAnimationFrame(dots);
}
function paintTier(n,progress=n/3){
  reason.style.setProperty('--progress',progress);
  if(n===displayed)return;
  const prior=displayed;
  displayed=n;
  reason.classList.toggle('apex',n===3);
  const ink=root.dataset.depth==='dark'?['#a5aaff','#9699ff','#8688ff','#be89ff']:['#585edc','#514acf','#4338ca','#8439db'];
  reason.style.setProperty('--ink',ink[n]);
  const active=select('.caption strong');
  active.textContent=tiers[n];
  if(prior!==-1 && !still.matches)active.animate([{opacity:.3,transform:'translateY('+(n>prior?4:-4)+'px)'},{opacity:1,transform:'none'}],{duration:145});
  ticks.forEach((t,i)=>t.classList.toggle('on',i<=n));
  slider.value=n;slider.setAttribute('aria-valuetext',tiers[n]);
  if(n===3 && !animation)dots(performance.now());
}
function showTier(n){
  paintTier(n);
  saved=n;
  select('#model span').textContent=tiers[n];
  model.style.setProperty('--ink',reason.style.getPropertyValue('--ink'));
  model.setAttribute('aria-label','Gemini Helium 思考强度 '+tiers[n]);
  try{localStorage.setItem('snowstar.preview.effort',String(n))}catch{}
}
function travel(e){
  const b=slider.getBoundingClientRect();
  const units=3*Math.max(0,Math.min(1,(e.clientX-b.left-8)/(b.width-16)));
  const i=Math.floor(units),f=units-i;
  paintTier(Math.round(units),(i+f*(.24+.76*f*(3-2*f)))/3);
}
function release(accept){
  if(pointer===null)return;
  pointer=null;reason.classList.remove('dragging');
  showTier(accept?displayed:saved);
}
slider.onpointerdown=e=>{
  if(pointer!==null||e.button!==0)return;
  e.preventDefault();pointer=e.pointerId;reason.classList.remove('keyboard');
  slider.focus({preventScroll:true});
  slider.setPointerCapture(pointer);
  reason.classList.add('dragging');travel(e);
};
slider.onpointermove=e=>{if(e.pointerId===pointer)travel(e)};
slider.onpointerup=e=>{if(e.pointerId===pointer){travel(e);release(true)}};
slider.onlostpointercapture=slider.onpointercancel=()=>release(false);
slider.onkeydown=()=>reason.classList.add('keyboard');
slider.oninput=()=>{if(pointer===null)showTier(+slider.value)};
reason.querySelectorAll('.ends button').forEach((b,i)=>{b.onclick=()=>showTier(i*3)});
reason.addEventListener('beforetoggle',e=>{if(e.newState==='open')place();else release(false)});
reason.addEventListener('toggle',()=>{if(!animation)dots(performance.now())});
window.addEventListener('resize',place);
window.addEventListener('scroll',()=>{if(reason.matches(':popover-open'))place()});
try{const v=localStorage.getItem('snowstar.preview.effort');if(/^[0-3]$/.test(v))saved=+v}catch{}
theme(palettes[0]);
const speed=select('#speed'),size=select('#size'),quiet=select('#quiet');
for(const ctl of [speed,size]){
  const paint=()=>{
    select('#'+ctl.id+'Out').value=ctl.value+'%';
    ctl.style.setProperty('--pos',100*(ctl.value-ctl.min)/(ctl.max-ctl.min)+'%');
  };
  paint();
  ctl.oninput=()=>{paint();layout()};
}
const hint=select('#hint'),instructions=hint.textContent;
const cache=new Map();
let guest=null,request=0,look=0;
async function fetchPack(entry){
  const image=new Image();
  // Only the private offline preview carries local copies.
  if(document.body.dataset.bundled==='true'){
    image.src='packs/'+entry.id+'.webp';
    await image.decode();return image;
  }
  const res=await fetch(entry.url,{credentials:'omit',redirect:'error',referrerPolicy:'no-referrer',signal:AbortSignal.timeout(25000)});
  if(!res.ok)throw Error('网络不可用');
  const bytes=await res.arrayBuffer();
  const sha=Array.from(new Uint8Array(await crypto.subtle.digest('SHA-256',bytes)),n=>n.toString(16).padStart(2,'0')).join('');
  if(sha!==entry.sha)throw Error('文件校验失败');
  // These three pinned uploads put a single deflated spritesheet first.
  const v=new DataView(bytes),start=30+v.getUint16(26,true)+v.getUint16(28,true);
  if(v.getUint32(0,true)!==0x04034b50||v.getUint16(8,true)!==8)throw Error('格式不匹配');
  const zipped=new Blob([bytes.slice(start,start+v.getUint32(18,true))]);
  const body=zipped.stream().pipeThrough(new DecompressionStream('deflate-raw'));
  const url=URL.createObjectURL(await new Response(body).blob());
  try{image.src=url;await image.decode();return image}finally{URL.revokeObjectURL(url)}
}
const roles=[{name:'星雪 · 猫娘',id:'snowstar'},...packs];
for(const [i,item] of roles.entries()){
  const b=document.createElement('button');
  b.innerHTML='<i></i>'+['星雪','DeepSeek','Claude','ChatGPT'][i];
  b.style.setProperty('--tone',['#9295cf','#4c79b7','#ce764b','#b39ad0'][i]);
  b.setAttribute('aria-pressed',String(i===0)); b.dataset.role=item.id;
  b.title=item.name+(i?' · 选中时载入图集':'');
  b.onclick=async()=>{
    const n=++request;
    try{
      if(i&&!cache.has(item.id)){
        hint.textContent='正在载入 '+item.name+' …';
        cache.set(item.id,await fetchPack(item));
      }
      if(n!==request)return;
      guest=i?cache.get(item.id):null;
      for(const btn of select('nav').children)btn.setAttribute('aria-pressed',String(btn===b));
      pet.setAttribute('aria-label',item.name);pet.dataset.character=item.id;
      reset();hold=clock()+1.2;hint.textContent=instructions;
    }catch(err){if(request===n)hint.textContent='未能载入 '+item.name+'，请检查 GitHub 连接或使用本地包。'}
  };
  select('nav').append(b);
}
const input=select('textarea'), pet=select('.pet'), star=select('#star'), emotion=select('#emotion');
const main=select('main'), ctx=select('.pet canvas').getContext('2d');
const sprites=['walk','cat'].map(name=>{
  const img=new Image(); img.src='art/'+name+'.png'; return img;
});
const anchors=[[154,237],[391,237],[638,237],[153,496],[384,497],[638,486],
               [146,219],[389,219],[643,217],[148,475],[386,459],[640,475]];
const clamp=n=>Math.max(0,Math.min(1,n));
const clock=()=>performance.now()/1000;
let x=.32,dir=1,h,span,step=0,last=clock(),hold=0,heart=0,jump=0,dash=0,sleep=false,drag=null,starX=.62;
const reduced=matchMedia('(prefers-reduced-motion:reduce)');
function layout() {
  h=Math.min(137,main.clientWidth*.22,Math.max(40,main.offsetTop*.70))*size.value/100;
  span=main.clientWidth-2*h;
  pet.style.width=pet.style.height=h+'px'; star.style.width=h*.33+'px';
}
new ResizeObserver(layout).observe(main);
window.addEventListener('resize',layout);
input.oninput=()=>{
  input.style.height='0px';
  const height=Math.max(54,Math.min(input.scrollHeight,innerHeight*.34));
  input.style.height=height+'px';
  select('.stage').style.transform='none';
  const shift=Math.min(height-54,Math.max(0,main.getBoundingClientRect().top-Math.max(150,1.4*Math.min(137,main.clientWidth*.22,main.offsetTop*.70)+10)));
  select('.stage').style.transform='translateY(-'+shift+'px)';
  select('h1').style.visibility=shift>Math.max(10,innerHeight*.11)?'hidden':'';
};
function reset(){finishDemo();sleep=false;hold=heart=jump=dash=0}
function leap(){reset(); const t=clock(); jump=t+.71; heart=t+.95; hold=t+1}
function chase(){reset();dir=x>.5?-1:1;dash=clock()+1.75}
star.onclick=chase;
star.oncontextmenu=e=>{e.preventDefault();reason.togglePopover()};
let demoEnds=0;
const local=select('.local');
select('#send').onclick=()=>{
  reset();input.focus();
  demoEnds=clock()+[.45,.9,1.5,2.3][+slider.value];
  local.dataset.busy='true';
  local.textContent=select('#model span').textContent+' · 模拟思考中';
};
function finishDemo(){
  demoEnds=0;delete local.dataset.busy;
  local.textContent='本地模拟';
}
for(const button of [star,pet]) button.onmousedown=e=>e.preventDefault();
pet.onpointerdown=e=>{
  if(e.button!==0)return;
  drag={origin:e.clientX,x,moved:false}; pet.setPointerCapture(e.pointerId);
};
pet.onpointermove=e=>{
  if(drag){
    const delta=e.clientX-drag.origin;
    if(Math.abs(delta)>4 || drag.moved) {reset();drag.moved=true;x=clamp(drag.x+delta/span)}
  }else if(!sleep && dash<clock()){
    hold=clock()+.45;
    look=(16+Math.round(Math.atan2(e.offsetX-h/2,h*.42-e.offsetY)*8/Math.PI))%16;
    if(e.offsetY<h*.5 && Math.abs(e.movementX)>1 && jump<clock())heart=clock()+.96;
  }
};
pet.onpointerup=e=>{
  if(!drag)return;
  if(drag.moved)hold=clock()+.75;else leap();
  drag=null;
};
pet.onlostpointercapture=()=>{drag=null};
pet.onkeydown=e=>{if(e.code==='Space'||e.code==='Enter')leap()};
pet.oncontextmenu=e=>{e.preventDefault();const was=sleep;reset();sleep=!was};
function tick(){
  const now=clock(), dt=Math.min(.1,now-last); last=now;
  if(demoEnds && now>=demoEnds)leap();
  let pose=11,lift=0;
  if(drag?.moved){pose=10;lift=h*.08}
  else if(sleep)pose=5;
  else if(jump>now){pose=10;const u=(jump-now)/.71;lift=h*1.74*u*(1-u)}
  else if(heart>now)pose=4;
  else if((demoEnds || quiet.checked) && dash<=now)pose=12;
  else if(now>=hold && !drag && (!reduced.matches||dash>now)){
    const fast=dash>now;
    const distance=h*dt*(fast?2.45:.86*speed.value/100);
    x=clamp(x+dir*distance/span);
    step+=distance/h*(fast?4.15:6.6);
    pose=(fast?6:0)+Math.floor(step)%4;
    if(x===1||x===0){dir=x===1?-1:1;if(!fast)hold=now+.72}
  }
  const px=h+x*span;
  const baseline=1;
  pet.style.left=px+'px';pet.style.bottom='calc(100% + '+(baseline+lift)+'px)';
  pet.dataset.pose=['walk','walk','walk','walk','happy','nap','run','run','run','run','jump','idle','read'][pose];
  ctx.resetTransform();ctx.clearRect(0,0,256,256);
  if(guest){
    const stride=pose<4 || (pose>=6&&pose<=9);
    let row=stride?(dir>0?1:2):pose===4?3:pose===5?6:pose===10?4:pose===12?7:0;
    let col=Math.floor(now*(stride?(dash>now?15:10*speed.value/100):6))%[7,8,8,4,5,8,6,6,6][row];
    if(row===0 && pet.matches(':hover')){row=9+Math.floor(look/8);col=look%8}
    if(reduced.matches&&!stride)col=0;
    ctx.drawImage(guest,col*192,row*208,192,208,10,7,236,256);
  }else{
  if(pose===12)pose=11;
  const [ax,ay]=anchors[pose], scale=256/(pose<6?230:215);
  const left=pose%3*256,top=pose%6<3?0:(pose<6?256:230);
  const height=pose<6?256:(top===0?230:282);
  ctx.translate(128,256);ctx.scale(dir*scale,scale);
  ctx.drawImage(sprites[pose<6?0:1],left,top,256,height,left-ax,top-ay,256,height);
  }
  emotion.textContent=heart>now?'♡ ♥ ♡':sleep?'z Z':'';
  starX+=(dir*(dash>now?.80:.62)-starX)*(1-Math.exp(-dt*10));
  star.style.left=(px+starX*h)+'px';
  const phase=reduced.matches?0:Math.sin(now*3.2);
  star.style.bottom='calc(100% + '+(6+h*(.18+.065*phase))+'px)';
  star.style.transform='translateX(-50%) rotate('+(phase*14+Math.max(0,dash-now)*360)+'deg)';
  requestAnimationFrame(tick);
}
layout();Promise.all(sprites.map(img=>img.decode())).then(tick);
