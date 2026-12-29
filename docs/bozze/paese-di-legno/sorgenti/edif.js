// ---------- edifici: stesso programma, ogni aspetto lo costruisce a modo suo
const PR={
clinica:{w:1.85,h:.86,d:1.1,t:'piano',m:'bianco',k:'verde',s:'croce',n:4},scuola:{w:1.9,h:.74,d:1,t:'falda',m:'paglia',k:'teal',s:'libro',n:5},sociale:{w:1.75,h:.72,d:1.05,t:'volta',m:'lilla',k:'viola',s:'megafono',n:3},
negozio:{w:1.6,h:.8,d:1.05,t:'piano',m:'crema',k:'rosa',s:'borsa',n:2,tenda:1},mercato:{w:4,h:.82,d:1.15,t:'piano',m:'crema',k:'rosa',s:'carrello',n:8,tenda:1},
officina:{w:1.85,h:.7,d:1.15,t:'denti',nd:3,m:'mattone',k:'acciaio',s:'ingranaggio',n:3,camino:1},bottega:{w:1.15,h:.6,d:.9,t:'denti',nd:1,m:'mattone',k:'acciaio',s:'ingranaggio',n:1},
polizia:{w:1.05,h:.72,d:.85,t:'piano',m:'ferro',k:'scuro',s:'sirena',n:2,scacchi:1},covo:{w:1.6,h:.66,d:1.05,t:'falda',m:'nero',k:'buio',s:'occhio',n:2,chiuso:1}};
const col=n=>ST.grigio?'#'+new THREE.Color(ST.pal[n]).lerp(new THREE.Color('#8b8378'),.62).getHexString():ST.pal[n];
Object.assign(PR,{ambulatorio:{w:1.25,h:.6,d:1,t:'piano',m:'bianco',k:'verde',s:'croce',n:2},mensa:{w:1.7,h:.7,d:1.05,t:'falda',m:'crema',k:'rosso',s:'pentola',n:3},coperto:{w:3.9,h:.8,d:1.1,t:'volta',m:'paglia',k:'teal',s:'carrello',n:7,banchi:1},poli:{w:3.9,h:.8,d:1.15,t:'piano',m:'bianco',k:'verde',s:'croce',n:7,gradini:1}});
SEGNI.pentola=(g,d,c)=>{forma(g,[[-.36,-.38],[.36,-.38],[.4,.12],[-.4,.12]],d,c[0]);forma(g,[[-.46,.16],[.46,.16],[.3,.3],[.08,.34],[.08,.44],[-.08,.44],[-.08,.34],[-.3,.3]],d,c[1],0,0,0,{luce:c.l});for(const s of[-1,1])box(g,.14,.09,d,c[0],s*.47,-.1,0,{sm:0})};
function tetto(g,o,y){const w=o.w,d=o.d,c=col(o.k);
 if(o.t=='piano'){box(g,w+.1,.1,d+.1,c,0,y,0);box(g,w-.06,.04,d-.06,ST.pal.piatto||col('bianco'),0,y+.09,0);return y+.13}
 if(o.t=='falda'){lungoX(g,[[-d/2-.1,0],[d/2+.1,0],[0,.42]],w+.14,c,0,y,0);return y+.36}
 if(o.t=='volta'){const p=[];for(let i=0;i<=10;i++){const a=PI*i/10;p.push([Math.cos(a)*(d/2+.08),Math.sin(a)*.4])}lungoX(g,p,w+.12,c,0,y,0);return y+.36}
 for(let i=0;i<o.nd;i++){const s=w/o.nd,x=-w/2+i*s;forma(g,[[0,0],[s,0],[s,.36]],d,c,x,y,0);box(g,.03,.24,d*.8,col('vetro'),x+s+.004,y+.05,0,{sm:0,luce:ST.notte})}return y+.18}
