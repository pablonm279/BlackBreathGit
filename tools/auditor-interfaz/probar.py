"""Comprobaciones geométricas. No sustituyen una captura de Unity."""
import re
from pathlib import Path
from math import isclose

def fuente(nombre):
    return Path('Assets/Scripts',nombre+'.cs').read_text(encoding='utf-8-sig')

ajustes=fuente('Visual/MargenAscua.Ajustes')
vista=fuente('Visual/MargenAscua.Vista')
menu=fuente('Visual/MargenAscua')
catalogo=fuente('Visual/MargenAscua.Catalogo')
config=fuente('Sistema/AccessibilitySettings')
escalado=fuente('UI/EscaladoFuentesGlobal')
factor=float(re.search(r'FactorLectura\s*=\s*([\d.]+)f',escalado)[1])
assert 'EscalaDeDibujo => EscalaTextoActual * FactorLectura' in escalado
assert '["letra"]=(80,115)' in ajustes and 'actual["letra"]=Porcentaje(AccessibilitySettings.TextScale)' in ajustes
assert 'estado.fontSize * escala' in escalado and 'float escala = EscalaDeDibujo' in escalado
for porcentaje,efectivo in [(80,92),(100,115),(115,132.25)]:
    assert isclose(porcentaje*factor,efectivo)
print('Escala de texto comprobada al 80, 100 y 115 %.')
assert 'Cambio("interfaz")' in ajustes and '"interfaz"=>AccessibilitySettings.InterfazPorDefecto' in ajustes
assert '["interfaz"]' in catalogo and '["interfaz"]' in ajustes
assert 'Vector2.up)' in fuente('Visual/MenuAscua.Regiones').split('var volver=')[1].split(';')[0]
assert 'referencia / AccessibilitySettings.FactorInterfaz(AccessibilitySettings.EscalaInterfaz)' in fuente('UI/EscalaInterfazCanvas')
seccion=vista.split('case 4:')[1].split('case 5:')[0]
ids=re.findall(r'"(\w+)"', ' '.join(re.findall(r'Opciones\(([^)]*)\)',seccion)))
assert ids.count('interfaz')==ids.count('letra')==1
assert '"letra"' not in vista.split('case 0:')[1].split('case 1:')[0]
assert '"letra"' not in ajustes.split('Ajustes={')[1].split('}')[0]
for nombre in ids:
    assert f'["{nombre}"]' in ajustes and f'["{nombre}"]' in catalogo
alto=int(re.search(r'float alto=seccion==4\?(\d+)',vista)[1])
fin=217+44*seccion.count('Sub(')+9+len(ids)*alto
assert fin<=779-12 and alto>=48
kmax=float(re.search(r'float k=Mathf.Min\(([\d.]+)f,',menu)[1])
limites=re.search(r'InterfazMin = (\d+), InterfazMax = (\d+)',config)
lo,hi=map(int,limites.groups())
assert (lo,hi)==(85,120)
base=float(re.search(r'BaseInterfaz = ([0-9.]+)f',config)[1])
assert 'BaseInterfaz * porcentaje / 100f' in config
for pct,esperado in [(lo,76.5),(100,90),(hi,108)]:
    assert isclose(base*pct,esperado)
assert 'InterfazPorDefecto = 100;' in config
assert 'GetInt(PrefInterfaz, InterfazPorDefecto)' in config
resoluciones=[(1024,768),(1280,720),(1280,800),(1366,768),(1440,900),(1920,1080),
              (1920,1200),(2560,1440),(2560,1080),(3440,1440),(3840,2160),(5120,1440)]
for w,h in resoluciones:
    anterior=0
    for pct in range(lo,hi+1):
        factor=min(w/1920,h/1080)*base*pct/100
        x,y=w/factor,h/factor
        k=min(kmax,x/1600,y/900)
        assert k*factor>anterior and isclose(k,kmax)
        anterior=k*factor
        # Opciones, Eventos, Recursos, Relicario, Libro, Formación y botón Partir.
        for ancho,alto,dx,dy in [(1600*k,900*k,0,0),(1100,658,0,36),(630,596,0,38),
                (1310,720,185,51),(1920*.8085,1080*.8085,0,0),(1600*.63,900*.63,0,0),
                (425*1.2,88*1.2,0,340*1.2)]:
            assert ancho+2*abs(dx)<=x+.001 and alto+2*abs(dy)<=y+.001,(w,h,pct,ancho,alto)
print(f'{len(resoluciones)*(hi-lo+1)} combinaciones. {len(ids)} filas. Margen inferior hasta la línea: {779-fin} unidades.')

