"""Carga automática de valores oficiales nuevos (ADR 0024, decisión 3 y PR 8).

Lo corre el flujo programado .github/workflows/valores-oficiales.yml (encendido por defecto; se apaga con la
variable del repositorio CARGA_AUTOMATICA_DE_VALORES = "no"). También se puede correr a mano:

    python herramientas/valores_oficiales.py              # solo informa
    python herramientas/valores_oficiales.py --escribir   # agrega las filas nuevas al CSV

Qué hace:
1. Valores mensuales de ANSES (R010): busca en el Boletín Oficial la resolución de ANSES del mes siguiente al último
   del CSV, lee movilidad, haber mínimo y máximo, bases imponibles y PBU del texto oficial y los controla:
   - cada importe en números tiene que coincidir con el mismo importe escrito en letras;
   - cada importe tiene que ser el del mes anterior por la movilidad (con 2 centavos de margen por redondeo).
   Si todo cierra, agrega la fila. Si algo no cierra, no escribe nada y lo informa (el flujo abre un issue).
2. Índices de actualización (R011): si aparece en el Boletín una disposición de la Subsecretaría de Seguridad Social
   que el CSV no tiene, lo informa para que se transcriba el anexo (rutina trimestral del ADR 0024): los índices vienen
   en un PDF y se carga lo impreso, no la capa de texto.
3. Salario mínimo (docs/conocimiento/series-para-reajuste/smvm.csv, #146): si aparece una resolución del Consejo del
   Salario Mínimo que el CSV no nombra, lo informa para transcribirla (trae su propio cronograma de meses).

Regla 1 de CLAUDE.md: los números salen solo del Boletín Oficial; nada se supone. Sin dependencias externas.
Salida: un JSON con "filas_nuevas", "problemas" (frenan la carga), "disposiciones_nuevas", "smvm_nuevas" y "avisos"
(fallas de red).
"""

from __future__ import annotations

import argparse
import csv
import datetime as dt
import html
import json
import re
import sys
import time
import urllib.error
import urllib.request
from dataclasses import dataclass, asdict
from decimal import Decimal, ROUND_HALF_UP
from pathlib import Path

RAIZ = Path(__file__).resolve().parent.parent
CSV_VALORES = RAIZ / "src" / "PrevisionAR.Web" / "ValoresOficiales" / "valores-mensuales.csv"
CSV_DISPOSICIONES = RAIZ / "src" / "PrevisionAR.Web" / "ValoresOficiales" / "disposiciones-de-indices.csv"
CSV_SMVM = RAIZ / "docs" / "conocimiento" / "series-para-reajuste" / "smvm.csv"
BOLETIN = "https://www.boletinoficial.gob.ar"
AGENTE = "PrevisionAR-valores-oficiales/1.0"
MARGEN_DE_REDONDEO = Decimal("0.02")

MESES = ["enero", "febrero", "marzo", "abril", "mayo", "junio", "julio", "agosto", "septiembre", "octubre",
         "noviembre", "diciembre"]


# ---------------------------------------------------------------------------------------------------------------------
# Lectura del texto oficial (puro: se prueba sin red)
# ---------------------------------------------------------------------------------------------------------------------

def texto_de_html(contenido: str) -> str:
    """Texto plano de una página del Boletín, con los espacios normalizados."""
    sin_codigo = re.sub(r"<script.*?</script>|<style.*?</style>", " ", contenido, flags=re.S | re.I)
    texto = html.unescape(re.sub(r"<[^>]+>", " ", sin_codigo))
    return re.sub(r"\s+", " ", texto.replace("\xa0", " ")).strip()


def decodificar(datos: bytes) -> str:
    try:
        return datos.decode("utf-8")
    except UnicodeDecodeError:
        return datos.decode("cp1252")