const tende=(g,o,y)=>{for(const s of[1,-1]){const n=Math.max(5,Math.round(o.w/.22)|1);for(let i=0;i<n;i++)box(g,o.w/n-.002,.045,.34,i%2?col('bianco'):col('rosa'),-o.w/2+(i+.5)*o.w/n,y,s*(o.d/2+.13),{rx:s*.5,sm:0})}};
const finestre=(g,o,y,h)=>{for(let i=0;i<o.n;i++)for(const s of[1,-1]){const x=-o.w/2+(i+.5)*o.w/o.n;if(s>0&&Math.abs(x)<.17&&!o.senzaporta)continue;ST.finestra(g,x,y,s*(o.d/2+.012),Math.min(.3,o.w/o.n*.6),h,o)}};
function comune(g,o){box(g,o.w,o.h,o.d,col(o.m));finestre(g,o,.24,.3);box(g,.26,.5,.05,col(o.k),0,0,o.d/2+.01,{sm:0});if(o.tenda)tende(g,o,o.h*.8);
 if(o.scacchi)for(let r=0;r<2;r++)for(let i=0;i<10;i++)box(g,o.w/10,.08,o.d+.04,(i+r)%2?col('scuro'):col('bianco'),-o.w/2+(i+.5)*o.w/10,.52+r*.08,0,{sm:0});
 if(o.chiuso)for(const x of[-.5,.5])for(const a of[.5,-.5])box(g,.42,.06,.04,col('legno'),x,.36,o.d/2+.04,{rz:a,sm:0});
 const y=tetto(g,o,o.h);if(o.camino){cil(g,.09,.11,.62,col('scuro'),o.w/2-.2,o.h+.1,-.3);cil(g,.12,.12,.09,col('bianco'),o.w/2-.2,o.h+.62,-.3)}ST.insegna(g,o,y)}
function prato(g){box(g,2,.06,1.3,col('prato'),0,0,0,{sm:0})}
const EDIFICI=(corpo=comune)=>{const E={};for(const t in PR)E[t]=g=>corpo(g,{...PR[t],tipo:t});
E.parco=g=>{prato(g);cil(g,.32,.34,.08,col('pietra'),.1,.05,.12);cil(g,.26,.26,.03,col('acqua'),.1,.11,.12,{luce:ST.notte});cil(g,.04,.05,.24,col('bianco'),.1,.12,.12);ST.albero(g,-.7,-.32,1.1);ST.albero(g,.72,-.36,1);ST.albero(g,-.7,.4,.75);box(g,.42,.06,.14,col('legno'),.68,.2,.42,{sm:0});box(g,.42,.15,.04,col('legno'),.68,.24,.35,{sm:0});for(const x of[.54,.82])box(g,.04,.16,.1,col('scuro'),x,.05,.42,{sm:0})};
E.campo=g=>{prato(g);const b=col('bianco'),l=(w,d,x,z)=>box(g,w,.012,d,b,x,.06,z,{sm:0});l(1.8,.03,0,.55);l(1.8,.03,0,-.55);l(.03,1.1,-.9,0);l(.03,1.1,.9,0);l(.03,1.1,0,0);anello(g,.2,.015,b,0,.07,0,{rx:PI/2});for(const s of[-1,1]){for(const z of[-.2,.2])box(g,.04,.32,.04,b,s*.9,.06,z,{sm:0});box(g,.04,.04,.44,b,s*.9,.36,0,{sm:0})}palla(g,.07,b,.25,.12,.1);ST.insegna(g,{tipo:'campo',s:'pallone',k:'prato2',w:1,h:.1,d:1},.35,-.55)};
E.macerie=g=>{const r=caso(9);box(g,1.9,.03,1.25,col('terra'),0,0,0,{sm:0});for(let i=0;i<13;i++)box(g,.14+r()*.3,.08+r()*.16,.12+r()*.2,[col('pietra'),col('mattone'),col('terra2')][i%3],-.75+r()*1.5,.02,-.42+r()*.8,{ry:r()*3,rz:(r()-.5)*.5})};return E};
