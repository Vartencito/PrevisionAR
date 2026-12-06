"""Genera los íconos del programa desde src/PrevisionAR.Web/wwwroot/icono.svg.

Salidas: src/PrevisionAR.Web/icono.ico (el .exe y el instalador), wwwroot/favicon.ico y wwwroot/icono-256.png.
Sin paquetes: dibuja el SVG con Microsoft Edge sin ventana (viene con Windows) y arma el .ico con PNG adentro.
Uso (desde la raíz del repositorio): python herramientas/generar_icono.py
"""
import base64
import html
import json
import re
import struct
import subprocess
import tempfile
from pathlib import Path

RAIZ = Path(__file__).resolve().parent.parent
WEB = RAIZ / "src" / "PrevisionAR.Web"
TAMANIOS = [16, 24, 32, 48, 64, 256]
EDGE = Path(r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe")

PAGINA = """<!DOCTYPE html><html><body><script>
const svg = %s, tamanios = %s, pngs = {};
const img = new Image();
img.onload = () => {
  for (const t of tamanios) {
    const c = document.createElement('canvas'); c.width = t; c.height = t;
    c.getContext('2d').drawImage(img, 0, 0, t, t);
    pngs[t] = c.toDataURL('image/png').split(',')[1];
  }
  const p = document.createElement('pre'); p.id = 'datos'; p.textContent = JSON.stringify(pngs); document.body.appendChild(p);
};
img.src = 'data:image/svg+xml;base64,' + btoa(unescape(encodeURIComponent(svg)));
</script></body></html>"""


def dibujar(svg: str) -> dict[int, bytes]:
    with tempfile.TemporaryDirectory() as carpeta:
        pagina = Path(carpeta) / "icono.html"
        pagina.write_text(PAGINA % (json.dumps(svg), json.dumps(TAMANIOS)), encoding="utf-8")
        dom = subprocess.run(
            [str(EDGE), "--headless", "--disable-gpu", "--virtual-time-budget=5000", "--dump-dom", pagina.as_uri()],
            capture_output=True, text=True, encoding="utf-8", check=True).stdout
    datos = json.loads(html.unescape(re.search(r'<pre id="datos">(.*?)</pre>', dom, re.S).group(1)))
    return {int(t): base64.b64decode(b) for t, b in datos.items()}


def armar_ico(pngs: dict[int, bytes]) -> bytes:
    tamanios = sorted(pngs)
    cabecera = struct.pack("<HHH", 0, 1, len(tamanios))
    directorio, contenido, desplazamiento = b"", b"", 6 + 16 * len(tamanios)
    for t in tamanios:
        datos = pngs[t]
        # 256 se escribe como 0 en el directorio del .ico.
        directorio += struct.pack("<BBBBHHII", t % 256, t % 256, 0, 0, 1, 32, len(datos), desplazamiento)
        desplazamiento += len(datos)
        contenido += datos
    return cabecera + directorio + contenido


def main() -> None:
    pngs = dibujar((WEB / "wwwroot" / "icono.svg").read_text(encoding="utf-8"))
    ico = armar_ico(pngs)
    (WEB / "icono.ico").write_bytes(ico)
    (WEB / "wwwroot" / "favicon.ico").write_bytes(ico)
    (WEB / "wwwroot" / "icono-256.png").write_bytes(pngs[256])
    print("Íconos generados:", ", ".join(f"{t}px" for t in sorted(pngs)))


if __name__ == "__main__":
    main()
