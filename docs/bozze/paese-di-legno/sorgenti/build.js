const fs=require('fs'),R=f=>fs.readFileSync(f,'utf8');let base=R('base.js');const i=base.indexOf("document.title="),j=base.indexOf('const scena=new THREE.Scene(),cam');base=base.slice(0,i)+base.slice(j);
const sez=(c,h,p,id,k)=>`<section class="${c}"><h2>${h}</h2><p>${p}</p><div class="riga ${k}" id="${id}"></div></section>`;
const css='--f:Bitter,Georgia,serif;--bg:#1d4746;--ink:#fff0d6;--dim:#bcd3c8;--pan:#2a5e5b;--lin:#4d8580;--acc:#f0c24d;--sacc:#3a2413;--cielo:#255a58;--rag:6px';
const B=[['parla','Parla'],['paura','Fai paura'],['cambio','Cambia padrone'],['difesa','Difendi'],['costruisci','Costruisci'],['demolisci','Demolisci'],['festa','Fai festa'],['qualita','Cambia qualità']];
fs.writeFileSync('paese.html',`<!DOCTYPE html>
<html lang="it"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>Taitō, paese di legno</title>
<meta name="claude:search" content="Bozza grafica di Taitō: il quartiere come una scatola di giochi di legno. Sulla mappa si provano gli eventi del gioco con pezzi di legno animati; sotto ci sono persone, attività, edifici, opere, stati e isolati.">
<link href="https://fonts.googleapis.com/css2?family=Bitter:wght@400;500;700&display=swap" rel="stylesheet">
<style>
:root{color-scheme:light;${css}}
${R('base.css')}
#ev{display:grid;grid-template-columns:repeat(4,minmax(0,1fr));gap:8px;max-width:900px;margin:auto;padding:4px 16px 4px}#ev button{background:#e9c990;color:#3a2413;border-color:#8f5a30;border-bottom-width:4px;font-weight:500}#ev button:hover{background:#f3d9a8}#ev button:active{border-bottom-width:1px;transform:translateY(3px)}#ev button:disabled{opacity:.55;cursor:default}
select{font:inherit;font-size:16px;min-height:44px;width:100%;max-width:190px;margin-top:6px;padding:4px 6px;color:#3a2413;background:#fff3d9;border:1px solid #8f5a30;border-radius:6px}select:focus-visible{outline:3px solid #2a5e5b;outline-offset:1px}.sceg{padding-top:0}.tasti{display:flex;flex-wrap:wrap;gap:8px}.tasti button{background:#e9c990;color:#3a2413;border-color:#8f5a30;padding:4px 16px}.chiaro+.sceg{margin-top:-20px}#scelte{font-size:15px}@media(max-width:560px){select{font-size:14px;padding:4px 2px}}figcaption span{display:block;font-size:13.5px;font-weight:400;opacity:.8}#dice{max-width:60ch;margin:auto;padding:10px 16px 26px;text-align:center;min-height:5.4em;color:var(--dim)}.nota{padding-bottom:10px}
.chiaro{background:#f1ddb4;color:#3a2413}.medio{background:#d9b47c;color:#2e1a0b}.feltro{background:#2a5e5b;color:#fff0d6}
.riga.g12{grid-template-columns:repeat(3,minmax(0,1fr))}.riga.g6{grid-template-columns:repeat(3,minmax(0,1fr))}.riga.g9{grid-template-columns:repeat(3,minmax(0,1fr))}.riga.g5{grid-template-columns:repeat(2,minmax(0,1fr))}@media(min-width:760px){.riga.g12,.riga.g6{grid-template-columns:repeat(6,minmax(0,1fr))}.riga.g9,.riga.g5{grid-template-columns:repeat(5,minmax(0,1fr))}}
@media(max-width:560px){figcaption{font-size:14px}#ev{gap:6px}#ev button,nav button{font-size:14.5px;line-height:1.15}}
</style></head><body>
<header><h1>Paese di legno</h1><p>Una scatola di giochi di legno. Ogni cosa che succede nel gioco è un pezzo che si posa, si gira o cade.</p></header>
<main id="mid"><canvas id="gl" aria-label="Il quartiere fatto di pezzi di legno"></canvas><div class="fuoco"></div><canvas id="ov"></canvas></main>
<nav><button id="l0">Quartiere</button><button id="l1">Isolato</button><button id="l2">Persone</button><button id="gira">Gira</button></nav>
<p class="nota">Tocca un isolato, poi prova che cosa gli succede:</p>
<div id="ev">${B.map(([k,t])=>`<button data-e="${k}">${t}</button>`).join('')}</div>
<p id="dice" aria-live="polite">È una prova di aspetto: non applica le regole né i costi del gioco.</p>
${sez('chiaro','Le persone','Il corpo ha il colore della parte. Chi non sta con nessuno è laccato di bianco, con una fascia sua. I simboli sono quelli scelti da Tommaso; dal menu se ne possono provare altri, anche sulla mappa.','rp','g12')}
<section class="chiaro sceg"><div class="tasti"><button id="tutti">Le scelte di Tommaso</button><button id="compiti">Solo a compiti e paura</button><button id="copia">Copia le mie scelte</button></div><p id="scelte"></p></section>
${sez('medio','Commercio e artigianato','Tre livelli per ramo, sempre più grandi. Il commercio ha la tenda a righe rosa, l\'artigianato il tetto a denti di sega.','rc','g6')}
${sez('feltro','Gli edifici','Ogni piano è un blocco e il tetto un altro pezzo. Se girando la mappa coprirebbero la gente, il piano di sopra si toglie.','re','g9')}
${sez('chiaro','Le opere del quartiere','Prendono tutto il fondo dell\'isolato e hanno il segno più alto della mappa.','ro','tre')}
${sez('medio','Gli stati di un edificio','Cantieri, chiusure, incendi e sabotaggi si leggono dalla forma, non solo dal colore.','rs','g5')}
${sez('chiaro','Gli isolati','Le assi hanno il mordente di chi controlla l\'isolato, e una bandierina lo ripete.','ri','tre')}
<script src="https://cdnjs.cloudflare.com/ajax/libs/three.js/r128/three.min.js"></script>
<script>
{
${base}
${R('edif.js')}
${R('pl.js')}
${R('p1.js')}
${R('ev.js')}
avvia();
}
</script></body></html>
`);
