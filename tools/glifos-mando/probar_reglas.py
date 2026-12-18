# Prueba las reglas de Assets/Scripts/Sistema/Mando/TextoMando.cs sobre textos sueltos (una linea por texto).
# Uso:  python probar_reglas.py RUTA/TextoMando.cs < textos.txt
# Muestra con "*" las lineas que cambian; los glifos aparecen como <Sur>, <Oeste>, etc.
# Es una aproximacion en Python de las regex de .NET: sirve para revisar redaccion, no reemplaza probar en Unity.
import re
import sys

TECLAS = {"C": "Norte", "I": "CrucetaArriba", "M": "CrucetaDerecha", "R": "CrucetaAbajo", "H": "CrucetaIzquierda"}
CADENA = r'(@"(?:[^"]|"")*"|"(?:[^"\\]|\\.)*")'


def cadena_cs(token):
    if token.startswith('@"'):
        return token[2:-1].replace('""', '"')
    cuerpo = re.sub(r"\\u([0-9a-fA-F]{4})", lambda m: chr(int(m.group(1), 16)), token[1:-1])
    return cuerpo.replace("\\\\", "\x00").replace('\\"', '"').replace("\x00", "\\")


def cargar(ruta):
    fuente = open(ruta, encoding="utf-8").read()
    bloque = fuente[fuente.index("Disparadores ="):fuente.index("};", fuente.index("Disparadores ="))]
    disparadores = [cadena_cs(t) for t in re.findall(CADENA, bloque)]
    reglas = []
    for m in re.finditer(r"^\s*R\(" + CADENA + r",\s*" + CADENA + r"(,\s*true)?\);", fuente, re.M):
        reglas.append((re.compile(cadena_cs(m.group(1))), cadena_cs(m.group(2)), bool(m.group(3))))
    return disparadores, reglas


def adaptar(texto, disparadores, reglas):
    if not any(d in texto for d in disparadores):
        return texto
    resultado = texto
    for patron, plantilla, con_tecla in reglas:
        if not patron.search(resultado):
            continue
        if con_tecla:
            def reemplazo(m, plantilla=plantilla):
                salida = plantilla.replace("{K}", "{" + TECLAS[m.groups()[-1]] + "}")
                return salida.replace("$1", m.group(1)) if len(m.groups()) > 1 else salida
            resultado = patron.sub(reemplazo, resultado)
        else:
            resultado = patron.sub(re.sub(r"\$(\d)", r"\\\1", plantilla), resultado)
    return re.sub(r"\{([A-Za-z]+)\}", r"<\1>", resultado)


def main():
    disparadores, reglas = cargar(sys.argv[1])
    print(len(reglas), "reglas", file=sys.stderr)
    for linea in sys.stdin:
        linea = linea.rstrip("\n")
        if linea:
            salida = adaptar(linea, disparadores, reglas)
            print(("* " if salida != linea else "  ") + salida)


if __name__ == "__main__":
    main()
