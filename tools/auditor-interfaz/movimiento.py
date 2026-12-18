"""Reproductor local. Conserva intervalos medidos y las pausas entre cuadros."""
from collections import defaultdict
import json, re, wave
from pathlib import Path

def generar_movimiento(carpeta):
    base=carpeta/'movimiento'
    ruta=base/'tiempos.tsv'
    if not ruta.is_file(): return set()
    cuadros=defaultdict(list)
    hz=0
    if (base/'mezcla.wav').is_file():
        with wave.open(str(base/'mezcla.wav'),'rb') as audio:
            hz=audio.getframerate()
    for linea in ruta.read_text(encoding='utf-8-sig').splitlines():
        caso,frame,t,pos,nombre=linea.split('\t')
        if not re.fullmatch(r'[\w-]+',caso) or not re.fullmatch(r'\d+\.jpg',nombre): raise ValueError(linea)
        if not (base/nombre).is_file(): raise ValueError(nombre)
        cuadros[caso].append((int(frame),float(t),int(pos)/hz if hz else 0,nombre))
    if not cuadros: return set()
    html="""<!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width">
<title>Black Breath · Movimiento</title><style>
body{background:#171614;color:#ede6d7;margin:3vh auto;padding:0 4vw;max-width:1100px;font:16px/1.5 system-ui}
a,small{color:#edc67d}img{display:block;max-width:100%;max-height:62vh;margin:1rem auto}
button,select{font:inherit;border:1px solid #ad8657;background:#2c231a;color:inherit;padding:.35em .7em;margin:.15em}
input[type=range]{width:100%;accent-color:#edc67d}audio{width:100%;height:35px}
</style><a href="../galeria.html">Volver a la galería</a> · <a href="tiempos.tsv">Tiempos originales</a>
<h1>Movimiento y sonido</h1>
<select aria-label="Vista"></select> <button id="play">Reproducir</button><button id="prev">−1 cuadro</button><button id="next">+1 cuadro</button>
<label><input type="checkbox" id="slow"> Cámara lenta sin audio</label>
<img alt="Cuadro de Unity"><input aria-label="Cuadro" type="range" min="0" value="0">
<small></small><p id="nota"></p><audio controls preload="metadata"></audio>
<p>Se conserva el tiempo real entre imágenes. Los saltos de numeración indican cuadros sin registrar. El audio es la salida interna de Unity en mono. La sincronización es aproximada. El reproductor de audio permite consultar el recorrido completo.</p>
<script>
const tomas=DATOS, q=x=>document.querySelector(x), menu=q('select'), pista=q('audio'), barra=q('[type=range]');
let serie, id, fin;
if(HAYAUDIO)pista.src='mezcla.wav';else pista.hidden=true;
function detener(){cancelAnimationFrame(id);clearTimeout(fin);pista.pause()}
function mostrar(i){
 i=Math.min(serie.length-1,Math.max(0,i));barra.value=i;
 const [n,t,p,nombre]=serie[i];q('img').src=nombre;
 q('small').textContent=(i+1)+' / '+serie.length+' · Cuadro '+n+' · '+Math.round(1000*(t-serie[0][1]))+' ms · Audio '+p.toFixed(2)+' s';
}
function elegir(){
 detener();menu.value=tomas[location.hash.slice(1)]?location.hash.slice(1):Object.keys(tomas)[0];
 serie=tomas[menu.value];barra.max=serie.length-1;
 serie.forEach(r=>{const f=new Image();f.src=r[3]});mostrar(0);
 const omitidos=serie.at(-1)[0]-serie[0][0]+1-serie.length;
 q('#nota').textContent=(omitidos?'Cuadros omitidos en el tramo · '+omitidos:'Numeración continua en este tramo')+(pista.hidden?' · Sin mezcla disponible':'');
}
Object.keys(tomas).forEach(k=>menu.add(new Option(k,k)));
menu.onchange=()=>location.hash=menu.value;window.onhashchange=elegir;
barra.oninput=()=>{detener();mostrar(+barra.value)};
q('#prev').onclick=()=>{detener();mostrar(+barra.value-1)};
q('#next').onclick=()=>{detener();mostrar(+barra.value+1)};
q('#play').onclick=()=>{
 detener();let i=0;const inicio=performance.now(),factor=q('#slow').checked?4:1;
 if(!pista.hidden&&factor===1){pista.currentTime=serie[0][2];pista.play().catch(()=>{});fin=setTimeout(()=>pista.pause(),1000*(serie.at(-1)[2]-serie[0][2])+350)}
 function paso(){
  const t=(performance.now()-inicio)/1000/factor+serie[0][1];
  while(i<serie.length-1&&serie[i+1][1]<=t)i++;
  mostrar(i);if(i<serie.length-1)id=requestAnimationFrame(paso);
 }paso();
};elegir();
</script></html>"""
    (base/'index.html').write_text(html.replace('DATOS',json.dumps(cuadros)).replace('HAYAUDIO',str(bool(hz)).lower()),encoding='utf8')
    return set(cuadros)
