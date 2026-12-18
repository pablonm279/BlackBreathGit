"""Recorrido MCP y cola local de revisión. Sin entrada de teclado o ratón."""
import argparse, csv, json, re, time, hashlib, struct
from datetime import datetime
from pathlib import Path
from unity_mcp import Unity, ROOT
from galeria import generar
BASE=ROOT/'AuditoriaInterfaz'
CAP=BASE/'Capturas'
MODOS=('menu','campania','integral','actual','observar','aperturas')
INICIO='using UnityEngine; using UnityEditor; internal class CommandScript : IRunCommand {public void Execute(ExecutionResult result) {var tipo=System.Type.GetType("RecorridoInterfaz, Assembly-CSharp-Editor");if(tipo==null){result.Log("ERROR importar auditor");return;}result.Log((string)tipo.GetMethod("Iniciar").Invoke(null,new object[]{"LOTE","MODO"}));}}'
def comando(codigo):
    with Unity() as u:
        r=json.loads(u.call('Unity_RunCommand',Code=codigo,Title='Black Breath - Auditor de interfaz'))
        d=r.get('data') or {}
        if not r.get('success') or not d.get('isExecutionSuccessful'):
            raise RuntimeError(str(r)[:1200])
        return d['executionLogs']

def ruta(lote):
    if not re.fullmatch('[A-Za-z0-9_-]{1,64}',lote): raise ValueError(lote)
    return CAP/lote

def recorrer(modo, anterior=None, medios=False):
    if medios and modo not in ('menu','integral'):
        raise ValueError('La grabación requiere una sesión de prueba propia')
    lote=modo+'-'+datetime.now().strftime('%Y%m%d-%H%M%S-%f')
    carpeta=ruta(lote)
    aviso=comando(INICIO.replace('LOTE',lote).replace('MODO',modo+'-medios' if medios else modo))
    print(aviso,flush=True)
    if 'INICIANDO '+lote not in aviso: raise RuntimeError(aviso)
    fin=time.monotonic()+270
    previo=''
    while time.monotonic()<fin:
        try: estado=(carpeta/'estado.txt').read_text(encoding='utf8').strip()
        except OSError: estado=''
        if estado and estado!=previo:
            print(estado,flush=True)
            previo=estado
        if estado in ('FINALIZADO','INTERRUMPIDO'): break
        time.sleep(1)
    else:
        (carpeta/'cancelar').touch()
        raise TimeoutError(lote)
    revisar(lote,anterior)
    if estado!='FINALIZADO': raise RuntimeError('Recorrido incompleto: '+lote)
    return lote

def cargar(p):
    return json.loads(p.read_text(encoding='utf-8-sig'))

def escribir(p,d):
    p.write_text(json.dumps(d,ensure_ascii=False,indent=2)+'\n',encoding='utf8')

