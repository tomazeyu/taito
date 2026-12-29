// ---------- strumenti comuni ai cinque aspetti
const $=i=>document.getElementById(i),calm=matchMedia('(prefers-reduced-motion:reduce)').matches,PI=Math.PI;
const caso=s=>()=>(s=(s*16807)%2147483647)/2147483647;
const V2=(x,y)=>new THREE.Vector2(x,y),segna=new THREE.MeshBasicMaterial();
const pezzo=(g,geo,c,x=0,y=0,z=0,o={})=>{const m=new THREE.Mesh(geo,segna);m.position.set(x,y,z);if(o.rx||o.ry||o.rz)m.rotation.set(o.rx||0,o.ry||0,o.rz||0);if(o.s)m.scale.set(...o.s);m.userData={c,luce:o.luce,nb:o.nb};g.add(m);return m};
const cacheG={};
function geoBox(w,h,d,sm){const k=[w,h,d,sm].map(n=>n.toFixed(3)).join();if(cacheG[k])return cacheG[k];let g;if(!sm)g=new THREE.BoxGeometry(w,h,d).translate(0,h/2,0);else{const r=Math.min(sm,w/2.2,h/2.2,d/2.2),s=new THREE.Shape(),a=w/2-r,b=d/2-r;s.moveTo(-a,-b);s.lineTo(a,-b);s.lineTo(a,b);s.lineTo(-a,b);g=new THREE.ExtrudeGeometry(s,{depth:h-2*r,bevelThickness:r,bevelSize:r,bevelSegments:2,curveSegments:1});g.rotateX(-PI/2);g.translate(0,r,0)}return cacheG[k]=g}
const box=(g,w,h,d,c,x,y,z,o={})=>pezzo(g,geoBox(w,h,d,o.sm??ST.smusso??0),c,x,y,z,o);
const cil=(g,r1,r2,h,c,x,y,z,o={})=>pezzo(g,new THREE.CylinderGeometry(r1,r2,h,o.n||16).translate(0,h/2,0),c,x,y,z,o);
const palla=(g,r,c,x,y,z,o={})=>pezzo(g,new THREE.SphereGeometry(r,o.n||12,o.m||9),c,x,y,z,o);
const forma=(g,pts,dp,c,x,y,z,o={})=>{const s=Array.isArray(pts)?new THREE.Shape(pts.map(p=>V2(...p))):pts;return pezzo(g,new THREE.ExtrudeGeometry(s,{depth:dp,bevelEnabled:false,curveSegments:8}).translate(0,0,-dp/2),c,x,y,z,o)};
// profilo (z,y) tirato lungo x
const lungoX=(g,pts,w,c,x,y,z,o={})=>forma(g,pts.map(([a,b])=>[-a,b]),w,c,x,y,z,{...o,ry:PI/2});
const tornio=(g,pts,c,x,y,z,o={})=>pezzo(g,new THREE.LatheGeometry(pts.map(p=>V2(...p)),o.n||16,o.da||0,o.a||PI*2),c,x,y,z,o);
const anello=(g,r,t,c,x,y,z,o={})=>pezzo(g,new THREE.TorusGeometry(r,t,8,20,o.arco||PI*2),c,x,y,z,o);
const guarda=(g,x,y,z)=>{const f=new THREE.Group();f.position.set(x,y,z);f.userData.guarda=1;g.add(f);return f};
// tutti i pezzi di un gruppo in una o due forme sole, con il colore nei vertici
function unisci(g){const facce=[];g.updateMatrixWorld(true);g.traverse(o=>{if(o!==g&&o.userData.guarda)facce.push(o)});const out=new THREE.Group(),dentro=o=>{for(let p=o.parent;p&&p!==g;p=p.parent)if(p.userData.guarda)return true;return false};
 const fai=(rad,filtro)=>{const inv=new THREE.Matrix4().copy(rad.matrixWorld).invert(),b={f:[],l:[]};rad.traverse(o=>{if(o.isMesh&&filtro(o))(o.userData.luce?b.l:b.f).push(o)});const r=[];for(const k in b){if(!b[k].length)continue;const P=[],N=[],C=[],Q=[];for(const o of b[k]){let q=o.geometry.index?o.geometry.toNonIndexed():o.geometry.clone();q.applyMatrix4(new THREE.Matrix4().multiplyMatrices(inv,o.matrixWorld));const p=q.attributes.position.array,n=q.attributes.normal.array,c=new THREE.Color(o.userData.c),som={};const key=i=>Math.round(p[i]*500)+','+Math.round(p[i+1]*500)+','+Math.round(p[i+2]*500);for(let i=0;i<p.length;i+=3){const s=som[key(i)]=som[key(i)]||[0,0,0];s[0]+=n[i];s[1]+=n[i+1];s[2]+=n[i+2]}for(let i=0;i<p.length;i+=3){P.push(p[i],p[i+1],p[i+2]);N.push(n[i],n[i+1],n[i+2]);C.push(c.r,c.g,c.b);const s=som[key(i)],l=o.userData.nb?1e9:Math.hypot(...s)||1;Q.push(s[0]/l,s[1]/l,s[2]/l)}}
  const q=new THREE.BufferGeometry();q.setAttribute('position',new THREE.Float32BufferAttribute(P,3));q.setAttribute('normal',new THREE.Float32BufferAttribute(N,3));q.setAttribute('color',new THREE.Float32BufferAttribute(C,3));q.setAttribute('nn',new THREE.Float32BufferAttribute(Q,3));r.push([q,k])}return r};
 out.userData.parti=fai(g,o=>!dentro(o));out.userData.facce=facce.map(f=>{const w=new THREE.Vector3().setFromMatrixPosition(new THREE.Matrix4().multiplyMatrices(new THREE.Matrix4().copy(g.matrixWorld).invert(),f.matrixWorld));f.rotation.set(0,0,0);f.updateMatrixWorld(true);const pz=fai(f,()=>true);for(const[q]of pz)q.translate(0,w.y,0);w.y=0;return[w,pz]});return out.userData}
