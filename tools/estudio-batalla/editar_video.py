"""Editor automático de videos del Estudio de Batalla.

Toma el MP4 crudo que graba el Estudio y su archivo de marcadores, elige los mejores momentos,
aplica cámara lenta en los golpes fuertes, lo pasa a vertical (Reels/TikTok/Shorts), cuadrado
u horizontal, le pone título y cierre, y deja una portada y un texto de publicación sugerido.

Uso:
    python tools/estudio-batalla/editar_video.py VIDEO.mp4 [opciones]

Opciones principales:
    --formato vertical|cuadrado|horizontal   (vertical por defecto: 1080x1920)
    --estilo marco|recorte                   vertical: video entero sobre fondo desenfocado, o recorte que sigue la acción
    --duracion 25                            segundos objetivo
    --zoom 1.3                               con marco: cuánto se acerca la acción (1 = video entero)
    --titulo "..."                           texto de arriba (por defecto, el título de la escena)
    --subtitulo "..."                        texto de abajo
    --cierre "..."                           texto del cierre (por defecto "Wishlist en Steam")
    --musica archivo.mp3                     música de fondo opcional, mezclada por debajo del juego
    --sin-camara-lenta
    --salida carpeta
    --solo-plan                              muestra los cortes elegidos sin generar el video

Requiere ffmpeg (el del Estudio: variable ESTUDIO_FFMPEG, Documentos/Black Breath Estudio/ffmpeg.txt,
el PATH o el que viene con Krita) y Pillow (pip install pillow).
"""
import argparse
import json
import os
import shutil
import subprocess
import sys
import tempfile

RAIZ_REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
FUENTES = os.path.join(RAIZ_REPO, "Assets", "Resources", "Fuentes")
FUENTE_TITULO = os.path.join(FUENTES, "Cinzel", "CinzelDecorative-Bold.ttf")
FUENTE_TEXTO = os.path.join(FUENTES, "Interfaz", "Alegreya-SemiBold.ttf")
DOCS = os.path.join(os.path.expanduser("~"), "Documents", "Black Breath Estudio")

PESOS = {"muerte": 3, "manual": 3, "guion": 3, "critico": 2, "victoria": 2, "habilidad": 1, "spawn": 0,
         "evento": 2, "eleccion": 2, "viaje": 1, "llegada": 1, "clima": 1}
# Momentos de campaña: se leen, no son golpes; no van en cámara lenta.
SIN_CAMARA_LENTA = {"evento", "eleccion", "viaje", "llegada", "clima", "batalla", "fin_batalla"}
TAMANIOS = {"vertical": (1080, 1920), "cuadrado": (1080, 1080), "horizontal": (1920, 1080)}


# ----------------------------------------------------------------------------- ffmpeg

def buscar_ffmpeg():
    candidatos = [os.environ.get("ESTUDIO_FFMPEG", "")]
    cfg = os.path.join(DOCS, "ffmpeg.txt")
    if os.path.exists(cfg):
        with open(cfg, encoding="utf-8") as f:
            candidatos.append(f.read().strip().strip('"'))
    candidatos.append(shutil.which("ffmpeg") or "")
    local = os.environ.get("LOCALAPPDATA", "")
    candidatos += [
        os.path.join(local, "Microsoft", "WinGet", "Links", "ffmpeg.exe"),
        r"C:\ffmpeg\bin\ffmpeg.exe",
        r"C:\Program Files\ffmpeg\bin\ffmpeg.exe",
        r"C:\Program Files\Krita (x64)\bin\ffmpeg.exe",
    ]
    for c in candidatos:
        if c and os.path.exists(c):
            return c
    sys.exit("No se encontró ffmpeg. Instalarlo (winget install Gyan.FFmpeg) o escribir su ruta en " + cfg)


FFMPEG = None
FFPROBE = None


def ejecutar(args, silencioso=True):
    r = subprocess.run(args, capture_output=True, text=True, encoding="utf-8", errors="replace")
    if r.returncode != 0:
        print(r.stderr[-4000:])
        raise RuntimeError("ffmpeg falló (%d)" % r.returncode)
    return r.stdout


def codec_video():
    salida = ejecutar([FFMPEG, "-hide_banner", "-encoders"])
    if " libx264 " in salida:
        return ["-c:v", "libx264", "-preset", "medium", "-crf", "18", "-pix_fmt", "yuv420p"]
    if " libopenh264 " in salida:
        return ["-c:v", "libopenh264", "-b:v", "12M", "-maxrate", "16M", "-pix_fmt", "yuv420p"]
    return ["-c:v", "mpeg4", "-q:v", "2", "-pix_fmt", "yuv420p"]