def evaluar_dialogos(filas,ctx,d):
    # Comparar contra el área 16:9 de diseño, incluso con Expand en ultrawide o 4:3.
    escala=min(ctx['ancho']/1920,ctx['alto']/1080)*ctx.get('baseInterfaz',1)*ctx['interfaz']/100
    paneles=[f for f in filas if f['tipo']=='Dialogo']
    if not paneles and (d['caso'].startswith('confirmar-') or d['caso']=='opciones-restablecer'):
        d['bloqueos'].append('Repetir la captura con el marco de confirmación medido')
    for panel in paneles:
        raiz=panel['ruta'].rsplit('/',1)[0]+'/'
        hijos=[f for f in filas if f['ruta'].startswith(raiz)]
        botones=[f for f in hijos if f['tipo']=='Button']
        if not 1<=len(botones)<=2: continue
        textos=[f for f in hijos if f['tipo']=='TMP' and
                not any(f['ruta'].startswith(b['ruta']+'/') for b in botones)]
        if not textos: continue
        mensaje=max(textos,key=lambda t:float(t['alto']))
        n=int(mensaje['caracteres'])
        if len(textos)>2 or n>100 or int(mensaje['lineas'])>3: continue
        w,h=float(panel['ancho']),float(panel['alto'])
        area=100*w*h/(1920*1080*escala**2)
        tope=13 if n<=32 else 16
        d.setdefault('dialogos',[]).append(dict(ruta=panel['ruta'],ocupacion=round(area,2),limite=tope))
        if area>tope:
            d['bloqueos'].append(f"{panel['ruta']} ocupa {area:.1f} % del área de diseño (máximo {tope} %). Reducir márgenes y separaciones sin achicar fuentes ni áreas de clic.")
        x,y=float(panel['x']),float(panel['y'])
        for f in botones+textos:
            u,v=float(f['x']),float(f['y'])
            if u<x-1 or v<y-1 or u+float(f['ancho'])>x+w+1 or v+float(f['alto'])>y+h+1:
                d['bloqueos'].append(f['ruta']+' queda fuera del marco de confirmación')
            if 'recomponer texto' in f['revision']:
                d['bloqueos'].append(f['ruta']+' desborda en la confirmación')

def evaluar_audio(p,d):
    archivo=p/(d['caso']+'.sonidos')
    if not archivo.is_file(): return
    with archivo.open(encoding='utf-8-sig',newline='') as f:
        registros=list(csv.DictReader(f))
    clips={r['ruta']:r for r in registros if r['tipo']=='Clip'}
    controles=[r for r in registros if r['tipo']!='Clip']
    fallos=[]
    pendientes=[]
    for id in ('Roce','Pulso','Cierre'):
        c=clips.get(id)
        if not c or c['hover'] in ('Ausente','Failed') or c['accion']!=id:
            fallos.append('Falta el efecto '+id+' o está sustituido')
        elif c['hover']!='Loaded': pendientes.append('Verificar carga de '+id)
    for c in controles:
        ruta=c['ruta']
        if c['tipo']=='Personalizado':
            pendientes.append(ruta+' · comprobar control personalizado')
            continue
        if c['hover']!='Roce' or c['foco']!='Roce':
            fallos.append(ruta+' · hover o foco sin Roce único')
        volver=re.search(r'volver|atr[aá]s|cerrar|regresar|cancelar|^bt_no$|^back$|^close$|^btnsalir$|×$',ruta.split('/')[-1],re.I)
        if ('/'+ruta).endswith(('/Confirmar/Tinta/Acción 0','/Confirmar/Fondo/Mensaje/Acción 0','/Creditos/Button')): volver=True
        if c['accion'] not in ('Pulso','Cierre') or (volver and c['accion']!='Cierre'):
            fallos.append(ruta+' · revisar clic o vuelta '+c['accion'])
        n=int(c['vinculos'])
        if n<0: pendientes.append(ruta+' · falta confirmar el enlace')
        elif n!=1: fallos.append(ruta+f' · {n} enlaces de audio para una acción')
        if int(c['otrosAudios']): pendientes.append(ruta+' · comprobar sonido adicional de escena')
    d['sonidos']=dict(controles=len(controles),volver=sum(r['accion']=='Cierre' for r in controles),
        pendientes=pendientes,fallos=fallos,sha256=hashlib.sha256(archivo.read_bytes()).hexdigest())
    d['alertas'].extend(pendientes)
    d['bloqueos'].extend('Sonido · '+f for f in fallos)

