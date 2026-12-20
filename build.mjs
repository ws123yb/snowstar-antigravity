import {readFileSync, writeFileSync} from 'node:fs';

const read = (path, encoding='utf8') => readFileSync(new URL(path, import.meta.url), encoding);
const embedded = name => 'data:image/webp;base64,' + read('art/'+name+'.webp','base64');
const star = read('assets/star.svg').replace(/^.*?<\/title>/s,'').replace(/<\/svg>\s*$/,'');
const css = read('art/scene.css');
const repeat = (count, fn) => Array.from({length:count}, (_,i)=>fn(i)).join('\n');

// In the 1536×1024 drawing, the first four contacts, the jump, and the
// standing pose have different baselines. Anchor each pose to the snow.
const anchors = [[293,437],[777,437],[1286,434],[296,950],[773,918],[1280,951]];
const poses = repeat(80, i=>{
  const tick = i%40;
  const frame = tick >= 28 ? 5 : tick >= 8 && tick < 16 ? 4 : tick%4;
  const [x,y] = anchors[frame];
  return `  ${i*1.25}%{transform:translate(-${x}px,-${y}px)}`;
});
let state = 734090;
function random() {
  state = (Math.imul(1664525,state)+1013904223) >>> 0;
  return state/4294967296;
}
const pct = () => (random()*100).toFixed(2)+'%';
const snow = repeat(68, i=>{
  const speed = [8,12,16,24][i%4];
  const radius = (2.2-i%4*.47+random()*.25).toFixed(2);
  const delay = -(random()*speed).toFixed(2);
  return `<circle class="flake" cx="${pct()}" cy="0" r="${radius}" fill="#f6f9ff" opacity="${(.78-i%4*.14).toFixed(2)}" style="animation-duration:${speed}s;animation-delay:${delay}s"/>`;
});
const stars = repeat(26,i=>`<circle class="twinkle" r="${i%3===0?1.45:.9}" fill="#ffecd3" cx="${pct()}" cy="${pct()}" style="animation-delay:-${(i*.93).toFixed(2)}s"/>`);
const sky = `<image width="100%" height="100%" preserveAspectRatio="none" href="${embedded('sky')}"/>
${stars}
${snow}`;

const snowPath = repeat(156, i => `L${i*5+12} ${(random()*2-2+Math.sin(i*.4)*.7).toFixed(1)}`);
const ledge = `<g class="ledge">
  <svg width="88%" height="12" y="-5" viewBox="0 -5 800 12" preserveAspectRatio="none">
    <path d="M0 5Q8 0 12 0 ${snowPath} Q797 1 800 5Z" fill="#f3f8ff"/>
    <path d="M8 5Q410 3 794 5" fill="none" stroke="#afd7ff" stroke-width="1.5" opacity=".6"/>
  </svg>
</g>`;
const flecks = repeat(7,i=>`<circle class="dust" cx="${-80+Math.round(random()*74)}" cy="${-Math.round(random()*9)}" r="${i%3+2}" style="animation-delay:-${.055*i}s"/>`);
const cast = `<defs><clipPath id="cell"><rect x="-239" y="-476" width="462" height="480"/></clipPath></defs>
${ledge}
<g class="route">
  <g class="face">
    <g class="leap"><g class="scale">
      <g clip-path="url(#cell)">
        <image class="sheet" width="1536" height="1024" href="${embedded('motion')}"/>
      </g>
    </g></g>
    <g class="scale">
      <g class="friend"><g transform="scale(1.22)">${star}</g></g>
      <g class="kicks" fill="white">${flecks}</g>
    </g>
  </g>
</g>`;

for (const [name,layers] of Object.entries({sky,runner:cast,home:sky+'\n'+cast})) {
  const svg = `<svg xmlns="http://www.w3.org/2000/svg" width="100%" height="100%" class="${name}">
<title>Snowstar · ${name}</title>
<style>${css}
@keyframes poses {
${poses}
}
</style>
${layers}
</svg>\n`;
  if (Buffer.byteLength(svg)>512*1024) throw new Error(name+' exceeds the app limit');
  writeFileSync(new URL('assets/'+name+'.svg',import.meta.url),svg);
}