def info_video(ruta):
    out = ejecutar([FFPROBE, "-v", "error", "-show_entries", "format=duration:stream=codec_type,width,height",
                    "-of", "json", ruta])
    datos = json.loads(out)
    dur = float(datos["format"]["duration"])
    ancho = alto = 0
    audio = False
    for s in datos.get("streams", []):
        if s.get("codec_type") == "video":
            ancho, alto = s.get("width", 0), s.get("height", 0)
        if s.get("codec_type") == "audio":
            audio = True
    return dur, ancho, alto, audio


# ----------------------------------------------------------------------------- selección de momentos

def cargar_marcadores(video):
    base = os.path.splitext(video)[0]
    ruta = base + "_marcadores.json"
    if not os.path.exists(ruta):
        return {"marcadores": [], "foco": [], "escena": os.path.basename(base)}
    with open(ruta, encoding="utf-8") as f:
        return json.load(f)


def peso(m):
    return m.get("peso") or PESOS.get(m.get("tipo"), 0)


def elegir_cortes(marcadores, duracion_video, objetivo):
    """Ventanas alrededor de cada evento fuerte (críticos, muertes, marcas manuales, victoria).

    Se unen las que se pisan, cada una se limita a 7 s alrededor de su golpe más fuerte y se eligen
    las de más peso hasta llegar a la duración pedida, sin pasarse más de un 15 %.
    """
    validos = [m for m in marcadores if 0 <= m.get("t", -1) <= duracion_video]
    eventos = [m for m in validos if peso(m) >= 2] or [m for m in validos if peso(m) >= 1]
    ventanas = []
    for m in eventos:
        antes = 2.6 if peso(m) >= 2 else 1.6
        despues = 2.5 if m.get("tipo") == "victoria" else 1.6
        ventanas.append([max(0.0, m["t"] - antes), min(duracion_video, m["t"] + despues), peso(m), [m]])
    ventanas.sort(key=lambda v: v[0])
    unidas = []
    for v in ventanas:
        if unidas and v[0] <= unidas[-1][1] + 0.4:
            u = unidas[-1]
            u[1] = max(u[1], v[1])
            u[2] += v[2]
            u[3] += v[3]
        else:
            unidas.append(v)

    for u in unidas:  # como mucho 7 s por ventana, centrada en el golpe más fuerte
        if u[1] - u[0] > 7.0:
            fuerte = max(u[3], key=peso)
            a = max(u[0], min(fuerte["t"] - 3.5, u[1] - 7.0))
            u[0], u[1] = a, a + 7.0
            u[3] = [e for e in u[3] if a <= e["t"] <= a + 7.0]

    if not unidas:
        inicio = max(0.0, duracion_video - objetivo)
        return [{"a": inicio, "b": duracion_video, "eventos": []}]

    def largo(u):
        extra = 1.35 if any(peso(e) >= 2 and e.get("tipo") not in SIN_CAMARA_LENTA for e in u[3]) else 0.0  # lo que suma la cámara lenta
        return u[1] - u[0] + extra

    final = [u for u in unidas if any(e.get("tipo") == "victoria" for e in u[3])][-1:]
    resto = sorted([u for u in unidas if u not in final], key=lambda u: -u[2] / max(1.0, u[1] - u[0]) ** 0.3)
    elegidas, total = list(final), sum(largo(u) for u in final)
    for u in resto:
        if total >= objetivo * 0.85:
            break
        if elegidas and total + largo(u) > objetivo * 1.15:
            continue
        elegidas.append(u)
        total += largo(u)

    # Pocos golpes fuertes: se completa con habilidades que no se pisen con lo ya elegido.
    if total < objetivo * 0.7:
        for m in sorted((m for m in validos if peso(m) == 1), key=lambda m: m["t"]):
            a, b = max(0.0, m["t"] - 1.6), min(duracion_video, m["t"] + 1.8)
            if any(a < u[1] + 0.4 and b > u[0] - 0.4 for u in elegidas):
                continue
            elegidas.append([a, b, 1, [m]])
            total += b - a
            if total >= objetivo * 0.9:
                break

    elegidas.sort(key=lambda u: u[0])
    return [{"a": round(u[0], 3), "b": round(u[1], 3), "eventos": u[3]} for u in elegidas]