_UNIDADES = {
    "CERO": 0, "UN": 1, "UNO": 1, "UNA": 1, "DOS": 2, "TRES": 3, "CUATRO": 4, "CINCO": 5, "SEIS": 6, "SIETE": 7,
    "OCHO": 8, "NUEVE": 9, "DIEZ": 10, "ONCE": 11, "DOCE": 12, "TRECE": 13, "CATORCE": 14, "QUINCE": 15,
    "DIECISEIS": 16, "DIECISIETE": 17, "DIECIOCHO": 18, "DIECINUEVE": 19, "VEINTE": 20, "VEINTIUN": 21,
    "VEINTIUNO": 21, "VEINTIUNA": 21, "VEINTIDOS": 22, "VEINTITRES": 23, "VEINTICUATRO": 24, "VEINTICINCO": 25,
    "VEINTISEIS": 26, "VEINTISIETE": 27, "VEINTIOCHO": 28, "VEINTINUEVE": 29, "TREINTA": 30, "CUARENTA": 40,
    "CINCUENTA": 50, "SESENTA": 60, "SETENTA": 70, "OCHENTA": 80, "NOVENTA": 90, "CIEN": 100, "CIENTO": 100,
    "DOSCIENTOS": 200, "DOSCIENTAS": 200, "TRESCIENTOS": 300, "TRESCIENTAS": 300, "CUATROCIENTOS": 400,
    "CUATROCIENTAS": 400, "QUINIENTOS": 500, "QUINIENTAS": 500, "SEISCIENTOS": 600, "SEISCIENTAS": 600,
    "SETECIENTOS": 700, "SETECIENTAS": 700, "OCHOCIENTOS": 800, "OCHOCIENTAS": 800, "NOVECIENTOS": 900,
    "NOVECIENTAS": 900,
}


def _sin_acentos(texto: str) -> str:
    return texto.upper().translate(str.maketrans("ÁÉÍÓÚÜ", "AEIOUU"))


def entero_en_letras(palabras: str) -> int:
    """'TRES MILLONES CINCUENTA Y TRES MIL SEISCIENTOS VEINTIDOS' -> 3053622. Lanza ValueError si no entiende."""
    total = 0
    grupo = 0
    for palabra in _sin_acentos(palabras).replace(",", " ").split():
        if palabra == "Y":
            continue
        if palabra in _UNIDADES:
            grupo += _UNIDADES[palabra]
        elif palabra == "MIL":
            grupo = (grupo or 1) * 1000
            total += grupo
            grupo = 0
        elif palabra in ("MILLON", "MILLONES"):
            total = (total + (grupo or 1)) * 1_000_000
            grupo = 0
        else:
            raise ValueError(f"palabra desconocida: {palabra}")
    return total + grupo


def importe_en_letras(texto: str) -> Decimal:
    """'TRES MIL CON CUATRO CENTAVOS' -> 3000.04 (sin 'PESOS' adelante)."""
    partes = re.split(r"\bCON\b", _sin_acentos(texto), maxsplit=1)
    pesos = entero_en_letras(partes[0])
    centavos = 0
    if len(partes) == 2:
        centavos = entero_en_letras(re.sub(r"\bCENTAVOS?\b", " ", partes[1]))
    return Decimal(pesos) + Decimal(centavos) / 100


def numero(texto: str) -> Decimal:
    """'3.053.622,04' -> 3053622.04."""
    return Decimal(texto.replace(".", "").replace(",", "."))


@dataclass
class ValoresLeidos:
    mes: str  # "2026-12"
    movilidad: Decimal
    haber_minimo: Decimal
    haber_maximo: Decimal
    pbu: Decimal
    base_imponible_minima: Decimal
    base_imponible_maxima: Decimal
    norma: str
    fuente: str


# Los centavos a veces no se escriben: "PESOS NOVENTA Y NUEVE MIL OCHOCIENTOS CINCUENTA Y CINCO ($ 99.855)".
_IMPORTE = r"PESOS\s+(?P<letras>[A-ZÁÉÍÓÚÜ ,]+?)\s*\(\s*\$\s*(?P<numero>\d{1,3}(?:\.\d{3})*(?:,\d{2})?)\s*\)"


def _importes_del_articulo(texto: str, numero_de_articulo: int) -> list[tuple[Decimal, Decimal]]:
    """Pares (en números, en letras) de un artículo de la resolución."""
    inicio = re.search(rf"ART[IÍ]CULO\s+{numero_de_articulo}\s*[°º]?\s*\.?\s*-", texto)
    if inicio is None:
        raise ValueError(f"no está el artículo {numero_de_articulo}")
    siguiente = re.search(rf"ART[IÍ]CULO\s+{numero_de_articulo + 1}\s*[°º]?\s*\.?\s*-", texto[inicio.end():])
    cuerpo = texto[inicio.end(): inicio.end() + siguiente.start()] if siguiente else texto[inicio.end():]
    return [(numero(m.group("numero")), importe_en_letras(m.group("letras"))) for m in re.finditer(_IMPORTE, cuerpo)]


