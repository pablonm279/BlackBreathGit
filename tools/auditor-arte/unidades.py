"""Control local del arte de unidades. Ejecutar desde la raíz de Unity."""
import argparse
import json
from pathlib import Path, PurePosixPath
import re
import subprocess
import sys
import uuid

REGISTRO = "AuditoriaUnidades/"
CRITERIOS = ("trazo", "sombras", "textura", "luces", "definicion", "conjunto")
BASE = Path(__file__).with_name("base-2026-12-14.json")
ARTE = set(".png .jpg .jpeg .tga .tif .tiff .psd .psb .pdn .kra .ase .aseprite .webp .svg .gif .bmp .exr .fbx .glb .gltf .obj .blend .anim .spriteatlas .spriteatlasv2".split())
CLASES = r"(acechador|alabardero|caballero|canalizador|duelista|explorador|purificadora)"
EXCLUIR = set("vfx efectos iconos items _itemsexclusivos habilidades actividades ui audio retratosui _objetosdebatalla trampaAlientoNegro trampaimprovisada miradamasacre".lower().split())


def es_unidad(ruta):
    p = PurePosixPath(ruta.casefold())
    partes = p.parts
    if len(partes) < 4 or partes[0] != "assets" or EXCLUIR.intersection(partes[2:-1]):
        return False
    nombre = p.stem
    if nombre.startswith(("vfx", "icono", "ic_", "fondo", "marco", "marca_", "proyectil")):
        return False
    if nombre in {"fogata", "ecodivino", "escudofe", "corrosionproyectil", "lanzatribal_proy",
                  "trampa_improvisada", "llamarrefuerzos", "lenguetazo", "milicianos"}:
        return False
    arte = p.suffix in ARTE
    carpeta = partes[2]
    if partes[1] == "resources":
        if re.fullmatch(CLASES + r"v\d+", carpeta) or re.fullmatch(r"enemigos\d*", carpeta):
            return arte or p.name in {"clips.csv", "poses.csv"} or p.name.endswith("rig.bytes")
        if carpeta in {"unidades", "animacionesilustradas", "alabardero"}:
            return arte
        return arte and carpeta == "visual" and bool(re.fullmatch("ficha" + CLASES + r"\d+", nombre))
    if partes[1:3] == ("prefabs", "prefabs npc"):
        return arte and len(partes) >= 5
    if partes[1:3] == ("scripts", "clases") and len(partes) >= 5:
        return arte and (len(partes) == 5 or partes[4].startswith("apariencia"))
    return arte and partes[1:3] == ("arte", "unidades")


def requiere_animacion(ruta):
    """Detectar recursos de movimiento conocidos, sin incluir retratos ni efectos."""
    if not es_unidad(ruta):
        return False
    p = PurePosixPath(ruta.casefold())
    if p.suffix == ".anim" or p.name in {"clips.csv", "poses.csv"} or p.name.endswith("rig.bytes"):
        return True
    if p.parts[1] != "resources":
        return False
    carpeta = p.parts[2]
    if carpeta == "animacionesilustradas":
        return True
    if re.fullmatch(CLASES + r"v\d+|enemigos\d*", carpeta):
        return bool(re.fullmatch(r"(?:[pai]?\d+|atlas\d*|impulso)", p.stem))
    return False


def evidencia(valor):
    texto = " ".join(valor.casefold().split()) if isinstance(valor, str) else ""
    if texto.startswith("<") or texto in {"aprobado", "ok", "corregir", "pendiente"}:
        return ""
    return texto