function posa(u,ombra=true){const g=new THREE.Group(),metti=(rad,parti)=>{for(const[q,k]of parti){const m=new THREE.Mesh(q,k=='l'?ST.mLuce:ST.mFisso);m.castShadow=ombra&&k!='l';m.receiveShadow=k!='l';rad.add(m);if(ST.mBordo&&k!='l'){const b=new THREE.Mesh(q,ST.mBordo);b.userData.bordo=1;rad.add(b)}}};metti(g,u.parti);for(const[w,p]of u.facce){const f=new THREE.Group();f.position.copy(w);f.userData.guarda=1;metti(f,p);g.add(f)}return g}
const bordo=(c,s)=>new THREE.ShaderMaterial({side:THREE.BackSide,uniforms:{c:{value:new THREE.Color(c)},s:{value:s}},vertexShader:'attribute vec3 nn;uniform float s;void main(){gl_Position=projectionMatrix*modelViewMatrix*vec4(position+nn*s,1.);}',fragmentShader:'uniform vec3 c;void main(){gl_FragColor=vec4(c,1.);}'});
const tela=(w,h,f)=>{const c=document.createElement('canvas');c.width=w;c.height=h;f(c.getContext('2d'),w,h);const t=new THREE.CanvasTexture(c);t.wrapS=t.wrapT=THREE.RepeatWrapping;t.anisotropy=8;return t};
// segni piatti, uguali per tutti gli aspetti: larghi circa 1
const cerchio=(r,x=0,y=0)=>{const s=new THREE.Shape();s.absarc(x,y,r,0,PI*2);return s};
const SEGNI={
croce:(g,d,c)=>forma(g,[[-.17,-.5],[.17,-.5],[.17,-.17],[.5,-.17],[.5,.17],[.17,.17],[.17,.5],[-.17,.5],[-.17,.17],[-.5,.17],[-.5,-.17],[-.17,-.17]],d,c[0]),
borsa(g,d,c){forma(g,[[-.42,-.45],[.42,-.45],[.36,.2],[-.36,.2]],d,c[0]);anello(g,.19,.05,c[1],0,.2,0,{arco:PI,luce:c.l})},
carrello(g,d,c){forma(g,[[-.4,.32],[.52,.32],[.38,-.18],[-.26,-.18]],d,c[0]);box(g,.3,.09,d,c[1],-.5,.34,0,{sm:0,luce:c.l});for(const x of[-.16,.28])forma(g,cerchio(.1),d,c[1],x,-.38,0,{luce:c.l})},
ingranaggio(g,d,c){const p=[];for(let i=0;i<32;i++){const a=i/32*PI*2,r=i%4<2?.5:.37;p.push([Math.cos(a)*r,Math.sin(a)*r])}const s=new THREE.Shape(p.map(q=>V2(...q))),h=new THREE.Path();h.absarc(0,0,.16,0,PI*2);s.holes.push(h);forma(g,s,d,c[0])},
libro(g,d,c){forma(g,[[-.52,-.3],[0,-.4],[0,.26],[-.52,.38]],d,c[0]);forma(g,[[.52,-.3],[0,-.4],[0,.26],[.52,.38]],d,c[1],0,0,0,{luce:c.l})},
sirena(g,d,c){forma(g,[[-.36,-.12],[.36,-.12],[.26,.3],[.1,.42],[-.1,.42],[-.26,.3]],d,c[0]);forma(g,[[-.48,-.36],[.48,-.36],[.48,-.16],[-.48,-.16]],d,c[1],0,0,0,{luce:c.l})},
megafono(g,d,c){forma(g,[[-.46,-.12],[-.12,-.14],[.34,-.42],[.34,.42],[-.12,.16],[-.46,.14]],d,c[0]);forma(g,[[-.26,-.16],[-.1,-.16],[-.06,-.48],[-.22,-.48]],d,c[1],0,0,0,{luce:c.l});forma(g,[[.42,-.12],[.5,-.12],[.5,.14],[.42,.14]],d,c[1],0,0,0,{luce:c.l})},
occhio(g,d,c){const s=new THREE.Shape();s.moveTo(-.55,0);s.quadraticCurveTo(0,.62,.55,0);s.quadraticCurveTo(0,-.62,-.55,0);forma(g,s,d,c[0]);forma(g,cerchio(.17),d*1.3,c[1],0,0,0,{luce:c.l})},
pallone(g,d,c){forma(g,cerchio(.42),d,c[0]);const p=[];for(let i=0;i<5;i++)p.push([Math.sin(i*1.2566)*.19,Math.cos(i*1.2566)*.19]);forma(g,p,d*1.2,c[1],0,0,0,{luce:c.l})}};
const segno=(g,n,s,d,c,x,y,z,luce)=>{const f=guarda(g,x,y,z),q=new THREE.Group();q.scale.setScalar(s);f.add(q);const cc=[...c];cc.l=luce;SEGNI[n](q,d,cc);if(luce)q.children.forEach(m=>m.userData.luce=1);return f};
// ---------- la stessa situazione per tutti: settimana 30
// isolato: padrone, aspetto, persone, edifici. s segue te, M militante, p si piega a te, w lavora per te, d diviso, n nessuno, S segue la banda, P si piega alla banda
const DATI=[[0,'curato','MsMssssMssn',[['parco','A'],['clinica','B']]],[0,'normale','yMsssnsnsnn',[['scuola','A'],['sociale','B']]],[null,'normale','nnsnngnnnncn',[['negozio','A']]],[0,'normale','wwwwsnspsnsnn',[['officina','A'],['parco','B']]],[null,'normale','sdnPsnnPndnn',[['negozio','A'],['polizia','B']]],[0,'curato','wwwwwssnssnn',[['mercato','AB']]],[null,'trascurato','nnnnPnnnsnn',[['macerie','A'],['bottega','B']]],[1,'trascurato','SPPPPSPPiPPn',[['covo','A'],['negozio','B']]],[1,'normale','PSPPSPPPPPnPP',[['campo','A'],['negozio','B']]]];
const KIND={n:{c:'n'},s:{c:'tu'},M:{c:'tu',mil:1},p:{c:'tuP',paura:1},w:{c:'n',lav:1},d:{c:'tu',div:1},S:{c:'riv'},P:{c:'rivP',paura:1},c:{c:'n',cli:1},g:{c:'n',ges:1},y:{c:'tu',fas:1},i:{c:'riv',inf:1},U:{c:'riv',uomo:1}};
const PASSO=5.5,LOTTO={A:[-1.1,-1.42],B:[1.1,-1.42],AB:[0,-1.42]},bc=i=>[(i%3-1)*PASSO,((i/3|0)-1)*PASSO];
const NOMI={parco:'Parco',clinica:'Clinica',scuola:'Scuola',sociale:'Centro sociale',negozio:'Negozio',officina:'Officina',bottega:'Bottega',mercato:'Supermercato',polizia:'Posto di polizia',covo:'Covo della banda',campo:'Campo sportivo',macerie:'Macerie',mensa:'Mensa'};
const cE={},cP={};
const edificio=t=>posa(cE[t]=cE[t]||(()=>{const g=new THREE.Group();ST.E[t](g);return unisci(g)})());
const persona=(k,v)=>{v%=12;const c=k+v;const m=posa(cP[c]=cP[c]||(()=>{const g=new THREE.Group();ST.persona(g,KIND[k],v);return unisci(g)})());m.traverse(o=>o.userData.guarda=0);m.userData.guarda=1;return m};
function posti(n){const righe=[5,Math.ceil((n-5)/2),Math.floor((n-5)/2)],o=[];righe.forEach((m,r)=>{for(let c=0;c<m;c++)o.push([-1.95+(c+.5)*3.9/m,.02+r*.84])});return o}
const spegni=o0=>o0.traverse(o=>{const a=o.geometry&&!o.userData.bordo&&o.geometry.attributes.color;if(!a||a.sp)return;a.sp=1;for(let q=0;q<a.count;q++){const R=a.getX(q),G=a.getY(q),B=a.getZ(q),l=R*.3+G*.55+B*.15,f=.7;a.setXYZ(q,(l+(R-l)*.5)*f,(l+(G-l)*.5)*f,(l+(B-l)*.5)*f)}});
const fatto=f=>{const g=new THREE.Group();f(g);return posa(unisci(g),true)};
function rifaiSuolo(b){if(b.suolo)b.g.remove(b.suolo,b.orna);b.suolo=fatto(g=>ST.blocco(g,b));b.orna=fatto(g=>ST.orna(g,b));if(b.asp=='trascurato')spegni(b.suolo);b.g.add(b.suolo,b.orna)}
function mettiEd(b,t,p){const e=edificio(t);e.position.set(LOTTO[p][0],.3,LOTTO[p][1]);e.userData.ed=t;e.userData.p=p;if(ST.E[t+'_b']){const lo=edificio(t+'_b');e.userData.hi=[...e.children];e.userData.lo=lo;lo.visible=!!ST.u;e.userData.hi.forEach(m=>m.visible=!ST.u);e.add(lo)}b.g.add(e);b.ee.push(e);return e}
function mettiPers(b,j,k){const v=b.pp[j],p=persona(k,(b.i*5+j*7)%12);p.position.set(b.pos[j][0],.3,b.pos[j][1]);Object.assign(p.userData,{k,b,j,ph:v?v.userData.ph:b.pos[j][2]});p.scale.setScalar(ST.scala||1);if(v)b.g.remove(v);b.g.add(p);b.pp[j]=p;b.st=b.pp.map(q=>q.userData.k);return p}
function isolato(i,[own,asp,st,ed],scena){const r=caso(i*97+13),b={i,own,asp,st,g:new THREE.Group(),pp:[],ee:[],pos:[]};rifaiSuolo(b);for(const[t,p]of ed)mettiEd(b,t,p);
 b.pos=posti(st.length).map(([x,z])=>[x+(r()-.5)*.16,z+(r()-.5)*.14,r()*6]);[...st].forEach((_,j)=>mettiPers(b,j,st.length%7==0?st[j]:st[(j*7)%st.length]));scena.add(b.g);return b}
