"""Agrega a la serie de la tasa pasiva del BCRA (Com. 14290, ficha R016) los días nuevos que publica la API oficial.

Lee docs/conocimiento/series-para-reajuste/tasa-pasiva-bcra.csv, pide a la API del BCRA (variable 43) desde el último
día cargado y controla, antes de agregar nada:
- que los últimos 30 días cargados tengan en la API el mismo valor (si no, el BCRA corrigió la serie: se revisa a mano);
- que los días nuevos sean corridos, sin huecos ni repetidos;
- que el porcentaje acumulado no baje de un día al otro (la tasa pasiva nunca fue negativa).
Si algo no cierra, no escribe nada y lo informa. Imprime un JSON con lo encontrado (lo usa valores-oficiales.yml).

Uso: python herramientas/tasa_pasiva.py [--escribir]
"""

import argparse
import datetime as dt
import json
import sys
import time
import urllib.error
import urllib.request
from pathlib import Path

RAIZ = Path(__file__).resolve().parent.parent
CSV = RAIZ / "docs" / "conocimiento" / "series-para-reajuste" / "tasa-pasiva-bcra.csv"
API = "https://api.bcra.gob.ar/estadisticas/v4.0/monetarias/43?desde={desde}&hasta={hasta}&limit=1000&offset={offset}"
AGENTE = "PrevisionAR/1.0"
ENCABEZADO = "fecha;valor"
DIAS_DE_CONTROL = 30


def leer_serie(texto: str) -> list[tuple[dt.date, str]]:
    lineas = [l for l in texto.splitlines() if l.strip()]
    if not lineas or lineas[0] != ENCABEZADO:
        raise ValueError(f"El CSV no empieza con «{ENCABEZADO}».")
    serie = []
    for linea in lineas[1:]:
        fecha, valor = linea.split(";")
        serie.append((dt.date.fromisoformat(fecha), valor))
    return serie


def valores_de_la_api(respuesta: dict) -> dict[dt.date, float]:
    """Días y valores de una página de la API (v4.0: results[0].detalle)."""
    valores: dict[dt.date, float] = {}
    for resultado in respuesta.get("results", []):
        for d in resultado.get("detalle", []):
            valores[dt.date.fromisoformat(d["fecha"])] = float(d["valor"])
    return valores


def como_texto(valor: float) -> str:
    """Igual que el resto del CSV: el valor tal cual lo da la API, sin ceros de más (28294.1941, 32.0)."""
    return repr(valor)


def dias_nuevos(serie: list[tuple[dt.date, str]], api: dict[dt.date, float]) -> tuple[list[tuple[dt.date, str]], list[str]]:
    """Los días posteriores al último cargado, controlados. Si hay problemas, devuelve la lista vacía."""
    ultimo_dia, ultimo_valor = serie[-1]
    problemas = []
    if ultimo_dia not in api:
        problemas.append(f"La API no trae el {ultimo_dia:%d/%m/%Y}, último día cargado: no se puede empalmar.")
    for dia, valor in serie:
        if dia in api and float(valor) != api[dia]:
            problemas.append(f"El {dia:%d/%m/%Y} vale {valor} en el CSV y {como_texto(api[dia])} en la API: el BCRA lo corrigió.")
    nuevos = sorted((d, v) for d, v in api.items() if d > ultimo_dia)
    anterior_dia, anterior_valor = ultimo_dia, float(ultimo_valor)
    for dia, valor in nuevos:
        if dia != anterior_dia + dt.timedelta(days=1):
            problemas.append(f"Falta el {anterior_dia + dt.timedelta(days=1):%d/%m/%Y} en la API (hay un hueco antes del {dia:%d/%m/%Y}).")
            break
        if valor < anterior_valor:
            problemas.append(f"El {dia:%d/%m/%Y} ({como_texto(valor)}) es menor que el día anterior ({como_texto(anterior_valor)}).")
            break
        anterior_dia, anterior_valor = dia, valor
    if problemas:
        return [], problemas
    return [(d, como_texto(v)) for d, v in nuevos], []


def bajar(url: str) -> dict:
    pedido = urllib.request.Request(url, headers={"User-Agent": AGENTE, "Accept": "application/json"})
    for intento in range(4):
        try:
            with urllib.request.urlopen(pedido, timeout=30) as respuesta:
                return json.loads(respuesta.read().decode("utf-8"))
        except urllib.error.HTTPError as error:
            if intento == 3 or error.code not in (429, 500, 502, 503, 504):
                raise RuntimeError(f"La API del BCRA respondió {error.code}: {error.read().decode('utf-8', 'replace')[:300]}") from error
            time.sleep(15 * (intento + 1))
        except (urllib.error.URLError, OSError):
            if intento == 3:
                raise
            time.sleep(15 * (intento + 1))
    raise AssertionError("inalcanzable")


def pedir(desde: dt.date, hasta: dt.date) -> dict[dt.date, float]:
    valores: dict[dt.date, float] = {}
    offset = 0
    while True:
        pagina = bajar(API.format(desde=desde.isoformat(), hasta=hasta.isoformat(), offset=offset))
        nuevos = valores_de_la_api(pagina)
        valores.update(nuevos)
        total = pagina.get("metadata", {}).get("resultset", {}).get("count", 0)
        offset += 1000
        if not nuevos or offset >= total:
            return valores


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--escribir", action="store_true", help="agrega los días nuevos al CSV")
    args = parser.parse_args()

    serie = leer_serie(CSV.read_text(encoding="utf-8"))
    hoy = dt.date.today()
    # La API rechaza un "desde" posterior a hoy (el BCRA publica un par de días por delante). Se piden también los
    # últimos 30 días cargados para ver si el BCRA corrigió alguno.
    desde = min(serie[-1][0], hoy) - dt.timedelta(days=DIAS_DE_CONTROL)
    nuevos, problemas = dias_nuevos(serie, pedir(desde, hoy + dt.timedelta(days=15)))
    if nuevos and args.escribir:
        with CSV.open("a", encoding="utf-8", newline="\n") as archivo:
            for dia, valor in nuevos:
                archivo.write(f"{dia.isoformat()};{valor}\n")
    json.dump({
        "ultimo_cargado": serie[-1][0].isoformat(),
        "dias_nuevos": len(nuevos),
        "hasta": nuevos[-1][0].isoformat() if nuevos else None,
        "problemas": problemas,
    }, sys.stdout, ensure_ascii=False, indent=2)
    print()
    return 0


if __name__ == "__main__":
    sys.exit(main())
