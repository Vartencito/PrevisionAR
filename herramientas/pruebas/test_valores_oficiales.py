"""Pruebas sin red de herramientas/valores_oficiales.py (ADR 0024, PR 8).

Los textos de pruebas/ son copias de avisos públicos del Boletín Oficial (Res. ANSES 327/2026, Disp. SSSS 15/2026 y el listado del día).
Correr: python -m unittest discover -s herramientas/pruebas
"""

import datetime as dt
import sys
import unittest
from decimal import Decimal
from pathlib import Path

AQUI = Path(__file__).resolve().parent
sys.path.insert(0, str(AQUI.parent))

import valores_oficiales as v  # noqa: E402

TEXTO_327 = (AQUI / "res-anses-327-2026.txt").read_text(encoding="utf-8")
NOVIEMBRE_2026 = {"mes": "2026-11", "haber_minimo": "444158.46", "haber_maximo": "2988765.82", "pbu": "203182.22",
                  "base_imponible_minima": "149592.45", "base_imponible_maxima": "4861685.38"}


class Letras(unittest.TestCase):
    def test_importe_con_millones_y_centavos(self):
        self.assertEqual(Decimal("3053622.04"),
                         v.importe_en_letras("TRES MILLONES CINCUENTA Y TRES MIL SEISCIENTOS VEINTIDÓS CON CUATRO CENTAVOS"))

    def test_importe_sin_centavos_y_con_un_mil(self):
        self.assertEqual(Decimal("1100"), v.importe_en_letras("MIL CIEN"))
        self.assertEqual(Decimal("21000"), v.importe_en_letras("VEINTIÚN MIL"))

    def test_un_millon(self):
        self.assertEqual(Decimal("1000001"), v.importe_en_letras("UN MILLÓN UNO"))

    def test_palabra_desconocida_no_adivina(self):
        with self.assertRaises(ValueError):
            v.entero_en_letras("TRES MIL ALGO")


class Resolucion(unittest.TestCase):
    def test_lee_la_327_igual_que_el_csv(self):
        leidos, problemas = v.leer_resolucion(TEXTO_327, "https://x")

        self.assertEqual([], problemas)
        self.assertEqual("2026-12", leidos.mes)
        self.assertEqual("Res. ANSES 327/2026", leidos.norma)
        self.assertEqual(
            ["2026-12", "2.17", "453796.70", "3053622.04", "207591.27", "152838.61", "4967183.95", "Res. ANSES 327/2026", "https://x"],
            v.fila_csv(leidos))

    def test_control_con_el_mes_anterior_cierra(self):
        leidos, _ = v.leer_resolucion(TEXTO_327, "https://x")

        self.assertEqual([], v.controlar_con_el_mes_anterior(leidos, NOVIEMBRE_2026))

    def test_numero_distinto_de_las_letras_no_se_carga(self):
        alterado = TEXTO_327.replace("$ 453.796,70", "$ 453.796,79").replace("$\xa0453.796,70", "$ 453.796,79")

        leidos, problemas = v.leer_resolucion(alterado, "https://x")

        self.assertIsNone(leidos)
        self.assertIn("en letras", problemas[0])

    def test_movilidad_distinta_de_las_letras_no_se_carga(self):
        leidos, problemas = v.leer_resolucion(TEXTO_327.replace("(2,17%)", "(2,71%)"), "https://x")

        self.assertIsNone(leidos)
        self.assertIn("movilidad", problemas[0])

    def test_movilidad_con_otra_redaccion(self):
        # Redacción de 2025: "la cual es de DOS CON SETENTA Y OCHO CENTÉSIMOS POR CIENTO (2,78 %)".
        texto = TEXTO_327.replace(
            "resultando éste del DOS CON DIECISIETE CENTÉSIMOS POR CIENTO (2,17%)",
            "la cual es de DOS CON DIECISIETE CENTÉSIMOS POR CIENTO (2,17 %)")

        leidos, problemas = v.leer_resolucion(texto, "https://x")

        self.assertEqual([], problemas)
        self.assertEqual(Decimal("2.17"), leidos.movilidad)

    def test_importe_que_no_sigue_a_la_movilidad_no_se_carga(self):
        leidos, _ = v.leer_resolucion(TEXTO_327, "https://x")
        anterior = dict(NOVIEMBRE_2026, pbu="200000.00")

        problemas = v.controlar_con_el_mes_anterior(leidos, anterior)

        self.assertEqual(1, len(problemas))
        self.assertIn("pbu", problemas[0])

    def test_importe_sin_centavos(self):
        # Redacción de la Res. ANSES 211/2025: "PESOS NOVENTA Y NUEVE MIL OCHOCIENTOS CINCUENTA Y CINCO ($ 99.855)".
        texto = TEXTO_327.replace(
            "PESOS CIENTO CINCUENTA Y DOS MIL OCHOCIENTOS TREINTA Y OCHO CON SESENTA Y UN CENTAVOS ($ 152.838,61)",
            "PESOS CIENTO CINCUENTA Y DOS MIL OCHOCIENTOS TREINTA Y OCHO ($ 152.838)")

        leidos, problemas = v.leer_resolucion(texto, "https://x")

        self.assertEqual([], problemas)
        self.assertEqual(Decimal("152838"), leidos.base_imponible_minima)

    def test_error_de_letras_en_la_resolucion_oficial_no_se_carga(self):
        # Pasó en la Res. ANSES 66/2025: "NOVENTA Y UN MIL NOVECIENTOS SETENTA Y CINCO MIL CON CUARENTA Y OCHO CENTAVOS
        # ($ 91.975,48)". El número puede estar bien, pero no se adivina: se avisa y se carga a mano.
        texto = TEXTO_327.replace(
            "PESOS CIENTO CINCUENTA Y DOS MIL OCHOCIENTOS TREINTA Y OCHO CON",
            "PESOS CIENTO CINCUENTA Y DOS MIL OCHOCIENTOS TREINTA Y OCHO MIL CON")

        leidos, problemas = v.leer_resolucion(texto, "https://x")

        self.assertIsNone(leidos)
        self.assertIn("art. 3", problemas[0])

    def test_otro_aviso_no_es_la_resolucion_mensual(self):
        leidos, problemas = v.leer_resolucion("ADMINISTRACIÓN NACIONAL DE LA SEGURIDAD SOCIAL Resolución 328/2026 Otra cosa", "x")

        self.assertIsNone(leidos)
        self.assertIn("No se reconoce", problemas[0])