def emisiones(p):
    archivo=p/'audio.tsv'
    if not archivo.is_file(): return {}
    with archivo.open(encoding='utf8',newline='') as f: filas=list(csv.DictReader(f,delimiter='\t'))
    errores={}
    activos={}
    cuadros=set()
    for r in filas:
        id=r['efecto']
        error=None
        if r['clip']!=id or r['estado'] in ('Ausente','Failed'): error='clip incorrecto o ausente'
        elif r['frame'] in cuadros: error='doble emisión de navegación'
        elif id in ('Roce','Pulso','Cierre') and r['ganancia']!=('0.360' if id=='Roce' else '0.640'): error='ganancia inconsistente'
        elif r['pausaIgnorada']!='True': error='el sonido se pierde en pausa'
        cuadros.add(r['frame'])
        if error: errores.setdefault(r['vista'],[]).append(f"Audio · {id} en cuadro {r['frame']} · {error}")
        elif r['vozActiva']=='True' and r['estado']=='Loaded' and r['mute']=='False' and float(r['volumen'])>0:
            activos[id]=activos.get(id,0)+1
    return dict(total=len(filas),activos=activos,errores=errores,sha256=hashlib.sha256(archivo.read_bytes()).hexdigest())

def inspeccion(p,caso):
    meta=p/(caso+'.json')
    tabla=p/(caso+'.csv')
    foto=p/(caso+'.png')
    d=dict(caso=caso,estado='PENDIENTE',alertas=[],bloqueos=[],contexto={},archivo='')
    if not all(f.is_file() for f in (meta,tabla,foto)):
        d['bloqueos'].append('Falta evidencia de la ventana abierta')
        return d
    ctx=cargar(meta)
    ctx.pop('frame',None)
    d.update(contexto=ctx,archivo=foto.name)
    with tabla.open(encoding='utf-8-sig',newline='') as f:
        filas=list(csv.DictReader(f))
    png=foto.read_bytes()
    if len(png)<32 or png[:8]!=b'\x89PNG\r\n\x1a\n' or struct.unpack('>II',png[16:24])!=(ctx['ancho'],ctx['alto']) or png[-8:-4]!=b'IEND':
        d['bloqueos'].append('Captura incompleta o resolución distinta')
    if not filas: d['bloqueos'].append('Sin interfaz medible')
    evaluar_dialogos(filas,ctx,d)
    if caso not in ('aviso',) and not caso.startswith('estado-') and any('/FondoDisclaimer/' in f['ruta'] for f in filas):
        d['bloqueos'].append('Aislar el aviso de demo y repetir la captura sin tocar las preferencias')
    if caso.startswith('opciones-') and not any('/Margen/Sección/' in f['ruta'] for f in filas):
        d['bloqueos'].append('No se ve la sección solicitada')
    if caso.startswith(('opciones-acceso','opciones-escala')) and not any('/interfaz/Control/Deslizador' in f['ruta'] for f in filas):
        d['bloqueos'].append('Falta el deslizador de interfaz')
    d['alertas']=[f['ruta']+' · '+f['revision'] for f in filas if f['revision']]
    evaluar_audio(p,d)
    d['sha256']=hashlib.sha256(png).hexdigest()
    d['estructura']=hashlib.sha256('\n'.join(sorted(f['ruta'] for f in filas)).encode()).hexdigest()
    d['muestras']=[f.name for f in sorted(p.glob(caso+'-*.png')) if f.stem in (caso+'-entrada',caso+'-transicion')]
    if d['bloqueos']: d['estado']='CORREGIR'
    return d

