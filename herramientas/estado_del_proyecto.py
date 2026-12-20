"""
Estado del proyecto: lee issues y milestones de GitHub y escribe docs/estado-del-proyecto.md
con el avance, el pronóstico y qué hacer ahora.

Uso:  python herramientas/estado_del_proyecto.py [--salida -]
      --salida -  imprime el estado en pantalla y no toca docs/estado-del-proyecto.md.
Usa la CLI `gh` si está instalada; si no, lee la API pública de GitHub (el repositorio es público).
Lo corre la IA al cerrar cada sesión de trabajo (ver docs/plan-del-proyecto.md).
"""
import argparse
import datetime as dt
import sys
import json
import math
import pathlib
import re
import subprocess
import urllib.request

REPO = "Vartencito/PrevisionAR"
HORAS_POR_TAMANIO = {"tamaño: S": 2, "tamaño: M": 4, "tamaño: L": 8}
CAPACIDAD_SEMANAL_HORAS = 10  # disponibilidad del responsable; ver plan


def gh(ruta):
    """Lee la API de GitHub con la CLI `gh`; si no está instalada o autenticada, usa la API pública."""
    try:
        # encoding explícito: en Windows, sin esto Python lee la salida de gh como cp1252 y falla con los acentos.
        salida = subprocess.run(["gh", "api", "--paginate", f"repos/{REPO}/{ruta}"],
                                capture_output=True, text=True, encoding="utf-8", check=True).stdout
        # --paginate concatena arrays JSON: los unimos.
        return json.loads(salida.replace("][", ","))
    except (FileNotFoundError, subprocess.CalledProcessError):
        return api_publica(ruta)


def api_publica(ruta):
    """Plan B sin `gh`: el repositorio es público, así que se puede leer sin credenciales (60 consultas por hora)."""
    resultado = []
    url = f"https://api.github.com/repos/{REPO}/{ruta}"
    while url:
        pedido = urllib.request.Request(url, headers={"Accept": "application/vnd.github+json",
                                                      "User-Agent": "estado-del-proyecto"})
        with urllib.request.urlopen(pedido, timeout=30) as respuesta:
            resultado += json.load(respuesta)
            siguiente = re.search(r'<([^>]+)>;\s*rel="next"', respuesta.headers.get("Link", ""))
        url = siguiente.group(1) if siguiente else None
    return resultado


def horas(issue):
    etiquetas = {e["name"] for e in issue["labels"]}
    return next((h for nombre, h in HORAS_POR_TAMANIO.items() if nombre in etiquetas), 4)


def etiquetas(issue):
    return {e["name"] for e in issue["labels"]}