def mes_de_la_resolucion(texto: str) -> str | None:
    """'2026-12' si el texto es la resolución mensual de valores (art. 1 con el haber mínimo); si no, None."""
    m = re.search(r"haber m[ií]nimo garantizado vigente a partir del mes de (\w+) de (\d{4})", texto, flags=re.I)
    if m is None or m.group(1).lower() not in MESES:
        return None
    return f"{m.group(2)}-{MESES.index(m.group(1).lower()) + 1:02d}"


def leer_resolucion(texto: str, fuente: str) -> tuple[ValoresLeidos | None, list[str]]:
    """Lee la resolución mensual. Devuelve los valores, o None y la lista de problemas (nunca adivina)."""
    problemas: list[str] = []
    mes = mes_de_la_resolucion(texto)
    norma = re.search(r"Resoluci[oó]n\s+(\d+/\d{4})", texto)
    movilidad = re.search(r"(?P<letras>[A-ZÁÉÍÓÚÜ ]+?)\s+POR CIENTO\s*\(\s*(?P<numero>\d+,\d+)\s*%\s*\)", texto)
    if mes is None or norma is None or movilidad is None:
        return None, ["No se reconoce como la resolución mensual de valores de ANSES (falta el mes, el número o la movilidad)."]

    try:
        articulos = {n: _importes_del_articulo(texto, n) for n in (1, 2, 3, 4)}
    except ValueError as error:
        return None, [f"Res. ANSES {norma.group(1)}: {error}."]

    esperados = {1: 1, 2: 1, 3: 2, 4: 1}
    for n, cantidad in esperados.items():
        if len(articulos[n]) != cantidad:
            problemas.append(f"Res. ANSES {norma.group(1)}, art. {n}: se esperaban {cantidad} importes y hay {len(articulos[n])}.")
    for n, pares in articulos.items():
        for en_numeros, en_letras in pares:
            if en_numeros != en_letras:
                problemas.append(f"Res. ANSES {norma.group(1)}, art. {n}: en números dice {en_numeros} y en letras {en_letras}.")
    try:
        movilidad_en_letras = importe_en_letras(re.sub(r"\bCENT[EÉ]SIMOS?\b", " ", movilidad.group("letras")))
    except ValueError:
        movilidad_en_letras = None
    if movilidad_en_letras != numero(movilidad.group("numero")):
        problemas.append(f"Res. ANSES {norma.group(1)}: la movilidad en números ({movilidad.group('numero')} %) no coincide con la escrita en letras.")
    if problemas:
        return None, problemas

    return ValoresLeidos(
        mes=mes,
        movilidad=numero(movilidad.group("numero")),
        haber_minimo=articulos[1][0][0],
        haber_maximo=articulos[2][0][0],
        base_imponible_minima=articulos[3][0][0],
        base_imponible_maxima=articulos[3][1][0],
        pbu=articulos[4][0][0],
        norma=f"Res. ANSES {norma.group(1)}",
        fuente=fuente,
    ), []


def controlar_con_el_mes_anterior(nuevo: ValoresLeidos, anterior: dict[str, str]) -> list[str]:
    """Cada importe tiene que ser el del mes anterior por la movilidad, con 2 centavos de margen."""
    factor = 1 + nuevo.movilidad / 100
    problemas = []
    for campo in ("haber_minimo", "haber_maximo", "pbu", "base_imponible_minima", "base_imponible_maxima"):
        esperado = (Decimal(anterior[campo]) * factor).quantize(Decimal("0.01"), ROUND_HALF_UP)
        leido = getattr(nuevo, campo)
        if abs(esperado - leido) > MARGEN_DE_REDONDEO:
            problemas.append(
                f"{nuevo.norma}: {campo} {leido} no es el de {anterior['mes']} ({anterior[campo]}) × {factor} = {esperado}.")
    return problemas


def mes_siguiente(mes: str) -> str:
    anio, numero_de_mes = map(int, mes.split("-"))
    return f"{anio + 1}-01" if numero_de_mes == 12 else f"{anio}-{numero_de_mes + 1:02d}"


def fila_csv(v: ValoresLeidos) -> list[str]:
    return [v.mes, str(v.movilidad), str(v.haber_minimo), str(v.haber_maximo), str(v.pbu),
            str(v.base_imponible_minima), str(v.base_imponible_maxima), v.norma, v.fuente]


def avisos_del_dia(contenido: str) -> list[tuple[str, str]]:
    """(link, título) de los avisos de Seguridad Social del listado diario de la primera sección."""
    avisos = []
    for m in re.finditer(r'href="(/detalleAviso/primera/\d+/\d+)[^"]*"[^>]*>(.*?)</a>', contenido, flags=re.S):
        titulo = texto_de_html(m.group(2))
        if "SEGURIDAD SOCIAL" in _sin_acentos(titulo):
            avisos.append((BOLETIN + m.group(1), titulo))
    return avisos


