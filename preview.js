const select = s => document.querySelector(s);
const choices=document.querySelectorAll('[data-mode]');
for(const choice of choices) {
  choice.onclick=()=>{
    document.body.dataset.look=choice.dataset.mode;
    choices.forEach(button=>button.setAttribute('aria-pressed',String(button===choice)));
  };
}
const input=select('textarea'), pet=select('.pet'), star=select('#star'), emotion=select('#emotion');
const main=select('main'), ctx=select('canvas').getContext('2d');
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
  h=Math.min(154,main.clientWidth*.19,main.getBoundingClientRect().top*.39);
  span=main.clientWidth-2*h;
  pet.style.width=pet.style.height=h+'px'; star.style.width=h*.33+'px';
}
new ResizeObserver(layout).observe(main);
window.addEventListener('resize',layout);
input.oninput=()=>{
  input.style.height='0px';
  input.style.height=Math.max(43,Math.min(input.scrollHeight,innerHeight*.34))+'px';
};
function reset(){sleep=false;hold=heart=jump=dash=0}
function leap(){reset(); const t=clock(); jump=t+.71; heart=t+.95; hold=t+1}
function chase(){reset();dir=x>.5?-1:1;dash=clock()+1.75}
star.onclick=chase;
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
    hold=clock()+.35;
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
  let pose=11,lift=0;
  if(drag?.moved){pose=10;lift=h*.08}
  else if(sleep)pose=5;
  else if(jump>now){pose=10;const u=(jump-now)/.71;lift=h*1.74*u*(1-u)}
  else if(heart>now)pose=4;
  else if(now>=hold && !drag && (!reduced.matches||dash>now)){
    const fast=dash>now;
    const distance=h*dt*(fast?2.45:.86);
    x=clamp(x+dir*distance/span);
    step+=distance/h*(fast?4.15:6.6);
    pose=(fast?6:0)+Math.floor(step)%4;
    if(x===1||x===0){dir=x===1?-1:1;if(!fast)hold=now+.72}
  }
  const px=h+x*span;
  const baseline=document.body.dataset.look==='sky'?7:1;
  pet.style.left=px+'px';pet.style.bottom='calc(100% + '+(baseline+lift)+'px)';
  pet.dataset.pose=['walk','walk','walk','walk','happy','nap','run','run','run','run','jump','idle'][pose];
  const [ax,ay]=anchors[pose], scale=256/(pose<6?230:215);
  const left=pose%3*256,top=pose%6<3?0:(pose<6?256:230);
  const height=pose<6?256:(top===0?230:282);
  ctx.resetTransform();ctx.clearRect(0,0,256,256);
  ctx.translate(128,256);ctx.scale(dir*scale,scale);
  ctx.drawImage(sprites[pose<6?0:1],left,top,256,height,left-ax,top-ay,256,height);
  emotion.textContent=heart>now?'♡ ♥ ♡':sleep?'z Z':'';
  starX+=(dir*(dash>now?.80:.62)-starX)*(1-Math.exp(-dt*10));
  star.style.left=(px+starX*h)+'px';
  const phase=reduced.matches?0:Math.sin(now*3.2);
  star.style.bottom='calc(100% + '+(6+h*(.18+.065*phase))+'px)';
  star.style.transform='translateX(-50%) rotate('+(phase*14+Math.max(0,dash-now)*360)+'deg)';
  requestAnimationFrame(tick);
}
layout();Promise.all(sprites.map(img=>img.decode())).then(tick);