// ---------- pagina
function avvia(){
document.title='Taitō, '+ST.nome;
document.body.innerHTML=`<header><h1>${ST.nome}</h1><p>${ST.idea}</p></header>
<main id="mid"><canvas id="gl" aria-label="Il quartiere nell'aspetto ${ST.nome}"></canvas><canvas id="ov"></canvas></main>
<nav><button id="l0">Quartiere</button><button id="l1">Isolato</button><button id="l2">Persone</button><button id="gira">Gira</button></nav>
<p class="nota">Tocca un isolato per avvicinarti. Settimana 30 di una partita d'esempio, uguale nei cinque aspetti.</p>
<section class="gente"><h2>Le persone</h2><p>${ST.tP}</p><div class="riga" id="rp"></div></section>
<section class="case"><h2>Gli edifici</h2><p>${ST.tE}</p><div class="riga" id="re"></div></section>
<section class="isol"><h2>Gli isolati</h2><p>${ST.tI}</p><div class="riga tre" id="ri"></div></section>
<section class="fine"><h2>Se lo scegli</h2><dl><div><dt>Che cosa guadagni</dt><dd>${ST.pro}</dd></div><div><dt>Che cosa perdi</dt><dd>${ST.contro}</dd></div><div><dt>Rifarlo in Unity</dt><dd>${ST.unity}</dd></div></dl><div class="altri">${ALTRI.map((a,i)=>a[1]?`<a href="${a[1]}"${a[0]==ST.nome?' aria-current="page"':''}>${a[0]}</a>`:'').join('')}</div></section>`;
const scena=new THREE.Scene(),cam=new THREE.OrthographicCamera(-1,1,1,-1,.1,300),ren=new THREE.WebGLRenderer({canvas:$('gl'),antialias:true,alpha:true,preserveDrawingBuffer:true});
ren.shadowMap.enabled=true;ren.shadowMap.type=THREE.PCFSoftShadowMap;ren.shadowMap.autoUpdate=false;
const sole=ST.luci(scena);if(sole){sole.castShadow=true;sole.shadow.mapSize.setScalar(innerWidth>700?4096:2048);Object.assign(sole.shadow.camera,{left:-15,right:15,top:15,bottom:-15,near:1,far:60});sole.shadow.bias=-.0012;sole.shadow.normalBias=.03;sole.shadow.radius=ST.morbida||2}
const tr=new THREE.Group();ST.terra(tr,caso(41));scena.add(posa(unisci(tr)));if(ST.extra)scena.add(ST.extra());if(ST.tavolo)scena.add(ST.tavolo());if(ST.amb)scena.environment=ambiente(ren);
const BB=DATI.map((d,i)=>{const b=isolato(i,d,scena);const[x,z]=bc(i);b.x=x;b.z=z;b.g.position.set(x,0,z);return b});
const facce=[],pers=[];scena.traverse(o=>{if(o.userData.guarda)facce.push(o);if(o.userData.k)pers.push(o)});
const S={liv:0,b:2,yaw:0,ay:0,x:0,y:0,z:0,k:0},cx=$('ov').getContext('2d');let W,H,sporca=true;
const meta=()=>{const b=BB[S.b],K=S.liv==0?Math.min(W/(ST.largo||26.2),(H-34)/((ST.largo||26.2)*.565)):S.liv==1?Math.min(W/7.6,H/5.6):Math.min(W/3.6,H/2.9);return S.liv==0?[0,.3,0,K]:S.liv==1?[b.x,.45,b.z,K]:[b.x-.5,.75,b.z+.95,K]};
const mira=(c,yaw,w,h,k,x,y,z)=>{c.left=-w/2/k;c.right=w/2/k;c.top=h/2/k;c.bottom=-h/2/k;const a=-PI/4+yaw,e=PI/6;c.position.set(x+Math.sin(a)*70*Math.cos(e),y+70*Math.sin(e),z+Math.cos(a)*70*Math.cos(e));c.lookAt(x,y,z);c.updateProjectionMatrix();c.updateMatrixWorld()};
const v3=new THREE.Vector3(),pr=(x,y,z)=>{v3.set(x,y,z).project(cam);return[(v3.x+1)*W/2,(1-v3.y)*H/2]};
function targhe(){const ov=$('ov'),dp=Math.min(2,devicePixelRatio||1);if(ov.width!=(W*dp|0)||ov.height!=(H*dp|0)){ov.width=W*dp;ov.height=H*dp}cx.setTransform(dp,0,0,dp,0,0);cx.clearRect(0,0,W,H);if(S.liv==2)return;const T=ST.targa;for(const b of BB){const p=[[-1,-1],[1,-1],[1,1],[-1,1]].map(([a,d])=>pr(b.x+a*2.42,0,b.z+d*2.42)).sort((p,q)=>q[1]-p[1])[0],g=W>620||S.liv,w=g?84:44,h=g?24:16,x=p[0]-w/2,y=p[1]-h/2,n=b.st.length,t=[...b.st].filter(k=>'sMpwy'.includes(k)).length,r=[...b.st].filter(k=>'SP'.includes(k)).length;cx.beginPath();cx.roundRect(x,y,w,h,T.r);cx.fillStyle=T.fondo;cx.fill();cx.lineWidth=T.l||1.5;cx.strokeStyle=b.own===0?ST.C.tu:b.own===1?ST.C.riv:T.bordo;cx.stroke();cx.fillStyle=T.testo;cx.font=`700 ${g?14:11}px ${ST.font}`;cx.textAlign='left';cx.fillText(b.i,x+(g?7:5),y+h/2+(g?5:4));const bx=x+(g?22:15),bw=w-(g?30:20),bh=g?7:5,by=y+h/2-bh/2;cx.fillStyle=T.vuoto;cx.fillRect(bx,by,bw,bh);cx.fillStyle=ST.C.tu;cx.fillRect(bx,by,bw*t/n,bh);cx.fillStyle=ST.C.riv;cx.fillRect(bx+bw-bw*r/n,by,bw*r/n,bh)}}
function dipingi(){const r=$('mid').getBoundingClientRect();W=r.width;H=r.height;if(!W)return;const m=meta();if(!S.k||calm||window.FERMO)[S.x,S.y,S.z,S.k]=m;
 mira(cam,S.ay,W,H,S.k,S.x,S.y,S.z);facce.forEach(o=>o.rotation.y=-PI/4+S.ay+(o.userData.gi||0));
 if(sole&&sole.userData.a!==S.ay){sole.userData.a=S.ay;sole.position.set(...ST.sole).applyAxisAngle(new THREE.Vector3(0,1,0),S.ay);sporca=true}
 if(ST.vista)ST.vista(BB,((Math.round(S.yaw/(PI/2))%4)+4)%4);
 if(sporca){ren.shadowMap.needsUpdate=true;sporca=false}ren.setPixelRatio(Math.min(2,devicePixelRatio||1));ren.setSize(W,H,false);ren.render(scena,cam);targhe()}
const premi=()=>[0,1,2].forEach(i=>$('l'+i).setAttribute('aria-pressed',S.liv==i));
[0,1,2].forEach(i=>$('l'+i).onclick=()=>{S.liv=i;premi();dipingi()});$('gira').onclick=()=>{S.yaw+=PI/2;if(calm||window.FERMO){S.ay=S.yaw;dipingi()}};
const ray=new THREE.Raycaster();$('gl').onclick=e=>{const r=$('gl').getBoundingClientRect();ray.setFromCamera({x:(e.clientX-r.left)/r.width*2-1,y:1-(e.clientY-r.top)/r.height*2},cam);const o=ray.ray,t=(.5-o.origin.y)/o.direction.y,x=o.origin.x+o.direction.x*t,z=o.origin.z+o.direction.z*t,b=BB.find(b=>Math.abs(b.x-x)<2.7&&Math.abs(b.z-z)<2.7);if(b){S.liv=S.liv&&b.i==S.b?0:1;S.b=b.i;premi();dipingi()}};
premi();dipingi();const oss=new ResizeObserver(dipingi);oss.observe($('mid'));if(document.fonts)document.fonts.ready.then(dipingi);
let vis=true,ultimo=0;const io=new IntersectionObserver(e=>vis=e[0].isIntersecting);io.observe($('mid'));
const giro=t=>{requestAnimationFrame(giro);if(!vis||t-ultimo<30)return;const dt=Math.min(.1,(t-ultimo)/1e3);ultimo=t;const m=meta(),u=Math.min(1,dt*6);S.x+=(m[0]-S.x)*u;S.y+=(m[1]-S.y)*u;S.z+=(m[2]-S.z)*u;S.k*=Math.pow(m[3]/S.k,u);if(Math.abs(S.yaw-S.ay)>.002){S.ay+=(S.yaw-S.ay)*u;if(Math.abs(S.yaw-S.ay)<.002)S.ay=S.yaw}
 for(const p of pers){const q=t/1e3+p.userData.ph;p.position.y=.3+(p.userData.su||0)+('P'==p.userData.k?0:Math.max(0,Math.sin(q*1.6))*.035);}if(EV.passo(dt))sporca=true;dipingi()};// ---------- disegni sotto la mappa
const r2=new THREE.WebGLRenderer({antialias:true,alpha:true,preserveDrawingBuffer:true});r2.shadowMap.enabled=true;r2.shadowMap.type=THREE.PCFSoftShadowMap;
const foto=(dove,nome,w,h,un,y,f,sotto)=>{const s=new THREE.Scene(),l=ST.luci(s);if(ST.amb)s.environment=ambiente(r2);if(l){l.position.set(...ST.sole);l.castShadow=true;l.shadow.mapSize.set(1024,1024);Object.assign(l.shadow.camera,{left:-un,right:un,top:un,bottom:-un,near:1,far:60});l.shadow.normalBias=.03;l.shadow.bias=-.001}f(s);const p=new THREE.Mesh(new THREE.PlaneGeometry(60,60),new THREE.ShadowMaterial({opacity:.22}));p.rotation.x=-PI/2;p.receiveShadow=true;if(l)s.add(p);s.traverse(o=>{if(o.userData.guarda)o.rotation.y=-PI/4});const c=new THREE.OrthographicCamera(-1,1,1,-1,.1,200);mira(c,0,w,h,w/un,0,y,0);r2.setSize(w,h,false);r2.render(s,c);const fig=document.createElement('figure'),cv=document.createElement('canvas');cv.width=w;cv.height=h;cv.getContext('2d').drawImage(r2.domElement,0,0);fig.append(cv);const k=document.createElement('figcaption');k.textContent=nome;if(sotto){const e=document.createElement('span');e.textContent=sotto;k.append(e)}fig.append(k);(dove.append?dove:$(dove)).append(fig)};
const EV=eventi({S,BB,scena,premi,dipingi:()=>{sporca=true;dipingi()},raccogli(){facce.length=pers.length=0;scena.traverse(o=>{if(o.userData.guarda)facce.push(o);if(o.userData.k)pers.push(o)});sporca=true}});window.EV=EV;
const coda=[];TAVOLE(foto,coda);PERSONAGGI(foto,coda,{BB,raccogli(){facce.length=pers.length=0;scena.traverse(o=>{if(o.userData.guarda)facce.push(o);if(o.userData.k)pers.push(o)});sporca=true;dipingi()}});const smaltisci=()=>{const f=coda.shift();if(f){f();setTimeout(smaltisci,window.FERMO?0:12)}else window.PRONTO=1};smaltisci();
if(!calm&&!window.FERMO)requestAnimationFrame(giro);window.PROVA={S,dipingi,scena,cam,ren,BB,pers,mira};
}