def animacion_documentada(informe):
    """Comprueba la cobertura declarada. El auditor verifica inventario y movimiento en Unity."""
    if not isinstance(informe, dict) or informe.get("dictamen") != "APROBADO":
        return False
    if not all(evidencia(informe.get(k)) for k in ("unidad", "apariencia", "fuentes")):
        return False
    previstos = informe.get("previstos")
    casos = informe.get("casos")
    if not isinstance(previstos, list) or not previstos or not isinstance(casos, list):
        return False
    pendientes = {evidencia(nombre) for nombre in previstos}
    if "" in pendientes or len(pendientes) != len(previstos):
        return False
    movimientos = set()
    for caso in casos:
        if not isinstance(caso, dict) or caso.get("dictamen") != "APROBADO":
            return False
        nombre = evidencia(caso.get("caso"))
        movimiento = evidencia(caso.get("movimiento"))
        if nombre not in pendientes or not movimiento or movimiento in movimientos:
            return False
        campos = ("duelista", "calidad", "sincronia", "transicion", "prueba")
        detalles = {evidencia(caso.get(k)) for k in campos}
        if "" in detalles or len(detalles) != len(campos):
            return False
        pendientes.remove(nombre)
        movimientos.add(movimiento)
    return not pendientes


def git(*args, entrada=None):
    return subprocess.check_output(["git", *args], input=entrada)


def cambios():
    # El índice es la versión que se va a confirmar. Una copia local distinta no cuenta.
    datos = git("diff", "--cached", "--raw", "--no-abbrev", "--no-renames",
                "--diff-filter=AMT", "-z").decode("utf-8").split("\0")
    return {ruta: cabecera.split()[3] for cabecera, ruta in zip(datos[::2], datos[1::2])}


def estilo_documentado(estilo):
    # Solo valida el registro. La comparación visual corresponde al auditor.
    if not isinstance(estilo, dict) or estilo.get("dictamen") != "APROBADO":
        return False
    evidencias = set()
    for criterio in CRITERIOS:
        texto = estilo.get(criterio)
        if not isinstance(texto, str):
            return False
        texto = " ".join(texto.casefold().split())
        if not texto or texto in {"aprobado", "ok", "corregir", "pendiente"} or texto.startswith("<"):
            return False
        if criterio == "conjunto":
            # Evidencia explícita de las tres apariencias vigentes. La decisión visual es humana o del auditor.
            modelos = (r"\bduelista[ _-]*1\b", r"\bcaballero[ _-]*1\b", r"\bcaballero[ _-]*2\b")
            if not (all(re.search(p, texto) for p in modelos)
                    and re.search(r"\b[1-9][0-9]*\s*(?:px|p[ií]xeles)\b", texto)):
                return False
        evidencias.add(texto)
    return len(evidencias) == len(CRITERIOS)


def verificar():
    indice = cambios()
    pendientes = {ruta: oid for ruta, oid in indice.items() if es_unidad(ruta)}
    if not pendientes:
        return 0
    # Trabajo que ya estaba en disco al activar el flujo, sin aprobación retroactiva.
    base = json.loads(BASE.read_text(encoding="utf-8"))
    pendientes = {ruta: oid for ruta, oid in pendientes.items() if base.get(ruta) != oid}
    if not pendientes:
        return 0
    for ruta, oid in indice.items():
        if not ruta.startswith(REGISTRO) or not ruta.endswith(".json"):
            continue
        ficha = json.loads(git("cat-file", "blob", oid))
        if (not isinstance(ficha, dict) or ficha.get("dictamen") != "APROBADO"
                or not estilo_documentado(ficha.get("estilo"))
                or not all(isinstance(ficha.get(k), str) and ficha[k].strip()
                           for k in ("auditor", "referencias", "observaciones"))
                or not isinstance(ficha.get("archivos"), dict)):
            continue
        if ("animacion" in ficha or any(map(requiere_animacion, ficha["archivos"]))) and not animacion_documentada(ficha.get("animacion")):
            continue
        for archivo, revisado in ficha["archivos"].items():
            if archivo in pendientes and pendientes[archivo] == revisado:
                del pendientes[archivo]
    if pendientes:
        print("[Auditor de Arte] Falta revisión para esta versión de las unidades:", file=sys.stderr)
        for ruta in list(pendientes)[:20]:
            print("  " + ruta, file=sys.stderr)
        if len(pendientes) > 20:
            print(f"  ... y {len(pendientes) - 20} más.", file=sys.stderr)
        print("Incluí la ficha APROBADO con trazo, sombras, textura, luces, definición y conjunto (Duelista 1, Caballero 1, Caballero 2 y altura en px). Ver AUDITOR_DE_ARTE.md.", file=sys.stderr)
        if any(map(requiere_animacion, pendientes)):
            print("Falta una ficha de animación válida con todos los casos aprobados frente a la Duelista (--animacion).", file=sys.stderr)
        return 1
    return 0