def piezas_con_camara_lenta(corte, lenta):
    """Divide un corte en piezas (a, b, factor). El golpe más fuerte va a media velocidad."""
    a, b = corte["a"], corte["b"]
    if not lenta or not corte["eventos"]:
        return [(a, b, 1.0)]
    fuerte = max(corte["eventos"], key=peso)
    if peso(fuerte) < 2 or fuerte.get("tipo") in SIN_CAMARA_LENTA:
        return [(a, b, 1.0)]
    la, lb = max(a, fuerte["t"] - 0.45), min(b, fuerte["t"] + 0.9)
    piezas = []
    if la - a > 0.05:
        piezas.append((a, la, 1.0))
    piezas.append((la, lb, 0.5))
    if b - lb > 0.05:
        piezas.append((lb, b, 1.0))
    return piezas


def foco_promedio(foco, a, b):
    xs = [f["x"] for f in foco if a <= f["t"] <= b]
    return sum(xs) / len(xs) if xs else 0.5


# ----------------------------------------------------------------------------- gráficos (Pillow)

def fuente(ruta, tam):
    from PIL import ImageFont
    for r in (ruta, FUENTE_TEXTO, "georgia.ttf", "arial.ttf"):
        try:
            return ImageFont.truetype(r, tam)
        except OSError:
            continue
    return ImageFont.load_default()


def texto_envuelto(draw, texto, fnt, ancho_max):
    palabras, lineas, actual = texto.split(), [], ""
    for p in palabras:
        prueba = (actual + " " + p).strip()
        if draw.textlength(prueba, font=fnt) <= ancho_max:
            actual = prueba
        else:
            if actual:
                lineas.append(actual)
            actual = p
    if actual:
        lineas.append(actual)
    return lineas


def dibujar_centrado(draw, lineas, fnt, y, ancho, color, sombra=6):
    for linea in lineas:
        w = draw.textlength(linea, font=fnt)
        x = (ancho - w) / 2
        draw.text((x, y), linea, font=fnt, fill=color, stroke_width=sombra, stroke_fill=(0, 0, 0, 230))
        y += int(fnt.size * 1.18)
    return y