def disposicion_del_titulo(titulo: str) -> str | None:
    """'Disp. SSSS 15/2026' si el título es una disposición de la Subsecretaría de Seguridad Social."""
    t = _sin_acentos(titulo)
    m = re.search(r"SUBSECRETARIA DE SEGURIDAD SOCIAL\s*DISPOSICION\s+(\d+/\d{4})", t)
    return f"Disp. SSSS {m.group(1)}" if m else None


def resolucion_del_smvm(titulo: str) -> str | None:
    """'Res. CNEPySMVM 9/2025' si el título es una resolución del Consejo del Salario Mínimo (smvm.csv, #146)."""
    t = _sin_acentos(titulo)
    m = re.search(r"SALARIO MINIMO,? VITAL Y MOVIL\s*RESOLUCION\s+(\d+(?:-E)?/\d{4})", t)
    return f"Res. CNEPySMVM {m.group(1)}" if m else None


def resoluciones_del_smvm_cargadas(filas: list[dict[str, str]]) -> set[str]:
    """Todas las resoluciones que nombra la columna norma del CSV (también las que rectifican a otra)."""
    return {f"Res. CNEPySMVM {n}" for fila in filas for n in re.findall(r"CNEPySMVM\s+(\d+(?:-E)?/\d{4})", fila["norma"])}


def es_disposicion_de_indices(texto: str) -> bool:
    """La Subsecretaría también publica otras disposiciones (por ejemplo, tarifas de convenios): solo cuentan las que
    disponen el índice para la actualización de las remuneraciones."""
    dispone = texto[texto.find("DISPONE"):] if "DISPONE" in texto else texto
    return re.search(r"actualizaci[oó]n de las remuneraciones", dispone, flags=re.I) is not None


# ---------------------------------------------------------------------------------------------------------------------
# Red y archivos
# ---------------------------------------------------------------------------------------------------------------------

PAUSA_ENTRE_PEDIDOS = 5.0  # segundos: el Boletín corta con "429 Too Many Requests" si se le pide muy seguido


def bajar(url: str) -> str:
    pedido = urllib.request.Request(url, headers={"User-Agent": AGENTE})
    for intento in range(4):
        time.sleep(PAUSA_ENTRE_PEDIDOS)
        try:
            with urllib.request.urlopen(pedido, timeout=30) as respuesta:
                return decodificar(respuesta.read())
        except urllib.error.HTTPError as error:
            if intento == 3 or error.code not in (429, 500, 502, 503, 504):
                raise
            time.sleep(30 * (intento + 1))
        except OSError:
            if intento == 3:
                raise
            time.sleep(10)
    raise AssertionError("inalcanzable")


def leer_csv(ruta: Path) -> list[dict[str, str]]:
    with ruta.open(encoding="utf-8", newline="") as archivo:
        return list(csv.DictReader(archivo, delimiter=";"))


def agregar_filas(ruta: Path, filas: list[list[str]]) -> None:
    contenido = ruta.read_bytes()
    salto = "\r\n" if b"\r\n" in contenido else "\n"
    texto = contenido.decode("utf-8")
    if not texto.endswith(("\n", "\r\n")):
        texto += salto
    texto += "".join(";".join(f) + salto for f in filas)
    ruta.write_bytes(texto.encode("utf-8"))


DIA_DEL_MES_PARA_AVISAR_FALTANTE = 5  # la resolución suele salir antes de que empiece el mes


