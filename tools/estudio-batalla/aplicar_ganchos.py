"""Aplica (o verifica) los ganchos de una línea que necesita el Estudio de Batalla.

Uso:
    python tools/estudio-batalla/aplicar_ganchos.py [raiz_del_proyecto] [--verificar]

Es idempotente: si un gancho ya está, no lo repite. Respeta BOM y fin de línea de cada archivo.
Todos los ganchos llaman a EstudioBatalla.ModoEstudio, que fuera del editor y del build del Estudio
queda apagado (devuelve los valores originales).
"""
import io
import os
import sys

GANCHOS = [
    (
        "Assets/Scripts/AdministradorEscenas.cs",
        "  public void FinDeBatalla(int resultado)\n  {\n",
        "    if (EstudioBatalla.ModoEstudio.InterceptarFinDeBatalla(resultado)) return; // Estudio de Batalla\n",
    ),
    (
        "Assets/Scripts/SaveSystem/SaveGameService.cs",
        "  public static bool TryWriteSaveFile(SaveFileData saveFileData, out string error, string path = null)\n  {\n    error = string.Empty;\n",
        "    if (EstudioBatalla.ModoEstudio.Activo) { error = \"Modo Estudio: no se guarda.\"; return false; } // Estudio de Batalla\n",
    ),
    (
        "Assets/Scripts/SaveSystem/SaveSlots.cs",
        "  public static bool TryWritePreview(int slot, byte[] jpgBytes)\n  {\n",
        "    if (EstudioBatalla.ModoEstudio.Activo) { return false; } // Estudio de Batalla\n",
    ),
    (
        "Assets/Scripts/Analytics/RuntimeAnalytics.cs",
        "    private static bool EnsureProviderReady()\n    {\n",
        "        if (EstudioBatalla.ModoEstudio.Activo) return false; // Estudio de Batalla: sin métricas\n",
    ),
    (
        "Assets/Scripts/Campania/CampaignManager.cs",
        "    int yaPasotuto = PlayerPrefs.GetInt(\"Tutorial_Terminado\");\n",
        "    if (EstudioBatalla.ModoEstudio.Activo) yaPasotuto = 1; // Estudio de Batalla: nunca tutorial\n",
    ),
    (
        "Assets/Scripts/Habilidades/SuerteCombate.cs",
        "   internal static int AjustarD20YaTirado(Unidad duenio, int primerDado)\n   {\n",
        "      primerDado = EstudioBatalla.ModoEstudio.AjustarD20(duenio, primerDado); // Estudio de Batalla\n",
    ),
    (
        "Assets/Scripts/BattleManager.cs",
        "  public void ReforzarFocoCamaraImpacto(Unidad causante, Unidad objetivo, bool esCritico, bool causaMuerte)\n  {\n",
        "    EstudioBatalla.ModoEstudio.NotificarImpacto(causante, objetivo, esCritico, causaMuerte); // Estudio de Batalla\n",
    ),
    (
        "Assets/Scripts/Campania/CatalogoEventosCampania.cs",
        "        List<int> idsEventosExcluidos,\n        out int idEvento)\n    {\n",
        "        if (EstudioBatalla.ModoEstudio.EventoForzado(out idEvento)) return true; // Estudio de Batalla\n",
    ),
]


def leer(ruta):
    with open(ruta, "rb") as f:
        datos = f.read()
    bom = datos.startswith(b"\xef\xbb\xbf")
    texto = datos.decode("utf-8-sig")
    crlf = "\r\n" in texto
    return texto.replace("\r\n", "\n"), bom, crlf


def escribir(ruta, texto, bom, crlf):
    if crlf:
        texto = texto.replace("\n", "\r\n")
    datos = texto.encode("utf-8")
    if bom:
        datos = b"\xef\xbb\xbf" + datos
    with open(ruta, "wb") as f:
        f.write(datos)


def main():
    try:
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    except (AttributeError, ValueError):
        pass
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    verificar = "--verificar" in sys.argv
    raiz = os.path.abspath(args[0] if args else os.path.join(os.path.dirname(__file__), "..", ".."))
    faltan = 0
    for rel, ancla, linea in GANCHOS:
        ruta = os.path.join(raiz, rel)
        if not os.path.exists(ruta):
            print("FALTA ARCHIVO", rel)
            faltan += 1
            continue
        texto, bom, crlf = leer(ruta)
        if linea.strip() in texto:
            print("ya está   ", rel)
            continue
        if texto.count(ancla) != 1:
            print("NO ENCONTRADO (%d coincidencias)" % texto.count(ancla), rel)
            faltan += 1
            continue
        if verificar:
            print("falta     ", rel)
            faltan += 1
            continue
        texto = texto.replace(ancla, ancla + linea, 1)
        escribir(ruta, texto, bom, crlf)
        print("aplicado  ", rel)
    sys.exit(1 if faltan else 0)


if __name__ == "__main__":
    main()