def capa_textos(ruta, ancho, alto, titulo, subtitulo):
    from PIL import Image, ImageDraw
    img = Image.new("RGBA", (ancho, alto), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    franja = int(alto * 0.20) if alto > ancho else int(alto * 0.22)
    for i in range(franja):  # degradé oscuro arriba y abajo para que el texto se lea
        a = int(200 * (1 - i / franja) ** 1.6)
        d.line([(0, i), (ancho, i)], fill=(0, 0, 0, a))
        d.line([(0, alto - 1 - i), (ancho, alto - 1 - i)], fill=(0, 0, 0, a))
    margen = int(ancho * 0.07)
    if titulo:
        tam = int(ancho * (0.075 if alto > ancho else 0.045))
        f = fuente(FUENTE_TITULO, tam)
        dibujar_centrado(d, texto_envuelto(d, titulo.upper(), f, ancho - 2 * margen), f,
                         int(alto * (0.075 if alto > ancho else 0.05)), ancho, (232, 194, 122, 255))
    if subtitulo:
        tam = int(ancho * (0.045 if alto > ancho else 0.026))
        f = fuente(FUENTE_TEXTO, tam)
        lineas = texto_envuelto(d, subtitulo, f, ancho - 2 * margen)
        y = alto - int(alto * 0.06) - len(lineas) * int(tam * 1.18)
        dibujar_centrado(d, lineas, f, y, ancho, (238, 232, 220, 255), sombra=4)
    img.save(ruta)


def capa_cierre(ruta, ancho, alto, texto):
    from PIL import Image, ImageDraw
    img = Image.new("RGBA", (ancho, alto), (5, 4, 3, 215))
    d = ImageDraw.Draw(img)
    f1 = fuente(FUENTE_TITULO, int(ancho * (0.11 if alto > ancho else 0.07)))
    f2 = fuente(FUENTE_TEXTO, int(ancho * (0.05 if alto > ancho else 0.03)))
    y = int(alto * 0.40)
    y = dibujar_centrado(d, ["BLACK BREATH"], f1, y, ancho, (232, 194, 122, 255))
    dibujar_centrado(d, texto_envuelto(d, texto, f2, ancho * 0.86), f2, y + int(alto * 0.02), ancho, (238, 232, 220, 255), 3)
    img.save(ruta)


# ----------------------------------------------------------------------------- armado

def armar(args):
    global FFMPEG, FFPROBE
    FFMPEG = buscar_ffmpeg()
    FFPROBE = os.path.join(os.path.dirname(FFMPEG), "ffprobe.exe" if os.name == "nt" else "ffprobe")
    if not os.path.exists(FFPROBE):
        FFPROBE = shutil.which("ffprobe") or FFPROBE

    video = os.path.abspath(args.video)
    datos = cargar_marcadores(video)
    dur, ancho_in, alto_in, tiene_audio = info_video(video)
    cortes = elegir_cortes(datos.get("marcadores", []), dur, args.duracion)
    plan = []
    for c in cortes:
        for (a, b, f) in piezas_con_camara_lenta(c, not args.sin_camara_lenta):
            plan.append({"a": a, "b": b, "factor": f, "foco": foco_promedio(datos.get("foco", []), a, b)})

    total = sum((p["b"] - p["a"]) / p["factor"] for p in plan)
    print("Video %.1f s -> %d piezas, %.1f s editado" % (dur, len(plan), total))
    for p in plan:
        print("  %6.2f - %6.2f  x%.1f" % (p["a"], p["b"], p["factor"]))
    if args.solo_plan:
        return None

    ancho, alto = TAMANIOS[args.formato]
    salida_dir = os.path.abspath(args.salida or os.path.dirname(video))
    os.makedirs(salida_dir, exist_ok=True)
    base = os.path.join(salida_dir, os.path.splitext(os.path.basename(video))[0] + "_" + args.formato)
    titulo = args.titulo if args.titulo is not None else datos.get("escena", "")
    tmp = tempfile.mkdtemp(prefix="estudio_edit_")
    textos = os.path.join(tmp, "textos.png")
    cierre = os.path.join(tmp, "cierre.png")
    capa_textos(textos, ancho, alto, titulo, args.subtitulo or "")
    capa_cierre(cierre, ancho, alto, args.cierre)

    filtros = []
    etiquetas = []
    for i, p in enumerate(plan):
        f = p["factor"]
        v = "[0:v]trim=start=%.3f:end=%.3f,setpts=(PTS-STARTPTS)/%.3f" % (p["a"], p["b"], f)
        if args.formato == "vertical" and args.estilo == "recorte":
            cw = int(alto_in * 9 / 16) // 2 * 2
            x = int(min(max(p["foco"] * ancho_in - cw / 2, 0), ancho_in - cw))
            v += ",crop=%d:%d:%d:0,scale=%d:%d" % (cw, alto_in, x, ancho, alto)
        elif args.formato != "horizontal" and args.zoom > 1.0:
            # Acerca la acción: recorta los costados siguiendo el foco (las unidades se ven más grandes).
            cw = int(ancho_in / args.zoom) // 2 * 2
            x = int(min(max(p["foco"] * ancho_in - cw / 2, 0), ancho_in - cw))
            v += ",crop=%d:%d:%d:0" % (cw, alto_in, x)
        filtros.append(v + ",fps=30,format=yuv420p[v%d]" % i)
        dur_p = (p["b"] - p["a"]) / f
        if tiene_audio:
            a = "[0:a]atrim=start=%.3f:end=%.3f,asetpts=PTS-STARTPTS" % (p["a"], p["b"])
            if f != 1.0:
                a += ",atempo=%.3f" % f
            filtros.append(a + ",aresample=48000[a%d]" % i)
        else:
            filtros.append("anullsrc=r=48000:cl=stereo,atrim=duration=%.3f[a%d]" % (dur_p, i))
        etiquetas.append("[v%d][a%d]" % (i, i))
    filtros.append("%sconcat=n=%d:v=1:a=1[vc][ac]" % ("".join(etiquetas), len(plan)))

    if args.formato == "vertical" and args.estilo == "recorte":
        filtros.append("[vc]null[base]")
    else:
        filtros.append("[vc]split[vf][vb]")
        # El fondo se desenfoca a un cuarto de resolución: mismo aspecto y mucho más rápido.
        if args.formato != "horizontal":
            filtros.append("[vb]scale=-2:%d,crop=%d:%d,gblur=sigma=9,scale=%d:%d[fondo]" % (alto // 4, ancho // 4, alto // 4, ancho, alto))
        else:
            filtros.append("[vb]scale=%d:%d,gblur=sigma=9,scale=%d:%d[fondo]" % (ancho // 4, alto // 4, ancho, alto))
        filtros.append("[vf]scale=%d:-2[frente]" % ancho)
        filtros.append("[fondo][frente]overlay=(W-w)/2:(H-h)/2[base]")
    fin_cierre = total
    inicio_cierre = max(0.0, total - 2.2)
    filtros.append("[1:v]format=rgba[txt]")
    filtros.append("[base][txt]overlay=0:0:shortest=1[contexto]")
    filtros.append("[2:v]format=rgba,fade=t=in:st=%.2f:d=0.5:alpha=1[cierre]" % inicio_cierre)
    filtros.append("[contexto][cierre]overlay=0:0:enable='gte(t,%.2f)':shortest=1[vout]" % inicio_cierre)

    entradas = ["-i", video, "-loop", "1", "-t", "%.3f" % total, "-i", textos, "-loop", "1", "-t", "%.3f" % total, "-i", cierre]
    if args.musica and os.path.exists(args.musica):
        entradas += ["-stream_loop", "-1", "-i", args.musica]
        filtros.append("[3:a]volume=0.32,atrim=duration=%.3f,aresample=48000[mus]" % total)
        filtros.append("[ac][mus]amix=inputs=2:duration=first:dropout_transition=0:normalize=0[mez]")
        filtros.append("[mez]afade=t=out:st=%.2f:d=1.2[aout]" % max(0.0, fin_cierre - 1.2))
    else:
        filtros.append("[ac]afade=t=out:st=%.2f:d=1.2[aout]" % max(0.0, fin_cierre - 1.2))

    destino = base + ".mp4"
    cmd = [FFMPEG, "-y", "-hide_banner", "-loglevel", "error"] + entradas + [
        "-filter_complex", ";".join(filtros), "-map", "[vout]", "-map", "[aout]",
        "-r", "30"] + codec_video() + ["-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart", "-t", "%.3f" % total, destino]
    ejecutar(cmd)

    # Portada: el golpe más fuerte, ya ubicado en el tiempo del video editado.
    t_portada, acumulado, mejor = total * 0.4, 0.0, -1
    for c in cortes:
        for e in c["eventos"]:
            if peso(e) > mejor:
                mejor = peso(e)
                offset = 0.0
                for p in plan:
                    if p["a"] <= e["t"] <= p["b"]:
                        t_portada = offset + (e["t"] - p["a"]) / p["factor"]
                        break
                    offset += (p["b"] - p["a"]) / p["factor"]
    ejecutar([FFMPEG, "-y", "-hide_banner", "-loglevel", "error", "-ss", "%.2f" % min(t_portada, total - 0.1),
              "-i", destino, "-frames:v", "1", "-q:v", "2", base + "_portada.jpg"])

    with open(base + "_post.txt", "w", encoding="utf-8") as f:
        f.write(texto_post(datos, titulo) + "\n")
    with open(base + "_plan.json", "w", encoding="utf-8") as f:
        json.dump({"origen": video, "formato": args.formato, "estilo": args.estilo, "duracion": total, "piezas": plan},
                  f, ensure_ascii=False, indent=2)
    shutil.rmtree(tmp, ignore_errors=True)
    print("Listo:", destino)
    return destino


def texto_post(datos, titulo):
    marc = datos.get("marcadores", [])
    muertes = [m for m in marc if m.get("tipo") == "muerte"]
    criticos = [m for m in marc if m.get("tipo") == "critico"]
    eventos = [m.get("detalle") for m in marc if m.get("tipo") == "evento" and m.get("detalle")]
    lineas = [titulo.strip() or "Black Breath"]
    if eventos:
        lineas.append("En el camino: " + ", ".join(dict.fromkeys(eventos)) + ".")
    if muertes:
        m = muertes[-1]
        lineas.append("%s derriba a %s." % (m.get("actor") or "Un héroe", m.get("objetivo") or "su enemigo"))
    if criticos:
        lineas.append("%d golpes críticos en una sola pelea." % len(criticos) if len(criticos) > 1 else "Un crítico que cambia la pelea.")
    lineas.append("")
    lineas.append("Black Breath — RPG táctico de caravana. Wishlist en Steam.")
    lineas.append("#BlackBreath #indiegame #tacticalrpg #gamedev #darkfantasy #turnbased")
    return "\n".join(lineas)


def main():
    for flujo in (sys.stdout, sys.stderr):
        try:
            flujo.reconfigure(encoding="utf-8", errors="replace")
        except (AttributeError, ValueError):
            pass
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("video")
    p.add_argument("--formato", choices=list(TAMANIOS), default="vertical")
    p.add_argument("--estilo", choices=["marco", "recorte"], default="marco")
    p.add_argument("--duracion", type=float, default=25.0)
    p.add_argument("--zoom", type=float, default=1.3, help="vertical/cuadrado con marco: acerca la acción (1 = sin zoom)")
    p.add_argument("--titulo", default=None)
    p.add_argument("--subtitulo", default="")
    p.add_argument("--cierre", default="Wishlist en Steam")
    p.add_argument("--musica", default="")
    p.add_argument("--sin-camara-lenta", action="store_true")
    p.add_argument("--salida", default="")
    p.add_argument("--solo-plan", action="store_true")
    armar(p.parse_args())


if __name__ == "__main__":
    main()