def revisar(lote,anterior=None):
    p=ruta(lote)
    fin=(p/'estado.txt').read_text().strip()
    modo=(p/'modo.txt').read_text().strip()
    prev={}
    if anterior:
        prev={d['caso']:d for d in cargar(ruta(anterior)/'informe.json')['vistas']}
    casos={f.stem for f in p.iterdir() if f.suffix in ('.csv','.pendiente')} | set(prev)
    if modo=='menu':
        casos.update(('creditos','confirmar-bt_Tutorial','confirmar-bt_Salir','opciones-restablecer'))
        casos.update(('region-2','region-3','region-0'))
        casos.update(('principal','regiones','opciones-modos','opciones-escala-85','opciones-escala-100','opciones-escala-120'))
        casos.update('opciones-'+s for s in ('juego','graficos-0','graficos-1','audio','controles-0','controles-1',
            'controles-3','acceso','idioma','partidas'))
    if modo in ('campania','integral'):
        casos.update(('mapa','mejoras','sequitos','personajes','bitacora-Viaje','bitacora-Bestiario','bitacora-Manual','bitacora-Obituario'))
    if modo=='integral':
        casos.update('obra-'+s+t for s in ('antorchas','alforjas','tiendas','catalejos','despensa','defensas') for t in ('','-v'))
        casos.update('manual-'+s for s in ('mapa','civiles','recursos','mejoras','heridas'))
        casos.update(('obra-encargo','obra-cancelar','raciones-ayuda','raciones-cambio','raciones-regreso',
                      'descanso-obras','descanso-feria'))
        casos.update(('inventario','campania-opciones','campania-partidas','descanso','misiones','santuario','comercio',
            'asentamiento','evento','claro','recursos',
            'milicia','exploracion','habilidades','actividades','registro','herreria',
            'comercio-ayuda','herreria-compra','herreria-seleccion',
            'asentamiento-1','asentamiento-2','asentamiento-3','asentamiento-regreso'))
    casos={k for k in casos if not k.startswith(('combate','formacion','opciones-controles-2'))}
    vistas=[]
    audio=emisiones(p)
    for caso in sorted(casos):
        d=inspeccion(p,caso)
        if caso in audio.get('errores',{}):
            d['bloqueos'].extend(audio['errores'][caso])
            d['estado']='CORREGIR'
        if caso in prev:
            a=prev[caso]
            d['antes']=anterior
            d['misma_configuracion']=bool(d['contexto']) and a['contexto']==d['contexto']
            if modo in ('actual','observar') and a.get('estructura')!=d.get('estructura'):
                d['misma_configuracion']=False
            if d['misma_configuracion']:
                d['alertas_nuevas']=sorted(set(d['alertas'])-set(a['alertas']))
                d['bloqueos_resueltos']=sorted(set(a['bloqueos'])-set(d['bloqueos']))
            if a['estado']=='CORREGIR':
                d['revalidar']=a.get('dictamen') or a['bloqueos']
        vistas.append(d)
    informe=dict(lote=lote,modo=modo,recorrido=fin,anterior=anterior,vistas=vistas,audio=audio)
    guardar(p,informe)

def guardar(p,informe):
    generar(p,informe)
    escribir(p/'informe.json',informe)
    lineas=['# Revisión de interfaz','',f"Recorrido {informe['lote']} · {informe['recorrido']}",'',
        '| Vista | Dictamen | Indicios | Evidencia | Corrección o revisión |','|---|---|---:|---|---|']
    cola=[]
    if informe.get('audio'):
        a=informe['audio']
        lineas[3:3]=['[Audio de Unity](audio.tsv) · '+str(a['total'])+' emisiones. Con fuente activa y volumen positivo · '+
            ' · '.join(f"{k} {a['activos'].get(k,0)}" for k in ('Roce','Pulso','Cierre','Ruta'))+'. Escucha pendiente de revisión.','']
    for d in informe['vistas']:
        caso=d['caso']
        pruebas=[f'[PNG]({caso}.png)',f'[CSV]({caso}.csv)'] if d['archivo'] else []
        if 'sonidos' in d: pruebas.append(f"[Sonidos ({d['sonidos']['controles']})]({caso}.sonidos)")
        if d.get('antes'): pruebas.append(f"[Antes](../{d['antes']}/informe.md)")
        for muestra in d.get('muestras',[]):
            pruebas.append(f"[{Path(muestra).stem.split('-')[-1]}]({muestra})")
        tarea=' · '.join(filter(None,[d.get('dictamen'),*d['bloqueos']])) or ('Volver a verificar la corrección' if 'revalidar' in d else 'Revisar imagen, interacción, sonido y movimiento')
        for m in d.get('dialogos',[]):
            tarea+=f" · Marco {m['ocupacion']} % de diseño (máx. {m['limite']} %)"
        if d.get('bloqueos_resueltos'): tarea+=' · Ya no se detecta el bloqueo anterior'
        lineas.append(f"| {caso} | {d['estado']} | {len(d['alertas'])} | {' '.join(pruebas)} | "+tarea.replace('|','/').replace('\n',' ')+' |')
        if d['estado']=='CORREGIR':
            cola.append(dict(vista=caso,encargo=tarea,contexto=d['contexto'],evidencia=d['archivo'],repetir=informe['lote']))
    escribir(p/'correcciones.json',cola)
    (p/'informe.md').write_text('\n'.join(lineas)+'\n',encoding='utf8')
    print(p/'informe.md',len(informe['vistas']),'vistas,',len(cola),'para corregir')