def main(argumentos=None):
    parser = argparse.ArgumentParser(description="Escribe docs/estado-del-proyecto.md a partir de los issues de GitHub.")
    parser.add_argument("--salida", help="archivo donde escribir; '-' para imprimir en pantalla")
    args = parser.parse_args(argumentos)

    hoy = dt.date.today()
    milestones = sorted(gh("milestones?state=all&per_page=100"), key=lambda m: m["title"])
    todos = [i for i in gh("issues?state=all&per_page=100") if "pull_request" not in i]
    issues = [i for i in todos if i.get("milestone")]
    # Una tarea sin versión o sin tamaño no entra en el avance ni en el pronóstico: se lista para corregirla.
    incompletas = [i for i in todos if i["state"] == "open"
                   and (not i.get("milestone") or not (set(HORAS_POR_TAMANIO) & etiquetas(i)))]
    prs_abiertos = gh("pulls?state=open&per_page=100")

    lineas = [
        "# Estado del proyecto",
        "",
        f"Generado el {hoy:%d/%m/%Y} con `herramientas/estado_del_proyecto.py` a partir de GitHub. No editar a mano.",
        "",
        "## Avance por versión",
        "",
        "| Versión | Tareas hechas | Horas hechas / total | Avance | Fecha objetivo | Pronóstico |",
        "| --- | --- | --- | --- | --- | --- |",
    ]

    acumulado_semanas = 0.0
    total_h = hecho_h = 0
    for m in milestones:
        propias = [i for i in issues if i["milestone"]["number"] == m["number"]]
        if not propias:
            continue
        h_total = sum(horas(i) for i in propias)
        h_hecho = sum(horas(i) for i in propias if i["state"] == "closed")
        hechas = sum(1 for i in propias if i["state"] == "closed")
        total_h += h_total
        hecho_h += h_hecho
        pendiente = h_total - h_hecho
        acumulado_semanas += pendiente / CAPACIDAD_SEMANAL_HORAS
        objetivo = m.get("due_on")
        objetivo_txt = dt.date.fromisoformat(objetivo[:10]).strftime("%d/%m/%Y") if objetivo else "—"
        if pendiente == 0:
            pronostico = "Terminada"
        else:
            fin = hoy + dt.timedelta(weeks=math.ceil(acumulado_semanas))
            pronostico = f"~{fin:%d/%m/%Y}"
        porcentaje = round(100 * h_hecho / h_total) if h_total else 0
        lineas.append(f"| {m['title']} | {hechas}/{len(propias)} | {h_hecho} / {h_total} h | {porcentaje}% | {objetivo_txt} | {pronostico} |")

    lineas += [
        "",
        f"**Total:** {hecho_h} de {total_h} horas estimadas ({round(100 * hecho_h / total_h) if total_h else 0}%). "
        f"Quedan ~{total_h - hecho_h} horas, unas **{math.ceil((total_h - hecho_h) / CAPACIDAD_SEMANAL_HORAS)} semanas** "
        f"a {CAPACIDAD_SEMANAL_HORAS} h por semana, sin contar las esperas del abogado.",
        "",
    ]

    abiertas = sorted((i for i in issues if i["state"] == "open"),
                      key=lambda i: (i["milestone"]["title"], i["number"]))
    version_actual = abiertas[0]["milestone"]["title"] if abiertas else None
    de_la_version = [i for i in abiertas if i["milestone"]["title"] == version_actual]

    def item(i):
        return f"- [#{i['number']}](https://github.com/{REPO}/issues/{i['number']}) {i['title']} ({horas(i)} h)"

    responsable = [i for i in de_la_version if "responsable" in etiquetas(i)]
    bloqueadas = [i for i in de_la_version if "bloqueado: abogado" in etiquetas(i)]
    ia = [i for i in de_la_version if not ({"responsable", "bloqueado: abogado"} & etiquetas(i))]

    lineas += [f"## Qué hacer ahora ({version_actual})", ""]
    # Si la versión actual no tiene nada para la IA (todo espera al abogado o al responsable), la IA sigue con las
    # tareas de las versiones siguientes, en orden: así ninguna sesión se queda sin trabajo por error.
    if not ia:
        ia = [i for i in abiertas if not ({"responsable", "bloqueado: abogado"} & etiquetas(i))]
        if ia:
            lineas += ["**Le toca a la IA** (nada sin bloquear en esta versión; sigue con las próximas, en este orden):", ""]
            lineas += [f"{item(i)} — {i['milestone']['title']}" for i in ia[:5]] + [""]
        else:
            lineas += ["**Le toca a la IA:**", "", "- Nada sin bloquear.", ""]
    else:
        lineas += ["**Le toca a la IA** (en este orden):", ""] + [item(i) for i in ia[:5]] + [""]
    lineas += ["**Le toca al responsable:**", ""] + ([item(i) for i in responsable] or ["- Nada."]) + [""]
    lineas += ["**Esperando al abogado:**", ""] + ([item(i) for i in bloqueadas] or ["- Nada."]) + [""]
    if prs_abiertos:
        lineas += ["## Pull requests abiertos", "",
                   "Revisarlos al empezar la sesión: los de datos automáticos (valores oficiales, tasa pasiva) se revisan "
                   "contra su fuente y se mergean (docs/plan-del-proyecto.md, rutina de valores oficiales).", ""]
        lineas += [f"- [#{p['number']}](https://github.com/{REPO}/pull/{p['number']}) {p['title']}" for p in prs_abiertos] + [""]
    if incompletas:
        lineas += ["## Tareas sin versión o sin tamaño", "",
                   "No cuentan en el avance: asignarles versión (milestone) y etiqueta de tamaño.", ""]
        lineas += [f"- [#{i['number']}](https://github.com/{REPO}/issues/{i['number']}) {i['title']}" for i in incompletas] + [""]
    lineas += [
        "## Cómo se calcula",
        "",
        f"- Cada tarea tiene un tamaño: S = 2 h, M = 4 h, L = 8 h. El avance se mide en horas, no en cantidad de tareas.",
        f"- El pronóstico reparte las horas pendientes a {CAPACIDAD_SEMANAL_HORAS} h por semana, versión por versión, en orden.",
        "- Es una estimación: se corrige cada semana con lo que realmente se avanzó (ver docs/plan-del-proyecto.md).",
        "",
    ]

    texto = "\n".join(lineas)
    if args.salida == "-":
        sys.stdout.reconfigure(encoding="utf-8")
        print(texto)
        return
    destino = pathlib.Path(args.salida) if args.salida else pathlib.Path(__file__).resolve().parent.parent / "docs" / "estado-del-proyecto.md"
    destino.write_text(texto, encoding="utf-8")
    print(destino)


if __name__ == "__main__":
    main()
