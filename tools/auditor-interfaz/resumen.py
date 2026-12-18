"""Reúne los dos lotes sin modificar los dictámenes ni los archivos del juego."""
from collections import Counter
from pathlib import Path
from html import escape
from auditar import ROOT, cargar, ruta, emisiones
import array, base64, hashlib, io, math, sys, wave

def muestras():
    firmas=set()
    for nombre,ganancia in [('Roce',.36),('Pulso',.64),('Cierre',.64)]:
        original=(ROOT/'Assets'/'Resources'/'Ascua'/(nombre+'.wav')).read_bytes()
        with wave.open(io.BytesIO(original)) as f:
            if f.getsampwidth()!=2: raise ValueError('Verificar profundidad PCM de '+nombre)
            pcm=array.array('h',f.readframes(f.getnframes()))
            if sys.byteorder=='big': pcm.byteswap()
            ms=round(f.getnframes()*1000/f.getframerate())
            canales,hz=f.getnchannels(),f.getframerate()
        firma=hashlib.sha256(pcm.tobytes()).hexdigest()
        if not pcm or not any(pcm) or firma in firmas: raise ValueError('Clip vacío o repetido · '+nombre)
        firmas.add(firma)
        pico=max(map(abs,pcm))
        if pico>=32767: raise ValueError('Revisar saturación de '+nombre)
        nivel=20*math.log10(ganancia*pico/32768)
        # Generar una referencia que sólo aplica la ganancia del gesto.
        salida=io.BytesIO()
        with wave.open(salida,'wb') as f:
            f.setparams((canales,2,hz,0,'NONE','not compressed'))
            datos=array.array('h',(round(x*ganancia) for x in pcm))
            if sys.byteorder=='big': datos.byteswap()
            f.writeframes(datos.tobytes())
        yield nombre,ms,nivel,base64.b64encode(salida.getvalue()).decode('ascii')

def historial(informe):
    previo=informe.get('anterior')
    vistos={informe['lote']}
    while previo and previo not in vistos:
        vistos.add(previo)
        p=ruta(previo)
        if not (p/'informe.json').is_file() or not (p/'galeria.html').is_file(): break
        datos=cargar(p/'informe.json')
        if datos.get('modo')!=informe['modo'] or datos.get('lote')!=previo: break
        enlaces=[f'<li><a href="{escape(previo)}/galeria.html#v{i}">{escape(d["caso"])}</a> · {escape(d["dictamen"])}</li>'
                 for i,d in enumerate(datos['vistas']) if d.get('correccion_verificada') and d.get('dictamen')]
        if enlaces:
            yield f'<details><summary>{escape(previo)} · {len(enlaces)} correcciones verificadas entonces</summary><ul>{"".join(enlaces)}</ul></details>'
        previo=datos.get('anterior')

