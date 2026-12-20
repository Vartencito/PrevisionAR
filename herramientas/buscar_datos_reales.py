"""Busca en el cambio (diff contra la rama base) datos de un documento real que no deben entrar al repositorio.

Regla 6 de CLAUDE.md: nada de un cliente entra al repo, salvo un caso dorado aprobado por el responsable. Al trabajar
con un PRPA, fotos o un informe real, la IA anota en un archivo de "huellas" FUERA del repositorio los datos que no
pueden aparecer (importes, nombres, CUIL, fechas, números de beneficio). Antes de cada commit o PR corre:

    git fetch
    python herramientas/buscar_datos_reales.py --huellas <scratchpad>/huellas.txt

Revisa las líneas agregadas desde que la rama salió de la base, los archivos nuevos sin agregar y los mensajes de
commit. Los archivos binarios (imágenes, PDF, planillas) no se pueden leer: cualquiera nuevo o modificado se informa.

El archivo de huellas tiene un dato por línea; las líneas que empiezan con # son comentarios. Los importes, CUIL y
fechas se comparan por sus dígitos, así "12345,67", "12.345,67" y "12_345.67m" son la misma huella, igual que
"20-12345678-9" y "20123456789"; una fecha dd/mm/aaaa también se busca como aaaa-mm-dd. Los textos, sin mayúsculas.
--permitir excluye archivos por patrón; los casos dorados no lo necesitan, porque sus datos viven fuera del repositorio.

Códigos de salida: 0 limpio, 1 encontró algo, 2 no pudo revisar. La salida muestra las huellas encontradas: es dato
real, no se copia a un PR, un issue ni un informe.
"""

from __future__ import annotations

import argparse
import fnmatch
import re
import subprocess
import sys
from pathlib import Path

# Un número con menos dígitos (por ejemplo "120" o "2016") aparece en cualquier lado: no sirve como huella.
MINIMO_DE_DIGITOS = 5
# Números con separadores de miles, decimales, CUIL (guiones) y fechas (barras).
NUMERO = re.compile(r"\d[\d.,_/\-]*\d")
FECHA = re.compile(r"(\d{1,2})[/.\-](\d{1,2})[/.\-](\d{4})")


def digitos(texto: str) -> str:
    return re.sub(r"[^\d]", "", texto)


def es_numerica(huella: str) -> bool:
    return re.fullmatch(r"[\d.,_/\-\s$]+", huella) is not None


def sin_ceros_finales(texto: str) -> str:
    """Dígitos sin los ceros del final: el PRPA imprime "31234,560000" y "…,6400" donde la huella dice "31234,56"."""
    return digitos(texto).rstrip("0")


def variantes(huella: str) -> set[str]:
    """Los dígitos de la huella (sin ceros finales) y, si es una fecha dd/mm/aaaa, también ddmmaaaa y aaaammdd."""
    resultado = {sin_ceros_finales(huella)}
    if m := FECHA.fullmatch(huella.strip()):
        dia, mes, anio = m.group(1).zfill(2), m.group(2).zfill(2), m.group(3)
        resultado |= {f"{dia}{mes}{anio}".rstrip("0"), f"{anio}{mes}{dia}".rstrip("0")}
    return resultado


def leer_huellas(texto: str) -> tuple[set[str], list[str], list[str]]:
    """Devuelve (huellas numéricas en dígitos, huellas de texto en minúsculas, huellas descartadas por cortas)."""
    numericas: set[str] = set()
    textos: list[str] = []
    cortas: list[str] = []
    for linea in texto.splitlines():
        huella = linea.strip()
        if not huella or huella.startswith("#"):
            continue
        if es_numerica(huella):
            if len(sin_ceros_finales(huella)) < MINIMO_DE_DIGITOS:
                cortas.append(huella)
            else:
                numericas |= variantes(huella)
        elif len(huella) >= 4:
            textos.append(huella.lower())
        else:
            cortas.append(huella)
    return numericas, textos, cortas


def lineas_agregadas(diff: str):
    """Recorre un diff unificado y devuelve (archivo, número de línea nueva, texto) de cada línea agregada.

    Los encabezados "+++" solo cuentan fuera de un bloque "@@": una línea agregada que empieza con "++" es contenido.
    """
    archivo = None
    numero = 0
    en_bloque = False
    for linea in diff.splitlines():
        if linea.startswith("diff --git "):
            archivo, en_bloque = None, False
        elif not en_bloque and linea.startswith("+++ "):
            ruta = linea[4:].strip().strip('"')
            archivo = ruta[2:] if ruta.startswith("b/") else None
        elif linea.startswith("@@"):
            m = re.search(r"\+(\d+)", linea)
            numero = int(m.group(1)) if m else 0
            en_bloque = True
        elif en_bloque and archivo and linea.startswith("+"):
            yield archivo, numero, linea[1:]
            numero += 1
        elif en_bloque and archivo and not linea.startswith("-"):
            numero += 1


def candidatos(numero: str) -> set[str]:
    """Los dígitos del número y, si son varios importes en inglés pegados por coma ("12345.67,98765.43"), los de cada uno.

    Se compara por igualdad, no por "contiene": un importe corto no tiene que aparecer adentro de otro más largo.
    """
    resultado = {sin_ceros_finales(numero)}
    partes = numero.split(",")
    if len(partes) > 2 or (len(partes) == 2 and all("." in parte for parte in partes)):
        resultado |= {sin_ceros_finales(parte) for parte in partes if "." in parte}
    return {r for r in resultado if len(r) >= MINIMO_DE_DIGITOS}


