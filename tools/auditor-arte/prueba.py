"""Prueba aislada con índice temporal. No modifica el proyecto ni crea commits."""
from pathlib import Path
import json
import shutil
import subprocess
import sys
import tempfile
import os

ROOT = Path(__file__).resolve().parents[2]
PROGRAMA = "tools/auditor-arte/unidades.py"
GANCHO = ".githooks/pre-commit"


def ejecutar(*cmd, rechazo=False):
    salida = subprocess.run(cmd, cwd=repo, capture_output=True, env=entorno)
    if rechazo:
        assert salida.returncode == 1 and b"Auditor de Arte" in salida.stderr, salida.stderr
    elif salida.returncode:
        raise RuntimeError((cmd, salida.stderr, salida.stdout))
    return salida.stdout.decode().strip()


def agregar(ruta, contenido="prueba"):
    destino = repo / ruta
    destino.parent.mkdir(parents=True, exist_ok=True)
    destino.write_text(contenido, encoding="utf-8")
    ejecutar("git", "add", "--", ruta)


def probar():
    ejecutar("git", "init", "-q")
    ejecutar("git", "config", "core.hooksPath", ".githooks")
    for ruta in (PROGRAMA, GANCHO, "tools/check-mojibake.ps1", ".gitattributes"):
        (repo / ruta).parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(ROOT / ruta, repo / ruta)
    (repo / GANCHO).chmod(0o755)
    base = repo / "tools/auditor-arte/base-2026-12-14.json"
    original = "Assets/Resources/AlabarderoV1/Atlas.png"
    agregar(original, "existía antes del auditor")
    base.write_text(json.dumps({original: ejecutar("git", "rev-parse", ":" + original)}), encoding="utf-8")
    for ruta in ["Assets/Generated/ItemIcons/pocion.png", "Assets/Resources/VFX/Humo.png",
                 "Assets/Resources/PanelRegion/Marco.png", "Assets/Resources/Glain/Fondo.png",
                 "Assets/Resources/Alabardero/marca_zona_control.png",
                 "Assets/Scripts/Clases/Duelista/_ItemsExclusivos/Item.png",
                 "Assets/Scripts/Clases/Duelista/Actividades/Actividad.png",
                 "Assets/Prefabs/Prefabs NPC/Zona/Bestia/VFXllamada.png",
                 "Assets/Resources/DuelistaV7/1/p1.png.meta", "Assets/Resources/DuelistaV7/voz.wav",
                 "Assets/Prefabs/Prefabs NPC/Zona/Bestia/Bestia.prefab",
                 "Assets/Scripts/Clases/Duelista/ClaseDuelista.cs"]:
        agregar(ruta)
    gancho = ("git", "hook", "run", "pre-commit")
    ejecutar(*gancho)
    print("OK: cambios ajenos al arte de unidades y versión inicial intacta")
    agregar(original, "cambio posterior")
    ejecutar(*gancho, rechazo=True)
    print("OK: modificación de una pieza anterior al auditor")
    archivos = [original, "Assets/Resources/DuelistaV7/2/p11.png",
                "Assets/Resources/Enemigos48/Dríada Quemada/A/p0.png",
                "Assets/Prefabs/Prefabs NPC/Zona/Ladrón/Retrato.png",
                "Assets/Scripts/Clases/Caballero/Aparienciasalternativas/idle.PNG",
                "Assets/Resources/Visual/FichaDuelista2.png", "Assets/Resources/Enemigos48/Dríada Quemada/A/clips.csv",
                "Assets/Arte/Unidades/Nueva/pose.psd"]
    for archivo in archivos:
        agregar(archivo)
    ejecutar(*gancho, rechazo=True)
    registrar = (sys.executable, PROGRAMA, "registrar", "--auditor", "prueba-aislada",
                 "--referencias", "Ejemplos de prueba", "--observaciones", "Datos ficticios",
                 "--estilo", "APROBADO", "--trazo", "Contorno variable como en la manga de la Duelista",
                 "--sombras", "Masas oscuras como en el torso del Caballero 1",
                 "--textura", "Desgaste puntual como en las botas de la Duelista",
                 "--luces", "Brillos aislados como en el metal del Caballero 2")
    conjunto = "En grupo a 230 px, el jubón une sombras como Caballero 1, la capa conserva el trazo de Duelista 1 y las placas los cortes de Caballero 2."
    falta_grupo = subprocess.run([*registrar, "--definicion", "Rasgos visibles en ambas escalas", original],
                                 cwd=repo, capture_output=True, env=entorno)
    assert falta_grupo.returncode == 2 and b"--conjunto" in falta_grupo.stderr
    registrar += ("--conjunto", conjunto)
    # Sin el quinto campo, la interfaz de registro debe rechazar la solicitud.
    falta = subprocess.run([*registrar, original], cwd=repo, capture_output=True, env=entorno)
    assert falta.returncode == 2 and b"--definicion" in falta.stderr, falta.stderr
    registrar += ("--definicion", "En el mismo cuadro a tamaño nativo y a 230 px, se conserva el ojo "
                  "y se separan los dedos del guante igual que en el original.")
    for valor in ("APROBADO", "<sin comparar>", registrar[-3]):
        ejecutar(*registrar[:-1], valor, original, rechazo=True)
    ejecutar(*registrar[:-1], "  ", original, rechazo=True)
    # Pruebas de integración con arte ficticio, sin acceder a los recursos del juego.
    caso = {"caso": "Ataque", "movimiento": "Arco de brazo", "dictamen": "APROBADO",
            "duelista": "Extensión comparable a Estocada", "calidad": "Apoyo fijo y peso adelantado",
            "sincronia": "Contacto en la señal de combate", "transicion": "Recoge el brazo al volver a guardia",
            "prueba": "Escena de prueba, 0.3 s"}
    informe = {"unidad": "Ejemplo", "apariencia": "A", "fuentes": "Controlador de prueba",
               "dictamen": "APROBADO", "previstos": ["Ataque", "Reacción"],
               "casos": [caso, dict(caso, caso="Reacción", movimiento="Retroceso corto",
                                    duelista="Esquiva con talón fijo", prueba="Escena de prueba, 1.2 s")]}
    documento = repo / "prueba.json"
    registrar_animacion = (*registrar, "--animacion", str(documento))
    for recurso in [*archivos[:3], archivos[6], "Assets/Arte/Unidades/Nueva/ataque.anim",
                    "Assets/Resources/CanalizadorV2/1Rig.bytes",
                    "Assets/Resources/AnimacionesIlustradas/Nueva/impacto.png"]:
        # Que el archivo exista evita confundir otra causa de rechazo con el requisito de animación.
        p = repo / recurso
        if not p.exists():
            p.parent.mkdir(parents=True, exist_ok=True)
            p.write_text("prueba", encoding="utf-8")
        ejecutar(*registrar, recurso, rechazo=True)
    documento.write_text(json.dumps(dict(informe, casos=[caso])), encoding="utf-8")
    ejecutar(*registrar_animacion, original, rechazo=True)
    documento.write_text(json.dumps(informe), encoding="utf-8")
    ficha = ejecutar(*registrar_animacion, *archivos[:-1])
    ejecutar("git", "add", "--", ficha)
    ejecutar(*gancho, rechazo=True)
    ficha2 = ejecutar(*registrar, archivos[-1])
    ejecutar(*gancho, rechazo=True)
    contenido = (repo / ficha2).read_text(encoding="utf-8")
    for caso in ("anterior", "corregir", "incompleto", "sin_definicion", "sin_grupo", "sin_escala", "una_clase", "viejo", "sin_pelirrojo", "otra_duelista", "generica", "duplicada", "repetido"):
        datos = json.loads(contenido)
        if caso == "anterior":
            del datos["estilo"]
        elif caso == "corregir":
            datos["estilo"]["dictamen"] = "CORREGIR"
        elif caso == "incompleto":
            del datos["estilo"]["sombras"]
        elif caso == "sin_definicion":
            del datos["estilo"]["definicion"]
        elif caso == "sin_grupo":
            del datos["estilo"]["conjunto"]
        elif caso == "sin_escala":
            datos["estilo"]["conjunto"] = "Como Duelista 1, Caballero 1 y Caballero 2"
        elif caso == "una_clase":
            datos["estilo"]["conjunto"] = "Solo con la Duelista a 230 px"
        elif caso == "viejo":
            datos["estilo"]["conjunto"] = "Con Alabardero y Duelista a 230 px"
        elif caso == "sin_pelirrojo":
            datos["estilo"]["conjunto"] = conjunto.replace("Caballero 2", "Alabardero 2")
        elif caso == "otra_duelista":
            datos["estilo"]["conjunto"] = conjunto.replace("Duelista 1", "Duelista 2")
        elif caso == "generica":
            datos["estilo"]["definicion"] = "OK"
        elif caso == "duplicada":
            datos["estilo"]["definicion"] = datos["estilo"]["trazo"]
        else:
            datos["estilo"]["luces"] = datos["estilo"]["textura"]
        agregar(ficha2, json.dumps(datos))
        ejecutar(*gancho, rechazo=True)
    print("OK: exige definición y conjunto en registro e índice y bloquea evidencia incompleta o repetida")
    # La ilustración estática sí puede registrarse por separado sin animación.
    assert "animacion" not in json.loads(contenido)
    agregar(ficha2, contenido)
    ejecutar(*gancho)
    print("OK: sin ficha, lote parcial, ficha fuera del índice y lote aprobado")
    original_ficha = (repo / ficha).read_text(encoding="utf-8")
    for fallo in ("ausente", "sin_caso", "pendiente", "duplicado", "generico", "sin_prueba", "sin_duelista", "rechazo"):
        datos = json.loads(original_ficha)
        anim = datos["animacion"]
        if fallo == "ausente":
            del datos["animacion"]
        elif fallo == "sin_caso":
            anim["casos"].pop()
        elif fallo == "pendiente":
            anim["casos"][0]["dictamen"] = "PENDIENTE"
        elif fallo == "duplicado":
            anim["casos"][1]["caso"] = "Ataque"
        elif fallo == "generico":
            anim["casos"][1]["movimiento"] = "  ARCO DE BRAZO "
        elif fallo == "sin_prueba":
            del anim["casos"][0]["prueba"]
        elif fallo == "sin_duelista":
            anim["casos"][0]["duelista"] = "<referencia>"
        else:
            anim["dictamen"] = "CORREGIR"
        agregar(ficha, json.dumps(datos))
        ejecutar(*gancho, rechazo=True)
    agregar(ficha, original_ficha)
    ejecutar(*gancho)
    print("OK: cobertura de animaciones, comparación con la Duelista y evidencia por acción")
    (repo / archivos[0]).write_text("otra versión", encoding="utf-8")
    ejecutar(*gancho)
    ejecutar("git", "add", "--", archivos[0])
    ejecutar(*gancho, rechazo=True)
    print("OK: distingue el índice del disco e invalida la versión modificada")


if __name__ == "__main__":
    entorno = {k: v for k, v in os.environ.items() if not k.startswith("GIT_")}
    with tempfile.TemporaryDirectory(prefix="bb-arte-") as temporal:
        repo = Path(temporal)
        probar()