def buscar(hoy: dt.date, dias_hacia_atras: int) -> dict:
    """Recorre el Boletín. Las filas que pasan todos los controles se devuelven aunque después aparezca un problema
    (cada una se controla sola); un problema deja de cargar meses pero se sigue buscando disposiciones de índices."""
    valores = leer_csv(CSV_VALORES)
    disposiciones = {d["norma"] for d in leer_csv(CSV_DISPOSICIONES)}
    smvm_cargadas = resoluciones_del_smvm_cargadas(leer_csv(CSV_SMVM))
    anterior = valores[-1]
    buscado = mes_siguiente(anterior["mes"])
    filas_nuevas: list[ValoresLeidos] = []
    problemas: list[str] = []
    disposiciones_nuevas: list[dict[str, str]] = []
    smvm_nuevas: list[dict[str, str]] = []
    avisos: list[str] = []  # fallas de red de un día o un aviso: no frenan lo que sí se leyó bien
    vistos: set[str] = set()
    dias_leidos = 0
    cargando = True

    def leer_aviso(link: str) -> str | None:
        try:
            return texto_de_html(bajar(link))
        except OSError as error:
            avisos.append(f"No se pudo leer {link}: {error}.")
            return None

    for atras in range(dias_hacia_atras, -1, -1):
        dia = hoy - dt.timedelta(days=atras)
        if dia.weekday() >= 5:
            continue  # el Boletín no sale sábados ni domingos
        try:
            listado = bajar(f"{BOLETIN}/seccion/primera/{dia:%Y%m%d}")
        except OSError as error:
            avisos.append(f"No se pudo leer el Boletín del {dia:%d/%m/%Y}: {error}.")
            continue
        dias_leidos += 1
        for link, titulo in avisos_del_dia(listado):
            if link in vistos:
                continue
            vistos.add(link)
            if disposicion := disposicion_del_titulo(titulo):
                if disposicion not in disposiciones and (texto := leer_aviso(link)) and es_disposicion_de_indices(texto):
                    disposiciones_nuevas.append({"norma": disposicion, "fuente": link, "fecha": f"{dia:%d/%m/%Y}"})
                continue
            if resolucion := resolucion_del_smvm(titulo):
                # Solo se avisa: cada resolución trae su cronograma y se transcribe a mano (README de la serie).
                if resolucion not in smvm_cargadas | {r["norma"] for r in smvm_nuevas}:
                    smvm_nuevas.append({"norma": resolucion, "fuente": link, "fecha": f"{dia:%d/%m/%Y}"})
                continue
            if not cargando or "ADMINISTRACION NACIONAL DE LA SEGURIDAD SOCIAL" not in _sin_acentos(titulo):
                continue
            texto = leer_aviso(link)
            if texto is None or mes_de_la_resolucion(texto) != buscado:
                continue
            leidos, problemas_de_lectura = leer_resolucion(texto, link)
            problemas_de_control = controlar_con_el_mes_anterior(leidos, anterior) if leidos else []
            if leidos is None or problemas_de_control:
                problemas.extend(problemas_de_lectura + problemas_de_control)
                cargando = False
                continue
            filas_nuevas.append(leidos)
            anterior = {k: str(v) for k, v in asdict(leidos).items()}
            buscado = mes_siguiente(buscado)

    if dias_leidos == 0:
        problemas.append("No se pudo leer ningún día del Boletín Oficial: puede estar caído o bloqueando el pedido.")
    elif cargando and _ya_deberia_estar(buscado, hoy):
        problemas.append(
            f"Ya empezó {buscado[5:]}/{buscado[:4]} y no apareció la resolución de ANSES con sus valores "
            "(o cambió su redacción y el programa no la reconoce). Buscarla y cargarla a mano.")
    return _salida(filas_nuevas, problemas, disposiciones_nuevas, smvm_nuevas, avisos)


def _ya_deberia_estar(mes: str, hoy: dt.date) -> bool:
    anio, numero_de_mes = map(int, mes.split("-"))
    return hoy >= dt.date(anio, numero_de_mes, DIA_DEL_MES_PARA_AVISAR_FALTANTE)


def _salida(filas: list[ValoresLeidos], problemas: list[str], disposiciones: list[dict[str, str]],
            smvm: list[dict[str, str]], avisos: list[str]) -> dict:
    return {
        "avisos": avisos,
        "filas_nuevas": [{k: str(v) for k, v in asdict(f).items()} for f in filas],
        "problemas": problemas,
        "disposiciones_nuevas": disposiciones,
        "smvm_nuevas": smvm,
    }


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--escribir", action="store_true", help="agrega las filas nuevas al CSV")
    parser.add_argument("--dias", type=int, default=40, help="días del Boletín que revisa hacia atrás")
    argumentos = parser.parse_args()

    resultado = buscar(dt.date.today(), argumentos.dias)
    # Cada fila nueva pasó sus controles: se escribe aunque haya un problema con un mes posterior.
    if argumentos.escribir and resultado["filas_nuevas"]:
        agregar_filas(CSV_VALORES, [fila_csv(ValoresLeidos(**{
            k: (Decimal(v) if k not in ("mes", "norma", "fuente") else v) for k, v in f.items()}))
            for f in resultado["filas_nuevas"]])
    json.dump(resultado, sys.stdout, ensure_ascii=False, indent=2)
    print()
    return 0


if __name__ == "__main__":
    sys.exit(main())
