"""Pruebas de herramientas/buscar_datos_reales.py, con huellas ficticias. Correr: python -m unittest discover -s herramientas/pruebas"""

import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

import buscar_datos_reales as b  # noqa: E402

HUELLAS = "# importes de un PRPA ficticio\n12345,67\n98.765,43\nApellido Ficticio\n120\n"

DIFF = """diff --git a/docs/ficha.md b/docs/ficha.md
--- a/docs/ficha.md
+++ b/docs/ficha.md
@@ -10,0 +11,2 @@
+El promedio impreso fue 12.345,67 en el detalle.
+Nada para ver acá: 120 meses.
diff --git a/tests/CasoDoradoCd009Tests.cs b/tests/CasoDoradoCd009Tests.cs
--- /dev/null
+++ b/tests/CasoDoradoCd009Tests.cs
@@ -0,0 +1,1 @@
+    private const decimal Haber = 98_765.43m; // apellido ficticio
"""


class BuscarDatosReales(unittest.TestCase):
    def setUp(self):
        self.numericas, self.textos, self.cortas = b.leer_huellas(HUELLAS)

    def test_descarta_las_huellas_cortas(self):
        self.assertEqual(["120"], self.cortas)

    def test_encuentra_un_importe_con_otro_formato(self):
        hallazgos = b.buscar(DIFF, self.numericas, self.textos, permitidos=[])
        self.assertIn(("docs/ficha.md", 11, "12.345,67"), hallazgos)
        self.assertIn(("tests/CasoDoradoCd009Tests.cs", 1, "98_765.43"), hallazgos)

    def test_encuentra_un_texto_sin_mayusculas(self):
        hallazgos = b.buscar(DIFF, self.numericas, self.textos, permitidos=[])
        self.assertIn(("tests/CasoDoradoCd009Tests.cs", 1, "apellido ficticio"), hallazgos)

    def test_no_marca_lo_que_no_es_huella(self):
        hallazgos = b.buscar(DIFF, self.numericas, self.textos, permitidos=[])
        self.assertNotIn(12, [numero for archivo, numero, _ in hallazgos if archivo == "docs/ficha.md"])

    def test_excluye_un_caso_dorado_aprobado(self):
        hallazgos = b.buscar(DIFF, self.numericas, self.textos, permitidos=["*CasoDoradoCd009Tests.cs"])
        self.assertEqual([("docs/ficha.md", 11, "12.345,67")], hallazgos)

    def test_encuentra_importes_pegados_por_coma(self):
        diff = "diff --git a/x.csv b/x.csv\n+++ b/x.csv\n@@ -0,0 +1 @@\n+1,12345.67,98765.43\n"
        # Un solo número para la expresión regular, pero con las dos huellas adentro: dos hallazgos.
        self.assertEqual(2, len(b.buscar(diff, self.numericas, self.textos, permitidos=[])))

    def test_encuentra_cuil_y_fecha_en_otro_formato(self):
        numericas, textos, _ = b.leer_huellas("20-12345678-9\n01/02/1960\n")
        diff = ("diff --git a/n.md b/n.md\n+++ b/n.md\n@@ -0,0 +1,2 @@\n"
                "+CUIL 20123456789\n+nacido el 1960-02-01\n")
        self.assertEqual([1, 2], [n for _, n, _ in b.buscar(diff, numericas, textos, [])])

    def test_lee_rutas_entre_comillas(self):
        diff = 'diff --git "a/se\u00f1or.md" "b/se\u00f1or.md"\n+++ "b/se\u00f1or.md"\n@@ -0,0 +1 @@\n+12.345,67\n'
        self.assertEqual(1, len(b.buscar(diff, self.numericas, self.textos, [])))

    def test_una_linea_agregada_con_dos_mas_no_cambia_de_archivo(self):
        diff = "diff --git a/a.md b/a.md\n+++ b/a.md\n@@ -0,0 +1,2 @@\n+++ b/otro.md\n+12.345,67\n"
        self.assertEqual([("a.md", 2, "12.345,67")], b.buscar(diff, self.numericas, self.textos, []))


    def test_encuentra_un_importe_con_los_ceros_del_prpa(self):
        numericas, textos, _ = b.leer_huellas("31234,56\n3612345,678\n")
        diff = "diff --git a/r.md b/r.md\n+++ b/r.md\n@@ -0,0 +1 @@\n+2015 31234,560000 3612345,6780\n"
        self.assertEqual(2, len(b.buscar(diff, numericas, textos, [])))

    def test_candidatos_descarta_los_numeros_cortos(self):
        self.assertEqual(set(), b.candidatos("120"))
        self.assertEqual({"1234567"}, b.candidatos("12.345,670000"))

    def test_una_fecha_se_busca_en_los_dos_ordenes(self):
        numericas, _, _ = b.leer_huellas("20/01/2026\n")
        self.assertTrue(b.candidatos("2026-01-20") & numericas)
        self.assertTrue(b.candidatos("20.01.2026") & numericas)


if __name__ == "__main__":
    unittest.main()
