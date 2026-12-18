"""Comparador local, sin servidor y sin dependencias externas."""
from html import escape
from pathlib import Path
from movimiento import generar_movimiento

def generar(carpeta,informe):
    secuencias=generar_movimiento(carpeta)
    def figura(ruta,titulo):
        if not (carpeta/ruta).is_file(): return ''
        s=escape(ruta,quote=True)
        return f'<figure><figcaption>{escape(titulo)}</figcaption><a href="{s}"><img loading="lazy" src="{s}" alt="{escape(titulo)}"></a></figure>'
    vistas=informe['vistas']
    cabecera=f'''<!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width">
<title>Black Breath · Auditoría de interfaz</title>
<style>
body{{background:#171817;color:#ede6d7;margin:4vw;font:16px/1.5 system-ui}}
main{{max-width:1700px;margin:auto}} h1,h2{{font-family:Georgia,serif;line-height:1.15}}
h1{{font-size:2.25rem}} h2{{font-size:1.6rem}} nav{{display:flex;flex-wrap:wrap;gap:.55em 1.2em}}
section{{margin:2em 0;padding:1em 0;border-top:1px solid #67583c}}
a,figcaption,small{{color:#edc67d}} figure{{margin:0;flex:1 1 470px}} img{{width:100%;height:auto}}
div{{display:flex;gap:1rem;flex-wrap:wrap}} [data-s="CORREGIR"] small{{color:#ff976c}}
details{{margin:.7rem 0}} li{{overflow-wrap:anywhere}} p{{max-width:76ch}}
</style><main id="inicio"><small>BLACK BREATH &nbsp; / &nbsp; {escape(informe["lote"])}</small>
<h1>Auditoría de interfaz</h1>
<p>{len(vistas)} vistas · {sum(d['estado']=="CORREGIR" for d in vistas)} para corregir · {sum(d['estado']=="PENDIENTE" for d in vistas)} pendientes. Abrí cada imagen para verla a tamaño nativo. Las alertas son indicios que requieren revisión.</p><nav>'''
    enlaces=[]
    casos=[]
    for i,d in enumerate(vistas):
        nombre=escape(d['caso'])
        enlaces.append(f'<a href="#v{i}">{nombre}</a>')
        ctx=d['contexto']
        info=f"{ctx['ancho']} × {ctx['alto']} · Interfaz {ctx['interfaz']} % · Texto {ctx['texto']} %" if ctx else "Sin captura"
        imagenes=''
        if d.get('antes') and d['archivo']:
            imagenes+=figura('../'+d['antes']+'/'+d['archivo'],'Anterior' if d['misma_configuracion'] else 'Anterior · contexto diferente')
        if d['archivo']: imagenes+=figura(d['archivo'],'Actual')
        notas=escape(' · '.join(filter(None,[d.get('dictamen'),*d['bloqueos']])))
        if nombre in secuencias:
            notas+=f'<br><a href="movimiento/index.html#{nombre}">Reproducir transición y consultar el audio</a>'
        if d.get('correccion_verificada'):
            notas='<b>Corrección verificada</b> · '+notas+'<br><b>Rechazo anterior</b> · '+escape(str(d['revalidar']))
        if nombre=='comercio-ayuda' and (carpeta/'comercio-voces.txt').is_file():
            notas+='<br><a href="comercio-voces.txt">Fuentes al pasar sobre Herrería</a>'
        if nombre=='herreria-seleccion' and (carpeta/'herreria-saldo.txt').is_file():
            notas+='<br><a href="herreria-saldo.txt">Saldo de la prueba de compra bloqueada</a>'
        if 'sonidos' in d:
            a=d['sonidos']
            notas+=f'<br><a href="{nombre}.sonidos">Audio de {a["controles"]} controles</a> · {a["volver"]} de vuelta · {len(a["fallos"])} fallos automáticos · {len(a["pendientes"])} comprobaciones pendientes'
        if (carpeta/'audio.tsv').is_file():
            notas+='<br><a href="audio.tsv">Emisiones del recorrido</a>'
        muestras=''.join(figura(f,Path(f).stem.split('-')[-1].capitalize()) for f in d.get('muestras',[]))
        alertas=''.join('<li>'+escape(a)+'</li>' for a in d['alertas'])
        casos.append(f'''<section id="v{i}" data-s="{d['estado']}"><small>{d['estado']} · {info}</small>
<h2>{nombre}</h2><p>{notas}</p><div>{imagenes}</div>
<details><summary>Muestras de la transición ({len(d.get('muestras',[]))})</summary><div>{muestras}</div></details>
<details><summary>Indicios ({len(d['alertas'])})</summary><ul>{alertas}</ul></details>
<a href="#inicio">Volver al índice</a></section>''')
    audio='<p><a href="audio.tsv">Emisiones de Unity</a> · Las pruebas de conexión por control son silenciosas. Comprobar aparte la escucha.</p>' if (carpeta/'audio.tsv').is_file() else ''
    (carpeta/'galeria.html').write_text(cabecera+''.join(enlaces)+'</nav>'+audio+''.join(casos)+'</main></html>',encoding='utf8')
