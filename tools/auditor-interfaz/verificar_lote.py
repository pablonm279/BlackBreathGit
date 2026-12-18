"""Verifica integridad y trazabilidad de un lote ya registrado, sin abrir Unity."""
import sys, csv, wave
from html.parser import HTMLParser
from pathlib import Path
from auditar import ruta, cargar, inspeccion, emisiones

class Enlaces(HTMLParser):
    def handle_starttag(self,tag,attrs):
        for k,v in attrs:
            if k in ('src','href') and not v.startswith('#'):
                assert (p/v.split('#',1)[0]).is_file(),v

def verificar_medios(p):
    base=p/'movimiento'
    if not (base/'tiempos.tsv').is_file(): return
    tramos={}
    with (base/'tiempos.tsv').open(encoding='utf-8-sig') as f:
        for caso,frame,t,pos,nombre in csv.reader(f,delimiter='\t'):
            assert (base/nombre).stat().st_size>0,nombre
            tramos.setdefault(caso,[]).append((int(frame),float(t),int(pos)))
    if tramos:
        assert (base/'index.html').is_file()
    faltan=0
    for filas in tramos.values():
        for a,b in zip(filas,filas[1:]):
            assert a[0]<b[0] and a[1]<b[1] and a[2]<=b[2]
            faltan+=b[0]-a[0]-1
    print(len(tramos),'tramos,',sum(map(len,tramos.values())),'cuadros,',faltan,'saltos internos.')
    if (base/'mezcla.wav').is_file():
        with wave.open(str(base/'mezcla.wav'),'rb') as f:
            assert f.getnchannels()==1 and f.getsampwidth()==2
            assert all(v[-1][2]<=f.getnframes() for v in tramos.values())
            print(round(f.getnframes()/f.getframerate(),2),'s de audio de Unity.')

if __name__=='__main__':
    p=ruta(sys.argv[1])
    informe=cargar(p/'informe.json')
    assert informe['recorrido']=='FINALIZADO'
    assert informe['vistas']
    cola=cargar(p/'correcciones.json')
    assert {f['vista'] for f in cola}=={d['caso'] for d in informe['vistas'] if d['estado']=='CORREGIR'}
    Enlaces().feed((p/'galeria.html').read_text(encoding='utf8'))
    verificar_medios(p)
    audio=emisiones(p)
    if 'audio' in informe: assert informe['audio']==audio
    for d in informe['vistas']:
        medicion=inspeccion(p,d['caso'])
        if not medicion['archivo']:
            assert not d['archivo'] and d['estado']=='PENDIENTE' and d['bloqueos'],d['caso']
            continue
        if 'audio' in informe:
            assert d.get('sonidos')==medicion.get('sonidos'),d['caso']
            assert d['bloqueos']==medicion['bloqueos']+audio.get('errores',{}).get(d['caso'],[]),d['caso']
            if d['estado']=='APROBADO': assert not d['bloqueos'] and d.get('escucha'),d['caso']
        assert d['sha256']==medicion['sha256'],d['caso']
        assert d['contexto']==medicion['contexto'],d['caso']
    if (p/'pagos.txt').is_file():
        # Los controles de cobro y devolución sólo corren en una campaña temporal.
        # TMP puede omitir el número sin marcar el texto como desbordado.
        pagos=(p/'pagos.txt').read_text(encoding='utf-8-sig').splitlines()
        assert len(pagos)==6 and all(' · ' in paso for paso in pagos),pagos
        for caso in ('mapa','raciones-ayuda','raciones-activas','raciones-regreso','descanso-materiales'):
            with (p/(caso+'.csv')).open(encoding='utf-8-sig',newline='') as f:
                datos=list(csv.DictReader(f))
            for campo in ('txtSuministros','txtDescansos','BajasRaciones/Texto'):
                assert any(r['ruta'].endswith('/CSuministros/'+campo) and float(r['alturaTintaPx'])>0
                           for r in datos),(caso,campo)
        print('Seis controles de pago y cinco estados de suministros verificados.')
    print(len(informe['vistas']),'vistas verificadas,',len(list(p.glob('*.png'))),'capturas. Sin dictamen automático.')
