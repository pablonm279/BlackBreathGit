"""Inventario reproducible de UI serializada. Ejecutar desde la raíz de Unity."""
import re
import csv
from pathlib import Path

def objects(path):
    blocks = re.split(r'^--- !u!(\d+) &(-?\d+).*$', path.read_text(encoding='utf-8-sig'), flags=re.M)
    names, rects, canvases, labels = {}, {}, {}, {}
    for kind, key, block in zip(blocks[1::3], blocks[2::3], blocks[3::3]):
        def field(name):
            m = re.search('^  '+name+r': (.*)$', block, re.M)
            return m[1] if m else ''
        def ref(name):
            return field(name).split('}')[0].split(' ')[-1]
        go = ref('m_GameObject')
        if kind == '1':
            names[key] = field('m_Name')
        elif kind == '224':
            rects[key] = (go, ref('m_Father'), field('m_SizeDelta'), field('m_LocalScale'))
        elif kind == '223':
            canvases[go] = field('m_RenderMode')
        elif kind == '114' and field('m_fontSize'):
            labels[go] = field('m_fontSize')
    for key, (go, parent, size, scale) in rects.items():
        route = [names.get(go, '?')]
        root = ''
        while parent in rects:
            p, parent, _, _ = rects[parent]
            route.append(names.get(p, '?'))
            if p in canvases:
                root = names.get(p, '?')
        yield path.as_posix(), '/'.join(reversed(route)), key, size, scale, labels.get(go,''), canvases.get(go,''), root

if __name__ == '__main__':
    out = Path('Temp/AuditoriaUI')
    out.mkdir(exist_ok=True, parents=True)
    with (out/'inventario.csv').open('w', newline='', encoding='utf-8-sig') as f:
        w = csv.writer(f)
        w.writerow(['archivo','ruta','id','delta','escala','TMP','canvas','raiz'])
        for path in sorted(Path('Assets').rglob('*.unity')) + sorted(Path('Assets').rglob('*.prefab')):
            if re.search(r'batall|combat|formaci[oó]n',path.as_posix(),re.I):
                continue
            if b'RectTransform:' not in path.read_bytes():
                continue
            rows = [r for r in objects(path) if not re.search(
                r'ContenedorBatalla|MenuBatallas|UIEmpezarBatalla|UITerminarBatalla|HUDPizarraBatalla|PanelTutorialCombate',r[1],re.I)]
            w.writerows(rows)
            print(path, len(rows), sum(bool(r[5]) for r in rows))
            for r in rows:
                if (r[6] and not r[7]) or r[1].endswith('Opciones/Fondo'):
                    print(' ', r[1], *r[3:5], r[6])