class Listado(unittest.TestCase):
    def test_avisos_de_seguridad_social_y_disposicion(self):
        avisos = v.avisos_del_dia((AQUI / "listado.html").read_text(encoding="utf-8"))

        self.assertEqual(3, len(avisos))
        self.assertEqual("Disp. SSSS 15/2026", v.disposicion_del_titulo(avisos[0][1]))
        self.assertIsNone(v.disposicion_del_titulo(avisos[1][1]))
        self.assertTrue(avisos[1][0].endswith("/detalleAviso/primera/351086/20261201"))

    def test_solo_cuentan_las_disposiciones_de_indices(self):
        indices = (AQUI / "disp-ssss-15-2026.txt").read_text(encoding="utf-8")
        tarifas = ("DISPONE: ARTÍCULO 1°.- Apruébanse las tarifas sustitutivas del Convenio de Corresponsabilidad Gremial "
                   "celebrado entre la UNIÓN DE SINDICATOS DE LA INDUSTRIA MADERERA (Disp. SSSS 16/2026).")

        self.assertTrue(v.es_disposicion_de_indices(indices))
        self.assertFalse(v.es_disposicion_de_indices(tarifas))

    def test_resolucion_del_salario_minimo(self):
        titulo = ("SECRETARÍA DE TRABAJO, EMPLEO Y SEGURIDAD SOCIAL - CONSEJO NACIONAL DEL EMPLEO, LA PRODUCTIVIDAD Y EL "
                  "SALARIO MÍNIMO, VITAL Y MÓVIL Resolución 9/2025 RESOL-2025-9-APN-CNEPYSMVYM#MCH")

        self.assertEqual("Res. CNEPySMVM 9/2025", v.resolucion_del_smvm(titulo))
        self.assertEqual("Res. CNEPySMVM 3-E/2017", v.resolucion_del_smvm(titulo.replace("9/2025", "3-E/2017")))
        self.assertIsNone(v.resolucion_del_smvm("ADMINISTRACIÓN NACIONAL DE LA SEGURIDAD SOCIAL Resolución 327/2026"))

    def test_resoluciones_del_salario_minimo_ya_cargadas(self):
        filas = [{"norma": "Res. CNEPySMVM 3-E/2017 art. 1 inc. b (B.O. 28/06/2017)"},
                 {"norma": "Res. CNEPySMVM 4/2024 art. 1 inc. b, fecha rectificada por Res. CNEPySMVM 5/2024 art. 1"},
                 {"norma": "sin resolucion nueva: sigue Res. CNEPySMVM 4/2024"}]

        self.assertEqual({"Res. CNEPySMVM 3-E/2017", "Res. CNEPySMVM 4/2024", "Res. CNEPySMVM 5/2024"},
                         v.resoluciones_del_smvm_cargadas(filas))

    def test_mes_siguiente_cruza_el_anio(self):
        self.assertEqual("2027-01", v.mes_siguiente("2026-12"))
        self.assertEqual("2026-12", v.mes_siguiente("2026-11"))