def registrar(args):
    if not all(x.strip() for x in (args.auditor, args.referencias, args.observaciones)):
        raise ValueError("Faltan datos de la revisión independiente.")
    estilo = {"dictamen": args.estilo, **{k: getattr(args, k) for k in CRITERIOS}}
    if not estilo_documentado(estilo):
        raise ValueError("El estilo requiere aprobación y cinco comparaciones distintas y --conjunto con Duelista 1, Caballero 1, Caballero 2 y altura en px.")
    rutas = []
    for archivo in args.archivos:
        p = Path(archivo)
        ruta = p.resolve().relative_to(Path.cwd().resolve()).as_posix()
        if not es_unidad(ruta) or not p.is_file() or p.is_symlink() or "\n" in ruta:
            raise ValueError(f"No es un archivo de arte de unidad válido: {archivo}")
        rutas.append(ruta)
    animacion = None
    if args.animacion is not None:
        animacion = json.loads(args.animacion.read_text(encoding="utf-8-sig"))
        if not animacion_documentada(animacion):
            raise ValueError("Informe de animación incompleto, con casos repetidos o sin aprobación. Ver AUDITOR_DE_ARTE.md.")
    elif any(map(requiere_animacion, rutas)):
        raise ValueError("Estos recursos requieren --animacion con la revisión por caso frente a la Duelista.")
    # Aplicar los mismos filtros de Git que en git add, sin modificar el índice.
    hashes = git("hash-object", "--stdin-paths", entrada=("\n".join(rutas) + "\n").encode()).decode().splitlines()
    ficha = {"dictamen": "APROBADO", "estilo": estilo, "auditor": args.auditor, "referencias": args.referencias,
             "observaciones": args.observaciones, "archivos": dict(zip(rutas, hashes, strict=True))}
    if animacion is not None:
        ficha["animacion"] = animacion
    destino = Path(REGISTRO) / (uuid.uuid4().hex + ".json")
    destino.parent.mkdir(exist_ok=True)
    with destino.open("x", encoding="utf-8", newline="\n") as f:
        json.dump(ficha, f, ensure_ascii=False, indent=2)
        f.write("\n")
    print(destino.as_posix())


def main():
    cli = argparse.ArgumentParser(description=__doc__)
    sub = cli.add_subparsers(dest="accion", required=True)
    sub.add_parser("verificar")
    reg = sub.add_parser("registrar", help="Solo el auditor, después de abrir y aprobar estas piezas")
    reg.add_argument("--estilo", choices=["APROBADO"], required=True, help="Dictamen explícito del auditor")
    for campo in ("auditor", "referencias", "observaciones", *CRITERIOS):
        ayuda = ("Comparación visual a tamaño nativo y de combate, con rasgos y planos concretos."
                 if campo == "definicion" else "Vista del grupo, altura en px, Duelista 1, Caballero 1, Caballero 2 y variantes de clase."
                 if campo == "conjunto" else None)
        reg.add_argument("--" + campo, required=True, help=ayuda)
    reg.add_argument("--animacion", type=Path, metavar="INFORME.json",
                     help="Dictamen de movimiento por acción frente a la Duelista. Obligatorio para secuencias.")
    reg.add_argument("archivos", nargs="+")
    args = cli.parse_args()
    if git("rev-parse", "--show-prefix").strip():
        raise ValueError("Ejecutar desde la raíz del repositorio.")
    return verificar() if args.accion == "verificar" else registrar(args)


if __name__ == "__main__":
    try:
        sys.exit(main())
    except (OSError, ValueError, subprocess.CalledProcessError) as error:
        sys.exit(f"[Auditor de Arte] {error}")
