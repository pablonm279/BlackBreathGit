# Genera los atlas de glifos de mando (128 px por celda, 8 columnas x 3 filas, lienzo 1024x512).
# El orden de las celdas coincide con el enum GlifoMando (sin "Ninguno").
import sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter

CELDA = 128
SS = 4  # supersampling para bordes suaves
FUENTE = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"

ORDEN = [
    "Sur", "Este", "Oeste", "Norte",
    "HombroIzq", "HombroDer", "GatilloIzq", "GatilloDer",
    "StickIzqClic", "StickDerClic", "Vista", "Menu",
    "CrucetaArriba", "CrucetaDerecha", "CrucetaAbajo", "CrucetaIzquierda",
    "Cruceta", "StickIzq", "StickDer",
    "HombroDerCrucetaArriba", "HombroDerCrucetaDerecha", "HombroDerCrucetaAbajo", "HombroDerCrucetaIzquierda",
]

FONDO = (34, 32, 31, 255)
BORDE = (226, 220, 206, 255)
BLANCO = (245, 242, 235, 255)
TENUE = (120, 114, 104, 255)

FAMILIAS = {
    "Xbox": {
        "cara": {"Sur": ("A", (106, 196, 52)), "Este": ("B", (226, 64, 64)),
                 "Oeste": ("X", (66, 146, 230)), "Norte": ("Y", (240, 196, 44))},
        "hombro": ("LB", "RB"), "gatillo": ("LT", "RT"), "clic": ("LS", "RS"),
        "estilo_cara": "letra_color",
    },
    "SteamDeck": {
        "cara": {"Sur": ("A", BLANCO), "Este": ("B", BLANCO), "Oeste": ("X", BLANCO), "Norte": ("Y", BLANCO)},
        "hombro": ("L1", "R1"), "gatillo": ("L2", "R2"), "clic": ("L3", "R3"),
        "estilo_cara": "letra_color",
    },
    "PlayStation": {
        "cara": {"Sur": ("cruz", (124, 178, 232)), "Este": ("circulo", (255, 102, 102)),
                 "Oeste": ("cuadrado", (230, 143, 214)), "Norte": ("triangulo", (64, 224, 176))},
        "hombro": ("L1", "R1"), "gatillo": ("L2", "R2"), "clic": ("L3", "R3"),
        "estilo_cara": "forma",
    },
}


def fuente(px):
    return ImageFont.truetype(FUENTE, int(px * SS))


def texto_centrado(d, cx, cy, texto, px, color):
    f = fuente(px)
    caja = d.textbbox((0, 0), texto, font=f)
    w, h = caja[2] - caja[0], caja[3] - caja[1]
    d.text((cx * SS - w / 2 - caja[0], cy * SS - h / 2 - caja[1]), texto, font=f, fill=color)


def circulo(d, cx, cy, r, relleno, borde=None, ancho=0):
    s = SS
    if borde is not None:
        d.ellipse([(cx - r - ancho) * s, (cy - r - ancho) * s, (cx + r + ancho) * s, (cy + r + ancho) * s], fill=borde)
    d.ellipse([(cx - r) * s, (cy - r) * s, (cx + r) * s, (cy + r) * s], fill=relleno)


def rect_redondeado(d, x0, y0, x1, y1, radio, relleno, borde=None, ancho=0):
    s = SS
    if borde is not None:
        d.rounded_rectangle([(x0 - ancho) * s, (y0 - ancho) * s, (x1 + ancho) * s, (y1 + ancho) * s],
                            radius=(radio + ancho) * s, fill=borde)
    d.rounded_rectangle([x0 * s, y0 * s, x1 * s, y1 * s], radius=radio * s, fill=relleno)


def cara(d, fam, nombre, cx=64, cy=64, r=50):
    simbolo, color = FAMILIAS[fam]["cara"][nombre]
    circulo(d, cx, cy, r, FONDO, BORDE, 5)
    if FAMILIAS[fam]["estilo_cara"] == "letra_color":
        texto_centrado(d, cx, cy + 1, simbolo, r * 1.25, color)
        return
    s = SS
    g = 9  # grosor de trazo
    if simbolo == "cruz":
        a = r * 0.5
        d.line([(cx - a) * s, (cy - a) * s, (cx + a) * s, (cy + a) * s], fill=color, width=g * s)
        d.line([(cx - a) * s, (cy + a) * s, (cx + a) * s, (cy - a) * s], fill=color, width=g * s)
    elif simbolo == "circulo":
        a = r * 0.52
        d.ellipse([(cx - a) * s, (cy - a) * s, (cx + a) * s, (cy + a) * s], outline=color, width=g * s)
    elif simbolo == "cuadrado":
        a = r * 0.46
        d.rectangle([(cx - a) * s, (cy - a) * s, (cx + a) * s, (cy + a) * s], outline=color, width=g * s)
    elif simbolo == "triangulo":
        a = r * 0.58
        pts = [(cx, cy - a), (cx + a * 0.95, cy + a * 0.62), (cx - a * 0.95, cy + a * 0.62)]
        d.line([(x * s, y * s) for x, y in pts + [pts[0]]], fill=color, width=g * s, joint="curve")