def main():
    parser=argparse.ArgumentParser()
    sub=parser.add_subparsers(dest='accion',required=True)
    recorrido=sub.add_parser('recorrer')
    recorrido.add_argument('modo',choices=MODOS)
    recorrido.add_argument('--medios',action='store_true')
    for nombre in ('repetir','revisar','dictamen'):
        a=sub.add_parser(nombre)
        a.add_argument('lote')
        if nombre=='repetir': a.add_argument('--medios',action='store_true')
        if nombre=='revisar': a.add_argument('--anterior')
        if nombre=='dictamen':
            a.add_argument('vista')
            a.add_argument('estado',choices=('APROBADO','PENDIENTE','CORREGIR'))
            a.add_argument('evidencia')
            a.add_argument('--correccion-verificada',action='store_true',help='Verificación del rechazo anterior por el auditor, sin aprobar la vista completa')
            a.add_argument('--audio',help='Evidencia de escucha y de los controles personalizados')
    args=parser.parse_args()
    if args.accion=='recorrer': return recorrer(args.modo,medios=args.medios)
    p=ruta(args.lote)
    if args.accion=='revisar':
        if (p/'informe.json').exists(): raise ValueError('El lote ya tiene informe. Usar repetir para preservar dictámenes.')
        return revisar(args.lote,args.anterior)
    informe=cargar(p/'informe.json')
    if args.accion=='repetir':
        if informe['modo'] not in MODOS: raise ValueError('Modo inválido')
        return recorrer(informe['modo'],args.lote,args.medios)
    d=next(d for d in informe['vistas'] if d['caso']==args.vista)
    if not args.evidencia.strip(): raise ValueError('Se requiere evidencia')
    if args.estado=='APROBADO' and (not (args.audio or '').strip() or not d.get('sonidos') or
            not informe.get('audio') or emisiones(p)!=informe['audio'] or
            inspeccion(p,d['caso']).get('sonidos')!=d['sonidos'] or
            d['bloqueos'] or informe['recorrido']!='FINALIZADO' or
            d.get('misma_configuracion') is False or not d.get('archivo') or
            hashlib.sha256((p/d['archivo']).read_bytes()).hexdigest()!=d.get('sha256')):
        raise ValueError('Evidencia insuficiente para aprobar')
    if args.correccion_verificada:
        if (args.estado=='CORREGIR' or not d.get('revalidar') or not d.get('misma_configuracion') or
                informe['recorrido']!='FINALIZADO' or d['bloqueos'] or not d.get('archivo') or
                hashlib.sha256((p/d['archivo']).read_bytes()).hexdigest()!=d.get('sha256') or
                emisiones(p)!=informe['audio']):
            raise ValueError('Falta evidencia comparable para verificar esta corrección')
    d.update(estado=args.estado,dictamen=args.evidencia,correccion_verificada=args.correccion_verificada)
    if args.audio: d['escucha']=args.audio
    guardar(p,informe)

if __name__=='__main__': main()