# Un mismo diálogo debe recibir el mismo dictamen en Deck, 4:3, 16:9 y ultrawide.
from auditar import evaluar_dialogos
for w,h in resoluciones:
    for ui in (lo,100,hi):
        k=min(w/1920,h/1080)*base*ui/100*1.2
        for ancho,alto,n,rechazo in [(692,456,65,True),(588,388,65,False),
                                     (588,388,18,True),(532,332,18,False)]:
            def fila(nombre,tipo,x,y,a,b):
                return dict(ruta='Canvas/Confirmar/'+nombre,tipo=tipo,x=x*k,y=y*k,ancho=a*k,
                            alto=b*k,caracteres=n,lineas=1,revision='')
            filas=[fila('Panel','Dialogo',0,0,ancho,alto),fila('Panel/Mensaje','TMP',24,95,ancho-48,60),
                   fila('bt_no','Button',ancho/2-230,30,220,60),fila('bt_si','Button',ancho/2+10,30,220,60)]
            d=dict(caso='confirmar-prueba',bloqueos=[])
            evaluar_dialogos(filas,dict(ancho=w,alto=h,interfaz=ui,baseInterfaz=base),d)
            assert bool(d['bloqueos'])==rechazo,(w,h,ui,n,d)
print('144 pruebas de ocupación de confirmaciones superadas.')

# Coordenadas de diseño del HUD. Comprobar los dos blancos vecinos y el área del mapa.
hud=fuente('Campania/GranLibro/HudAscuaCampania.Marcha')
ancho,alto=map(int,re.search(r'anchoRaciones=(\d+),altoRaciones=(\d+)',hud).groups())
centro,y=map(float,re.search(r'Situar\(interruptorRaciones.rectTransform,x\+([\d.]+)f\*k,(\d+),',hud).groups())
recursos=list(map(int,re.search(r'float\[\] ubicacion=\{([\d,]+)\}',hud)[1].split(',')))
campamento=fuente('Campania/MenuDescansoVista')
cw,ch=map(int,re.search(r'raiz\.sizeDelta\s*=\s*new Vector2\((\d+),(\d+)\)',campamento).groups())
pie=int(re.search(r'AltoBarraInferior=(\d+)',hud)[1])
for w,h in resoluciones:
    for pct in range(lo,hi+1):
        factor=min(w/1920,h/1080)*base*pct/100
        x,altura=w/factor,h/factor
        k=min(1,x/1920)
        assert (centro-ancho/2-43)*k>0,(w,h,pct,'descarte')
        assert (centro+ancho/2)*k<x*(recursos[2]-recursos[1])/1920,(w,h,pct,'materiales')
        assert y-alto*k/2>=34+25/2 and y+alto*k/2<=86
        escala=min(.79,(altura-274)/ch,x*.405/cw)
        assert pie+ch*escala<altura-86 and x-32-cw*escala>0
print(f'{len(resoluciones)*(hi-lo+1)} combinaciones de campamento y raciones sin cruces geométricos.')

from tempfile import TemporaryDirectory
from auditar import evaluar_audio, emisiones
with TemporaryDirectory() as tmp:
    p=Path(tmp)
    cabecera='ruta,tipo,hover,foco,accion,vinculos,otrosAudios\n'+''.join(
        f'{id},Clip,Loaded,,{id},,\n' for id in ('Roce','Pulso','Cierre'))
    for fila,fallos,pendientes in [
        ('Volver,Button,Roce,Roce,Cierre,1,0',0,0),
        ('Aceptar,Button,Roce,Roce,Pulso,1,0',0,0),
        ('Cerrar,Button,Roce,Roce,Pulso,1,0',1,0),
        ('Confirmar/Tinta/Acción 0,Button,Roce,Roce,Pulso,1,0',1,0),
        ('Confirmar/Fondo/Mensaje/Acción 0,Button,Roce,Roce,Pulso,1,0',1,0),
        ('Confirmar/Fondo/Mensaje/Acción 0,Button,Roce,Roce,Cierre,1,0',0,0),
        ('Aceptar,Button,,Roce,Pulso,1,0',1,0),
        ('Aceptar,Button,Roce,,Pulso,2,0',2,0),
        ('Aceptar,Button,Roce,Roce,Pulso,0,0',1,0),
        ('Aceptar,Button,Roce,Roce,Pulso,1,1',0,1),
        ('Acción,Personalizado,,,,-1,0',0,1)]:
        (p/'caso.sonidos').write_text(cabecera+fila+'\n',encoding='utf8')
        d=dict(caso='caso',alertas=[],bloqueos=[])
        evaluar_audio(p,d)
        assert (len(d['bloqueos']),len(d['alertas']))==(fallos,pendientes),d
    (p/'audio.tsv').write_text(
        'frame\tvista\tefecto\tclip\testado\tvolumen\tganancia\tvozActiva\tpausaIgnorada\tmute\n'
        '1\tmenu\tRoce\tRoce\tLoaded\t0.7\t0.360\tTrue\tTrue\tFalse\n'
        '1\tmenu\tRoce\tRoce\tLoaded\t0.7\t0.360\tTrue\tTrue\tFalse\n'
        '2\tmenu\tPulso\tPulso\tLoaded\t0.0\t0.640\tTrue\tTrue\tFalse\n'
        '3\tmenu\tCierre\tPulso\tLoaded\t0.7\t0.640\tTrue\tTrue\tFalse\n',encoding='utf8')
    a=emisiones(p)
    assert a['activos']=={'Roce':1} and len(a['errores']['menu'])==2,a
print('Pruebas de gestos, enlaces, duplicados y volumen superadas.')