def buscar_en_texto(texto: str, numericas: set[str], textos: list[str]) -> list[str]:
    hallazgos = []
    for numero in NUMERO.findall(texto):
        hallazgos.extend(numero for _ in candidatos(numero) & numericas)
    minusculas = texto.lower()
    hallazgos.extend(huella for huella in textos if huella in minusculas)
    return hallazgos


def buscar(diff: str, numericas: set[str], textos: list[str], permitidos: list[str]) -> list[tuple[str, int, str]]:
    hallazgos = []
    for archivo, numero, texto in lineas_agregadas(diff):
        if any(fnmatch.fnmatch(archivo, patron) for patron in permitidos):
            continue
        hallazgos.extend((archivo, numero, huella) for huella in buscar_en_texto(texto, numericas, textos))
    return hallazgos


def git(*argumentos: str) -> str:
    return subprocess.run(["git", "-c", "core.quotepath=off", *argumentos], capture_output=True, check=True,
                          text=True, encoding="utf-8", errors="replace").stdout


def revisar(args) -> int:
    raiz = Path(git("rev-parse", "--show-toplevel").strip())
    huellas = Path(args.huellas).resolve()
    if raiz.resolve() in huellas.parents:
        print("El archivo de huellas está dentro del repositorio: movelo afuera (por ejemplo, al scratchpad).", file=sys.stderr)
        return 2

    numericas, textos, cortas = leer_huellas(huellas.read_text(encoding="utf-8"))
    for huella in cortas:
        print(f"Aviso: la huella {huella!r} es muy corta para buscarla sin falsos positivos; no se buscó.", file=sys.stderr)

    if args.todo:
        return revisar_todo(raiz, numericas, textos, args.permitir)

    # Desde donde la rama salió de la base: lo que cambió en la base después no es de este cambio.
    desde = git("merge-base", args.base, "HEAD").strip()
    diff = git("diff", "--unified=0", desde)
    hallazgos = buscar(diff, numericas, textos, args.permitir)

    binarios = [l.split("\t")[2] for l in git("diff", "--numstat", desde).splitlines() if l.startswith("-\t-\t")]
    for archivo in (a for a in git("ls-files", "-z", "--others", "--exclude-standard").split("\0") if a):
        if any(fnmatch.fnmatch(archivo, patron) for patron in args.permitir):
            continue
        try:
            contenido = (raiz / archivo).read_text(encoding="utf-8")
        except UnicodeDecodeError:
            binarios.append(archivo)
            continue
        for numero, texto in enumerate(contenido.splitlines(), start=1):
            hallazgos.extend((archivo, numero, huella) for huella in buscar_en_texto(texto, numericas, textos))

    for numero, mensaje in enumerate(git("log", f"{desde}..HEAD", "--format=%B").splitlines(), start=1):
        hallazgos.extend(("(mensajes de commit)", numero, huella) for huella in buscar_en_texto(mensaje, numericas, textos))

    for archivo, numero, huella in hallazgos:
        print(f"{archivo}:{numero}: aparece la huella {huella}")
    binarios = [b for b in binarios if not any(fnmatch.fnmatch(b, patron) for patron in args.permitir)]
    for archivo in binarios:
        print(f"{archivo}: archivo binario nuevo o modificado; no se puede revisar: confirmá que no tenga datos reales.")
    if hallazgos or binarios:
        print(f"{len(hallazgos)} dato(s) de un documento real y {len(binarios)} binario(s) en el cambio. "
              "Sacalos o, si es un caso dorado aprobado, usá --permitir.")
        return 1
    print("No aparece ninguna huella en el cambio.")
    return 0


def revisar_todo(raiz: Path, numericas: set[str], textos: list[str], permitidos: list[str]) -> int:
    """Revisa todos los archivos del repositorio, no solo el cambio (para auditar lo que ya está publicado)."""
    hallazgos = []
    for archivo in (a for a in git("ls-files", "-z").split("\0") if a):
        if any(fnmatch.fnmatch(archivo, patron) for patron in permitidos):
            continue
        try:
            contenido = (raiz / archivo).read_text(encoding="utf-8")
        except (UnicodeDecodeError, OSError):
            continue
        for numero, texto in enumerate(contenido.splitlines(), start=1):
            hallazgos.extend((archivo, numero, huella) for huella in buscar_en_texto(texto, numericas, textos))
    for archivo, numero, huella in hallazgos:
        print(f"{archivo}:{numero}: aparece la huella {huella}")
    print(f"{len(hallazgos)} aparición(es) en {len({h[0] for h in hallazgos})} archivo(s).")
    return 1 if hallazgos else 0


def main(argumentos: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--huellas", required=True, help="archivo con un dato por línea, fuera del repositorio")
    parser.add_argument("--base", default="origin/main", help="rama contra la que se compara (por defecto origin/main)")
    parser.add_argument("--todo", action="store_true", help="revisa todo el repositorio, no solo el cambio")
    parser.add_argument("--permitir", action="append", default=[], help="patrón de archivo excluido (caso dorado aprobado)")
    args = parser.parse_args(argumentos)
    sys.stdout.reconfigure(encoding="utf-8")
    try:
        return revisar(args)
    except (OSError, subprocess.CalledProcessError) as error:
        print(f"No se pudo revisar: {error}", file=sys.stderr)
        return 2


if __name__ == "__main__":
    sys.exit(main())