def hombro(d, etiqueta):
    rect_redondeado(d, 10, 34, 118, 94, 22, FONDO, BORDE, 5)
    texto_centrado(d, 64, 64, etiqueta, 40, BLANCO)


def gatillo(d, etiqueta):
    s = SS
    # Forma de gatillo: arriba redondeado, abajo recto.
    d.rounded_rectangle([(20 - 5) * s, (14 - 5) * s, (108 + 5) * s, (116 + 5) * s], radius=40 * s, fill=BORDE)
    d.rounded_rectangle([20 * s, 14 * s, 108 * s, 116 * s], radius=36 * s, fill=FONDO)
    texto_centrado(d, 64, 70, etiqueta, 40, BLANCO)


def stick_clic(d, etiqueta):
    circulo(d, 64, 64, 50, FONDO, BORDE, 5)
    s = SS
    d.ellipse([28 * s, 28 * s, 100 * s, 100 * s], outline=TENUE, width=4 * s)
    texto_centrado(d, 64, 65, etiqueta, 36, BLANCO)


def flecha(d, cx, cy, direccion, tam, color):
    s = SS
    if direccion == "arriba":
        pts = [(cx, cy - tam), (cx + tam, cy), (cx - tam, cy)]
    elif direccion == "abajo":
        pts = [(cx, cy + tam), (cx + tam, cy), (cx - tam, cy)]
    elif direccion == "izquierda":
        pts = [(cx - tam, cy), (cx, cy - tam), (cx, cy + tam)]
    else:
        pts = [(cx + tam, cy), (cx, cy - tam), (cx, cy + tam)]
    d.polygon([(x * s, y * s) for x, y in pts], fill=color)


def stick(d, letra):
    circulo(d, 64, 64, 50, FONDO, BORDE, 5)
    for direccion, (dx, dy) in {"arriba": (0, -33), "abajo": (0, 33), "izquierda": (-33, 0), "derecha": (33, 0)}.items():
        flecha(d, 64 + dx, 64 + dy, direccion, 9, TENUE)
    circulo(d, 64, 64, 22, (60, 57, 54, 255), BLANCO, 3)
    texto_centrado(d, 64, 65, letra, 26, BLANCO)


def cruceta(d, activa, cx=64, cy=64, escala=1.0):
    s = SS
    brazo = 19 * escala
    largo = 52 * escala
    borde = 5
    # Silueta con borde
    for (x0, y0, x1, y1), extra in [((cx - brazo, cy - largo, cx + brazo, cy + largo), borde),
                                     ((cx - largo, cy - brazo, cx + largo, cy + brazo), borde)]:
        d.rounded_rectangle([(x0 - extra) * s, (y0 - extra) * s, (x1 + extra) * s, (y1 + extra) * s], radius=8 * s, fill=BORDE)
    for x0, y0, x1, y1 in [(cx - brazo, cy - largo, cx + brazo, cy + largo), (cx - largo, cy - brazo, cx + largo, cy + brazo)]:
        d.rounded_rectangle([x0 * s, y0 * s, x1 * s, y1 * s], radius=6 * s, fill=FONDO)
    brazos = {
        "arriba": (cx - brazo + 3, cy - largo + 3, cx + brazo - 3, cy - brazo * 0.6),
        "abajo": (cx - brazo + 3, cy + brazo * 0.6, cx + brazo - 3, cy + largo - 3),
        "izquierda": (cx - largo + 3, cy - brazo + 3, cx - brazo * 0.6, cy + brazo - 3),
        "derecha": (cx + brazo * 0.6, cy - brazo + 3, cx + largo - 3, cy + brazo - 3),
    }
    for direccion, (x0, y0, x1, y1) in brazos.items():
        encendido = activa == "todas" or activa == direccion
        if encendido:
            d.rounded_rectangle([x0 * s, y0 * s, x1 * s, y1 * s], radius=4 * s, fill=BLANCO)
        mx, my = (x0 + x1) / 2, (y0 + y1) / 2
        flecha(d, mx, my, direccion, 8 * escala, FONDO if encendido else TENUE)


