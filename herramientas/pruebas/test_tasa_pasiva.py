"""Pruebas sin red de herramientas/tasa_pasiva.py (ficha R016). Correr: python -m unittest discover -s herramientas/pruebas"""

import datetime as dt
import json
import sys
import unittest
from pathlib import Path

AQUI = Path(__file__).resolve().parent
sys.path.insert(0, str(AQUI.parent))

import tasa_pasiva as t  # noqa: E402

D = dt.date
SERIE = t.leer_serie("fecha;valor\n2026-12-13;28281.3184\n2026-12-14;28294.1941\n")
# Recorte de una respuesta real de la API (v4.0): el 13 y el 14/12/2026.
RESPUESTA = json.loads('{"status":200,"metadata":{"resultset":{"count":5,"offset":0,"limit":1000}},"results":[{"idVariable":43,'
                       '"detalle":[{"fecha":"2026-12-14","valor":28294.19410000000},{"fecha":"2026-12-13","valor":28281.31840000000}]}]}')


class TasaPasiva(unittest.TestCase):
    def test_lee_la_respuesta_de_la_api(self):
        self.assertEqual({D(2026, 12, 14): 28294.1941, D(2026, 12, 13): 28281.3184}, t.valores_de_la_api(RESPUESTA))

    def test_agrega_los_dias_corridos_con_el_formato_del_csv(self):
        api = {D(2026, 12, 14): 28294.1941, D(2026, 12, 15): 28307.07, D(2026, 12, 16): 28320.0}
        nuevos, problemas = t.dias_nuevos(SERIE, api)
        self.assertEqual([], problemas)
        self.assertEqual([(D(2026, 12, 15), "28307.07"), (D(2026, 12, 16), "28320.0")], nuevos)

    def test_sin_dias_nuevos_no_hace_nada(self):
        self.assertEqual(([], []), t.dias_nuevos(SERIE, {D(2026, 12, 14): 28294.1941}))

    def test_valor_corregido_por_el_bcra_no_carga_nada(self):
        nuevos, problemas = t.dias_nuevos(SERIE, {D(2026, 12, 14): 28294.2, D(2026, 12, 15): 28307.0})
        self.assertEqual([], nuevos)
        self.assertIn("lo corrigió", problemas[0])

    def test_correccion_de_un_dia_anterior_no_carga_nada(self):
        nuevos, problemas = t.dias_nuevos(SERIE, {D(2026, 12, 13): 28281.0, D(2026, 12, 14): 28294.1941, D(2026, 12, 15): 28307.0})
        self.assertEqual([], nuevos)
        self.assertIn("El 13/12/2026 vale", problemas[0])

    def test_hueco_no_carga_nada(self):
        nuevos, problemas = t.dias_nuevos(SERIE, {D(2026, 12, 14): 28294.1941, D(2026, 12, 16): 28320.0})
        self.assertEqual([], nuevos)
        self.assertIn("Falta el 15/12/2026", problemas[0])

    def test_valor_que_baja_no_carga_nada(self):
        nuevos, problemas = t.dias_nuevos(SERIE, {D(2026, 12, 14): 28294.1941, D(2026, 12, 15): 28000.0})
        self.assertEqual([], nuevos)
        self.assertIn("es menor", problemas[0])

    def test_sin_el_ultimo_dia_no_se_puede_empalmar(self):
        nuevos, problemas = t.dias_nuevos(SERIE, {D(2026, 12, 15): 28307.0})
        self.assertEqual([], nuevos)
        self.assertIn("no se puede empalmar", problemas[0])

    def test_encabezado_distinto_es_error(self):
        with self.assertRaises(ValueError):
            t.leer_serie("dia;valor\n")


if __name__ == "__main__":
    unittest.main()