def generar(menu,campania):
    secciones=[]
    tareas={}
    revalidadas=[]
    conteo=Counter()
    for lote,modo,titulo in [(menu,'menu','Portada y opciones'),(campania,'integral','Campaña')]:
        p=ruta(lote)
        informe=cargar(p/'informe.json')
        if informe['modo']!=modo or informe['recorrido']!='FINALIZADO' or emisiones(p)!=informe['audio']:
            raise ValueError('Revisar integridad del lote '+lote)
        a=informe['audio']
        vistas=informe['vistas']
        estados=Counter(d['estado'] for d in vistas)
        conteo.update(estados)
        activas=a['activos']
        botones=sum(d.get('sonidos',{}).get('controles',0) for d in vistas)
        revisar=sum(len(d.get('sonidos',{}).get('pendientes',[])) for d in vistas)
        pendientes=set()
        for i,d in enumerate(vistas):
            if d.get('correccion_verificada') and d.get('revalidar') and d['estado']!='CORREGIR':
                revalidadas.append(f'<li><a href="{lote}/galeria.html#v{i}">{escape(d["caso"])}</a> · {escape(d["dictamen"])}</li>')
            if d['estado']=='CORREGIR':
                motivo=' · '.join(filter(None,[d.get('dictamen'),*d['bloqueos']]))
                tareas.setdefault(motivo,[]).append(f'<a href="{lote}/galeria.html#v{i}">{escape(d["caso"])}</a>')
            pendientes.update(d.get('sonidos',{}).get('pendientes',[]))
        dudas=''.join('<li>'+escape(x)+'</li>' for x in sorted(pendientes))
        filas=''.join(f'<td>{activas.get(k,0)}</td>' for k in ('Roce','Pulso','Cierre','Ruta'))
        mov=f'<a href="{lote}/movimiento/index.html">Movimiento y mezcla</a>' if (p/'movimiento/index.html').is_file() else ''
        anteriores=''.join(historial(informe))
        secciones.append(f"""<section><h2>{titulo}</h2>
        {mov}
        <p><a href="{lote}/galeria.html">Comparar {len(vistas)} vistas</a> · <a href="{lote}/informe.md">Informe</a> · <a href="{lote}/correcciones.json">Correcciones</a></p>
        <p>{botones} registros de controles, incluidos los repetidos al cambiar de vista. {revisar} requieren comprobación adicional.</p>
        <details><summary>Rutas sonoras pendientes sin repetir</summary><ul>{dudas}</ul></details>
        <h3>Emisiones con fuente activa y volumen positivo</h3>
        <table><tr><th>Roce</th><th>Pulso</th><th>Cierre</th><th>Ruta</th></tr><tr>{filas}</tr></table>
        <p><a href="{lote}/audio.tsv">Registro de Unity</a> · {a['total']} emisiones. Incluye pruebas dirigidas de sonido.</p>
        {'<h3>Historial de correcciones</h3>'+anteriores if anteriores else ''}</section>""")
    clips=''.join(f'<div><b>{n}</b><p>{ms} ms · pico {db:.1f} dBFS</p><audio controls preload="none" src="data:audio/wav;base64,{wav}"></audio></div>'
                  for n,ms,db,wav in muestras())
    destino=ruta(campania).parent/('revision-'+campania+'.html')
    encargos=''.join(f'<li>{", ".join(enlaces)} · {escape(motivo)}</li>' for motivo,enlaces in tareas.items())
    revision=''
    if revalidadas:
        revision=f'<h2>Correcciones verificadas en {len(revalidadas)} vistas</h2><p>Cada enlace compara la captura anterior con la nueva. La verificación se limita al defecto indicado. La aprobación de la vista completa requiere las demás pruebas aplicables.</p><ul>{"".join(revalidadas)}</ul>'
    destino.write_text(f"""<!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width">
    <title>Black Breath · Interfaz y sonido</title><style>
    body{{margin:4vw auto;max-width:1080px;padding:0 4vw;background:#171614;color:#efe4ce;font:17px/1.5 system-ui}}
    h1,h2{{font-family:Georgia,serif}}h1{{font-size:2.4em}}h2{{color:#eac387}}a,summary,small{{color:#e8bf78}}
    article{{display:flex;gap:1.5em;flex-wrap:wrap}}section,div{{flex:1 1 300px;min-width:0;border-top:1px solid #715b3a;padding:1em 0}}
    table{{width:100%;text-align:left}}audio{{max-width:100%}}li{{margin:.6em 0;overflow-wrap:anywhere}}summary{{cursor:pointer}}
    </style><small>BLACK BREATH</small><h1>Interfaz y sonido</h1>
    <p>{sum(conteo.values())} vistas · {conteo['CORREGIR']} para corregir · {conteo['PENDIENTE']} pendientes · {conteo['APROBADO']} aprobadas</p>
    <p>Se excluyen formación y combate. En las galerías figura la configuración de cada prueba.</p>
    {revision}<h2>Correcciones abiertas</h2><ul>{encargos or "<li>Sin rechazos confirmados en esta pasada.</li>"}</ul>
    <article>{''.join(secciones)}</article>
    <h2>Escuchar las referencias</h2><p>Estos clips aislados incluyen la ganancia de cada gesto. En los recorridos grabados, abrí «Movimiento y mezcla» para escucharlos con la música y el ambiente del juego. Las pruebas dirigidas verifican el componente sin aceptar decisiones.</p>
    <article>{clips}</article></html>""",encoding='utf8')
    print(destino,conteo)

if __name__=='__main__': generar(*sys.argv[1:])
