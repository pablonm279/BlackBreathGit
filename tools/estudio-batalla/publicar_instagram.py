"""Publica en Instagram (Reels) los videos que Pablo aprobó. Nunca publica nada que no esté aprobado.

Flujo de carpetas (en Documentos/Black Breath Estudio/Publicaciones):
    Pendientes/<id>/   video.mp4, portada.jpg, post.txt, meta.json   <- los deja el agente
    Aprobados/<id>/                                                   <- Pablo mueve acá lo que acepta
    Publicados/<id>/   + resultado.json                               <- lo mueve este script
    Rechazados/<id>/                                                  <- opcional, para que el agente aprenda

Uso:
    python tools/estudio-batalla/publicar_instagram.py --probar      # revisa configuración y token, no publica
    python tools/estudio-batalla/publicar_instagram.py               # publica el aprobado más viejo
    python tools/estudio-batalla/publicar_instagram.py --todos

Configuración (fuera del repo): Documentos/Black Breath Estudio/instagram.json
    {
      "ig_user_id": "1784...",            // id de la cuenta profesional de Instagram
      "access_token": "EAAG...",           // token de larga duración con instagram_content_publish
      "graph_version": "v21.0"
    }

Usa la API oficial de Instagram (Content Publishing, subida reanudable de Reels), sin servidor intermedio.
NOTA: no se pudo probar contra una cuenta real al escribirlo; correr primero con --probar.
"""
import argparse
import json
import os
import shutil
import sys
import time
import urllib.error
import urllib.parse
import urllib.request

DOCS = os.path.join(os.path.expanduser("~"), "Documents", "Black Breath Estudio")
PUB = os.path.join(DOCS, "Publicaciones")
CONFIG = os.path.join(DOCS, "instagram.json")


def cargar_config():
    if not os.path.exists(CONFIG):
        sys.exit("Falta " + CONFIG + " (ver la cabecera de este script).")
    with open(CONFIG, encoding="utf-8") as f:
        c = json.load(f)
    for k in ("ig_user_id", "access_token"):
        if not c.get(k):
            sys.exit("Falta '%s' en %s" % (k, CONFIG))
    c.setdefault("graph_version", "v21.0")
    return c


def pedir(metodo, url, datos=None, cabeceras=None, cuerpo=None):
    if datos is not None:
        cuerpo = urllib.parse.urlencode(datos).encode("utf-8")
    req = urllib.request.Request(url, data=cuerpo, method=metodo, headers=cabeceras or {})
    try:
        with urllib.request.urlopen(req, timeout=600) as r:
            return json.loads(r.read().decode("utf-8") or "{}")
    except urllib.error.HTTPError as e:
        detalle = e.read().decode("utf-8", "replace")
        raise RuntimeError("HTTP %d en %s: %s" % (e.code, url.split("?")[0], detalle))


def probar(c):
    g = "https://graph.facebook.com/%s/%s" % (c["graph_version"], c["ig_user_id"])
    r = pedir("GET", g + "?" + urllib.parse.urlencode({"fields": "username,name", "access_token": c["access_token"]}))
    print("Cuenta OK:", r.get("username"), "-", r.get("name"))
    lim = pedir("GET", g + "/content_publishing_limit?" + urllib.parse.urlencode(
        {"fields": "quota_usage,config", "access_token": c["access_token"]}))
    print("Cupo de publicación:", json.dumps(lim.get("data", lim), ensure_ascii=False))


def publicar_reel(c, video, texto):
    base = "https://graph.facebook.com/%s" % c["graph_version"]
    tok = c["access_token"]
    contenedor = pedir("POST", "%s/%s/media" % (base, c["ig_user_id"]), {
        "media_type": "REELS", "upload_type": "resumable", "caption": texto,
        "share_to_feed": "true", "access_token": tok})
    cid = contenedor["id"]
    tam = os.path.getsize(video)
    with open(video, "rb") as f:
        datos = f.read()
    pedir("POST", "https://rupload.facebook.com/ig-api-upload/%s/%s" % (c["graph_version"], cid),
          cabeceras={"Authorization": "OAuth " + tok, "offset": "0", "file_size": str(tam)}, cuerpo=datos)

    for _ in range(60):  # hasta ~10 minutos de procesamiento
        estado = pedir("GET", "%s/%s?%s" % (base, cid, urllib.parse.urlencode({"fields": "status_code,status", "access_token": tok})))
        codigo = estado.get("status_code")
        if codigo == "FINISHED":
            break
        if codigo in ("ERROR", "EXPIRED"):
            raise RuntimeError("Instagram rechazó el video: " + json.dumps(estado, ensure_ascii=False))
        time.sleep(10)
    else:
        raise RuntimeError("Instagram no terminó de procesar el video a tiempo.")

    pub = pedir("POST", "%s/%s/media_publish" % (base, c["ig_user_id"]), {"creation_id": cid, "access_token": tok})
    return {"contenedor": cid, "media_id": pub.get("id")}


def aprobados():
    carpeta = os.path.join(PUB, "Aprobados")
    if not os.path.isdir(carpeta):
        return []
    items = [os.path.join(carpeta, d) for d in os.listdir(carpeta) if os.path.isdir(os.path.join(carpeta, d))]
    return sorted(items, key=os.path.getmtime)


def publicar_carpeta(c, carpeta):
    video = os.path.join(carpeta, "video.mp4")
    post = os.path.join(carpeta, "post.txt")
    if not os.path.exists(video):
        raise RuntimeError("Falta video.mp4 en " + carpeta)
    texto = open(post, encoding="utf-8").read().strip() if os.path.exists(post) else ""
    print("Publicando", os.path.basename(carpeta), "...")
    res = publicar_reel(c, video, texto)
    res["fecha"] = time.strftime("%Y-%m-%d %H:%M:%S")
    with open(os.path.join(carpeta, "resultado.json"), "w", encoding="utf-8") as f:
        json.dump(res, f, ensure_ascii=False, indent=2)
    destino = os.path.join(PUB, "Publicados", os.path.basename(carpeta))
    os.makedirs(os.path.dirname(destino), exist_ok=True)
    shutil.move(carpeta, destino)
    print("Publicado:", res.get("media_id"))


def main():
    for flujo in (sys.stdout, sys.stderr):
        try:
            flujo.reconfigure(encoding="utf-8", errors="replace")
        except (AttributeError, ValueError):
            pass
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("--probar", action="store_true")
    p.add_argument("--todos", action="store_true")
    a = p.parse_args()
    for sub in ("Pendientes", "Aprobados", "Publicados", "Rechazados"):
        os.makedirs(os.path.join(PUB, sub), exist_ok=True)
    c = cargar_config()
    if a.probar:
        probar(c)
        return
    lista = aprobados()
    if not lista:
        print("No hay videos aprobados en", os.path.join(PUB, "Aprobados"))
        return
    for carpeta in (lista if a.todos else lista[:1]):
        publicar_carpeta(c, carpeta)


if __name__ == "__main__":
    main()