if __name__ == "__main__":
    unittest.main()


class Recorrido(unittest.TestCase):
    """buscar() con un Boletín falso: sin red y con CSV de prueba."""

    VALORES = ("mes;movilidad;haber_minimo;haber_maximo;pbu;base_imponible_minima;base_imponible_maxima;norma;fuente\n"
               "2026-11;1.93;444158.46;2988765.82;203182.22;149592.45;4861685.38;Res. ANSES 304/2026;https://x\n")
    DISPOSICIONES = ("norma;anexo;boletin_oficial;ceses_desde;solicitudes_desde;ultimo_mes;fuente\n"
                     "Disp. SSSS 15/2026;IF;2026-11-03;2026-11-30;2026-12-01;2027-02;https://x\n")

    SMVM = ("mes;smvm;norma;link\n"
            "2026-12;406400;Res. CNEPySMVM 4/2026 art. 1 (B.O. 02/09/2026);https://x\n")

    def setUp(self):
        import tempfile
        self.carpeta = Path(tempfile.mkdtemp())
        (self.carpeta / "v.csv").write_text(self.VALORES, encoding="utf-8")
        (self.carpeta / "d.csv").write_text(self.DISPOSICIONES, encoding="utf-8")
        (self.carpeta / "s.csv").write_text(self.SMVM, encoding="utf-8")
        self.originales = (v.CSV_VALORES, v.CSV_DISPOSICIONES, v.CSV_SMVM, v.bajar)
        v.CSV_VALORES, v.CSV_DISPOSICIONES, v.CSV_SMVM = self.carpeta / "v.csv", self.carpeta / "d.csv", self.carpeta / "s.csv"
        self.paginas: dict[str, str] = {}
        self.pedidos: list[str] = []

        def bajar_falso(url):
            self.pedidos.append(url)
            if url not in self.paginas:
                raise OSError("sin página")
            return self.paginas[url]

        v.bajar = bajar_falso

    def tearDown(self):
        v.CSV_VALORES, v.CSV_DISPOSICIONES, v.CSV_SMVM, v.bajar = self.originales

    def dia(self, fecha, *avisos):
        enlaces = "".join(f'<a href="/detalleAviso/primera/{n}/{fecha}"><p>{t}</p></a>' for n, t in avisos)
        self.paginas[f"{v.BOLETIN}/seccion/primera/{fecha}"] = f"<div>{enlaces}</div>"

    def aviso(self, numero_de_aviso, fecha, texto):
        self.paginas[f"{v.BOLETIN}/detalleAviso/primera/{numero_de_aviso}/{fecha}"] = texto

    ANSES = "ADMINISTRACIÓN NACIONAL DE LA SEGURIDAD SOCIAL Resolución 327/2026"
    SSSS = "MINISTERIO DE CAPITAL HUMANO - SUBSECRETARÍA DE SEGURIDAD SOCIAL Disposición {}"

    def test_encuentra_el_mes_siguiente_sin_pedir_fines_de_semana_ni_repetir(self):
        self.dia("20261130", ("1", self.ANSES))
        self.dia("20261201", ("1", self.ANSES))  # el mismo aviso listado dos días
        self.aviso("1", "20261130", TEXTO_327)

        r = v.buscar(dt.date(2026, 12, 1), 3)  # 28/11 y 29/11 son sábado y domingo

        self.assertEqual(["2026-12"], [f["mes"] for f in r["filas_nuevas"]])
        self.assertEqual([], r["problemas"])
        self.assertFalse(any("20261128" in p or "20261129" in p for p in self.pedidos))
        self.assertEqual(1, sum(p.endswith("/1/20261130") for p in self.pedidos))

    def test_problema_no_carga_pero_sigue_buscando_indices(self):
        self.dia("20261130", ("1", self.ANSES))
        self.aviso("1", "20261130", TEXTO_327.replace("(2,17%)", "(2,71%)"))
        self.dia("20261201", ("2", self.SSSS.format("17/2026")), ("3", self.SSSS.format("15/2026")))
        self.aviso("2", "20261201", (AQUI / "disp-ssss-15-2026.txt").read_text(encoding="utf-8"))

        r = v.buscar(dt.date(2026, 12, 1), 1)

        self.assertEqual([], r["filas_nuevas"])
        self.assertIn("movilidad", r["problemas"][0])
        self.assertEqual(["Disp. SSSS 17/2026"], [d["norma"] for d in r["disposiciones_nuevas"]])

    SMVM_TITULO = ("SECRETARÍA DE TRABAJO, EMPLEO Y SEGURIDAD SOCIAL - CONSEJO NACIONAL DEL EMPLEO, LA PRODUCTIVIDAD Y "
                   "EL SALARIO MÍNIMO, VITAL Y MÓVIL Resolución {}")

    def test_avisa_solo_las_resoluciones_nuevas_del_salario_minimo(self):
        self.dia("20261130", ("1", self.ANSES), ("4", self.SMVM_TITULO.format("4/2026")),
                 ("5", self.SMVM_TITULO.format("7/2026")))
        self.aviso("1", "20261130", TEXTO_327)

        r = v.buscar(dt.date(2026, 11, 30), 0)

        self.assertEqual(["Res. CNEPySMVM 7/2026"], [s["norma"] for s in r["smvm_nuevas"]])
        self.assertTrue(r["smvm_nuevas"][0]["fuente"].endswith("/5/20261130"))
        self.assertEqual(["2026-12"], [f["mes"] for f in r["filas_nuevas"]])  # no se confunde con la de ANSES

    def test_la_misma_resolucion_del_salario_minimo_en_dos_dias_se_avisa_una_vez(self):
        self.dia("20261130", ("5", self.SMVM_TITULO.format("7/2026")))
        self.dia("20261201", ("6", self.SMVM_TITULO.format("7/2026")))

        r = v.buscar(dt.date(2026, 12, 1), 1)

        self.assertEqual(["Res. CNEPySMVM 7/2026"], [s["norma"] for s in r["smvm_nuevas"]])

    def test_mes_empezado_sin_resolucion_es_un_problema(self):
        self.dia("20261207")

        r = v.buscar(dt.date(2026, 12, 7), 0)

        self.assertIn("no apareció la resolución", r["problemas"][0])

    def test_ningun_dia_leido_es_un_problema(self):
        r = v.buscar(dt.date(2026, 11, 20), 2)

        self.assertIn("ningún día", r["problemas"][0])
        self.assertEqual(3, len(r["avisos"]))

    def test_aviso_que_no_se_puede_bajar_no_corta_el_recorrido(self):
        self.dia("20261130", ("9", self.ANSES))

        r = v.buscar(dt.date(2026, 11, 30), 0)

        self.assertEqual([], r["problemas"])
        self.assertIn("/9/20261130", r["avisos"][0])

    def test_agregar_filas_a_un_archivo_sin_salto_final(self):
        archivo = self.carpeta / "sin-salto.csv"
        archivo.write_bytes(b"a;b\r\n1;2")

        v.agregar_filas(archivo, [["3", "4"]])

        self.assertEqual(b"a;b\r\n1;2\r\n3;4\r\n", archivo.read_bytes())

    def test_articulo_faltante_o_con_otra_cantidad_de_importes(self):
        sin_articulo = TEXTO_327.replace("ARTÍCULO 4", "ARTICULADO")
        un_importe_menos = TEXTO_327.replace(" y PESOS CUATRO MILLONES", " y CUATRO MILLONES")

        self.assertIn("artículo 4", v.leer_resolucion(sin_articulo, "x")[1][0])
        self.assertIn("se esperaban 2", v.leer_resolucion(un_importe_menos, "x")[1][0])