def vista(d, fam):
    if fam == "PlayStation":
        rect_redondeado(d, 30, 22, 98, 106, 20, FONDO, BORDE, 5)
        s = SS
        for x in (50, 64, 78):
            d.line([x * s, 44 * s, x * s, 84 * s], fill=BLANCO, width=5 * s)
        return
    circulo(d, 64, 64, 50, FONDO, BORDE, 5)
    s = SS
    d.rectangle([36 * s, 38 * s, 78 * s, 72 * s], outline=BLANCO, width=6 * s)
    d.rectangle([50 * s, 56 * s, 92 * s, 90 * s], fill=FONDO)
    d.rectangle([50 * s, 56 * s, 92 * s, 90 * s], outline=BLANCO, width=6 * s)


def menu(d, fam):
    s = SS
    if fam == "PlayStation":
        rect_redondeado(d, 30, 22, 98, 106, 20, FONDO, BORDE, 5)
    else:
        circulo(d, 64, 64, 50, FONDO, BORDE, 5)
    for y in (46, 64, 82):
        d.line([40 * s, y * s, 88 * s, y * s], fill=BLANCO, width=7 * s)


def combinado(d, fam, direccion):
    cruceta(d, direccion, cx=56, cy=70, escala=0.86)
    etiqueta = FAMILIAS[fam]["hombro"][1]
    rect_redondeado(d, 66, 6, 124, 42, 12, FONDO, BORDE, 4)
    texto_centrado(d, 95, 24, etiqueta, 24, BLANCO)


def dibujar(fam, nombre):
    img = Image.new("RGBA", (CELDA * SS, CELDA * SS), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    f = FAMILIAS[fam]
    if nombre in ("Sur", "Este", "Oeste", "Norte"):
        cara(d, fam, nombre)
    elif nombre == "HombroIzq":
        hombro(d, f["hombro"][0])
    elif nombre == "HombroDer":
        hombro(d, f["hombro"][1])
    elif nombre == "GatilloIzq":
        gatillo(d, f["gatillo"][0])
    elif nombre == "GatilloDer":
        gatillo(d, f["gatillo"][1])
    elif nombre == "StickIzqClic":
        stick_clic(d, f["clic"][0])
    elif nombre == "StickDerClic":
        stick_clic(d, f["clic"][1])
    elif nombre == "Vista":
        vista(d, fam)
    elif nombre == "Menu":
        menu(d, fam)
    elif nombre.startswith("HombroDerCruceta"):
        combinado(d, fam, nombre[len("HombroDerCruceta"):].lower())
    elif nombre.startswith("Cruceta"):
        resto = nombre[len("Cruceta"):].lower()
        cruceta(d, resto if resto else "todas")
    elif nombre == "StickIzq":
        stick(d, "L")
    elif nombre == "StickDer":
        stick(d, "R")
    else:
        raise ValueError(nombre)
    return img.resize((CELDA, CELDA), Image.LANCZOS)


def sangrar_color(img):
    # Copia el color de los bordes hacia los pixeles transparentes para evitar halos oscuros al filtrar.
    rgb = img.convert("RGB")
    alfa = img.split()[3]
    mascara = alfa.point(lambda a: 255 if a > 8 else 0)
    base = Image.new("RGB", img.size, (0, 0, 0))
    base.paste(rgb, mask=mascara)
    acumulado = base
    cubierto = mascara
    for _ in range(8):
        expandido = acumulado.filter(ImageFilter.MaxFilter(3))
        nuevo = cubierto.filter(ImageFilter.MaxFilter(3))
        borde = Image.eval(Image.merge("RGB", (nuevo, nuevo, nuevo)), lambda v: v)
        acumulado = Image.composite(acumulado, expandido, cubierto)
        cubierto = nuevo
    resultado = acumulado.convert("RGBA")
    resultado.putalpha(alfa)
    return resultado


def main(destino):
    for fam in FAMILIAS:
        atlas = Image.new("RGBA", (1024, 512), (0, 0, 0, 0))
        for i, nombre in enumerate(ORDEN):
            celda = dibujar(fam, nombre)
            atlas.alpha_composite(celda, ((i % 8) * CELDA, (i // 8) * CELDA))
        atlas = sangrar_color(atlas)
        atlas.save(f"{destino}/GlifosMando_{fam}.png", optimize=True)
        print("ok", fam)


if __name__ == "__main__":
    main(sys.argv[1])
