import {readFileSync,writeFileSync} from 'node:fs';

// The App owns the wallpaper; only the Windows companion draws the character.
const image=readFileSync(new URL('art/sky.webp',import.meta.url),'base64');
let state=734090;
function random() {
  state=(Math.imul(1664525,state)+1013904223)>>>0;
  return state/4294967296;
}
const pct=()=> (random()*100).toFixed(2)+'%';
const snow=Array.from({length:68},(_,i)=>{
  const speed=[8,12,16,24][i%4];
  const radius=(2.1-i%4*.47+random()*.25).toFixed(2);
  const delay=-(random()*speed).toFixed(2);
  const x=pct(), center=+x.slice(0,-1)>20 && +x.slice(0,-1)<80;
  const opacity=((.8-i%4*.14)*(center?.46:1)).toFixed(2);
  return `<circle class="flake" cx="${x}" r="${radius}" fill="#f6f9ff" opacity="${opacity}" style="animation-duration:${speed}s;animation-delay:${delay}s"/>`;
});
const stars=Array.from({length:26},(_,i)=>
  `<circle class="twinkle" r="${i%3===0?1.45:.9}" fill="#ffecd3" cx="${pct()}" cy="${pct()}" style="animation-delay:-${(i*.93).toFixed(2)}s"/>`);
const svg=`<svg xmlns="http://www.w3.org/2000/svg" width="100%" height="100%">
<title>Snowstar · Midnight</title>
<style>
@media(prefers-reduced-motion:no-preference) {
  .flake {animation:fall 12s linear infinite}
  .twinkle {animation:glow 2.8s ease-in-out infinite alternate}
}
@media(prefers-reduced-motion:reduce){.flake{display:none}}
@keyframes fall {from{transform:translate(-2vw,-8vh)}to{transform:translate(2vw,106vh)}}
@keyframes glow {from{opacity:.20}to{opacity:.95}}
</style>
<image width="100%" height="100%" preserveAspectRatio="none" href="data:image/webp;base64,${image}"/>
${stars.join('\n')}
${snow.join('\n')}
</svg>\n`;
if(Buffer.byteLength(svg)>512*1024) throw new Error('Wallpaper exceeds the app limit');
writeFileSync(new URL('assets/sky.svg',import.meta.url),svg);
