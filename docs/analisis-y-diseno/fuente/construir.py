"""Construye la documentación de análisis y diseño de SIGEA.

    python construir.py          # PDF y diagramas SVG
    python construir.py --svg    # solo los diagramas SVG

1. Exporta cada diagrama como SVG independiente en ../diagramas.
2. Arma el HTML (portada, resumen, índice y capítulos) con los diagramas.
3. Lo imprime a PDF con Chrome sin interfaz.
4. Lee el texto de cada página (pdftotext), ubica cada título y vuelve a imprimir con los números de página del índice.
"""
import json
import os
import re
import shutil
import subprocess
import sys
import tempfile

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import base
import diagramas
import uml
from base import e, ruta, AQUI
import contenido_a as A
import contenido_b as B
import contenido_c as C

CHROME = r"C:\Program Files\Google\Chrome\Application\chrome.exe"
PDFTOTEXT = shutil.which("pdftotext") or r"C:\Program Files\Git\mingw64\bin\pdftotext.exe"
SALIDA = os.path.normpath(os.path.join(AQUI, "..", "SIGEA_Documentacion_UML.pdf"))
CARPETA_SVG = os.path.normpath(os.path.join(AQUI, "..", "diagramas"))
TRABAJO = os.path.join(tempfile.gettempdir(), "sigea-documentacion")
HTML = os.path.join(TRABAJO, "documento.html")
TMP = os.path.join(TRABAJO, "_paso1.pdf")

# Nombre de archivo de cada diagrama exportado (orden en que aparecen en el documento).
NOMBRES_SVG = [
    ("actores", "01-actores"), ("uc_visitante", "02-casos-uso-visitante"), ("uc_cuenta", "03-casos-uso-cuenta"),
    ("uc_participante", "04-casos-uso-participante"), ("uc_recepcion", "05-casos-uso-recepcion"),
    ("uc_organizador", "06-casos-uso-organizador"), ("uc_admin", "07-casos-uso-administrador"),
    ("paquetes", "08-paquetes"), ("clases_dominio", "09-clases-dominio"), ("clases_base", "10-clases-base-y-enumeraciones"),
    ("clases_bitacoras", "11-clases-bitacoras"), ("clases_cripto", "12-contrato-icryptoservice"),
    ("componentes", "13-componentes"), ("seq_login", "14-secuencia-inicio-sesion"),
    ("seq_inscripcion", "15-secuencia-inscripcion"), ("seq_checkin", "16-secuencia-check-in"),
    ("seq_certificado", "17-secuencia-emision-certificados"), ("seq_error", "18-secuencia-control-errores"),
    ("est_evento", "19-estados-evento"), ("est_inscripcion", "20-estados-inscripcion"),
    ("est_certificado", "21-estados-certificado"), ("act_ciclo", "22-actividad-ciclo-evento"),
    ("act_cancelacion", "23-actividad-cancelacion"), ("act_login", "24-actividad-inicio-sesion"),
    ("er", "25-entidad-relacion"), ("despliegue", "26-despliegue"),
]


def cargar_datos():
    with open(os.path.join(AQUI, "datos.json"), encoding="utf-8") as f:
        return json.load(f)


def portada(d) -> str:
    return f"""
<section class="portada">
  <div class="franja"></div>
  <div class="cab">
    <div class="u">SIGEA</div>
    <div class="f">Sistema de Gestión de Eventos Académicos y Certificación Digital</div>
  </div>
  <div class="logo"><img src="{ruta('src', 'SIGEA.Web', 'wwwroot', 'assets', 'branding', 'sigea-horizontal.png')}" alt="SIGEA"></div>
  <div class="titulo">
    <span class="k">Documentación técnica</span>
    <h1>Documentación de análisis<br>y diseño del sistema</h1>
    <div class="s">Requisitos, casos de uso y modelado UML</div>
  </div>
  <div class="ficha">
    <div><b>Sistema</b>SIGEA · Sistema de Gestión de Eventos Académicos y Certificación Digital</div>
    <div><b>Desarrollado por</b>{e(d['desarrollador'])}</div>
    <div><b>Tecnología</b>C# · ASP.NET Core MVC (.NET 10) · SQL Server</div>
    <div><b>Versión del documento</b>{e(d['version'])} · sistema SIGEA 1.0.0</div>
    <div><b>Fecha</b>{e(d['fecha'])}</div>
    <div class="full"><b>Repositorio</b>{e(d['repositorio'])}</div>
  </div>
</section>"""


def resumen(d) -> str:
    return f"""
<section class="pagina-nueva" style="string-set: capitulo 'Resumen'">
  <h1 style="font-size:20pt;border-bottom:2.5px solid #15253A;padding-bottom:3mm;margin:0 0 5mm">Resumen</h1>
  <p><strong>SIGEA</strong> es una aplicación web desarrollada en C# con ASP.NET Core MVC (.NET 10), Entity Framework Core 10 y SQL Server
  que gestiona el ciclo completo de los eventos académicos de una institución: publicación de eventos con galería, inscripción con
  control de cupo, lista de espera automática y detección de choques de horario, entradas PDF con código QR, registro de asistencia
  con la cámara de un celular, encuestas de satisfacción y emisión de <strong>certificados PDF con firma digital RSA-2048 / SHA-256</strong>
  que cualquier persona puede verificar en línea.</p>
  <p>La verificación no solo comprueba la firma: recalcula el contenido del certificado con los datos actuales de la base de datos, de modo
  que detecta y señala cualquier alteración posterior. El sistema incluye control de acceso por roles y módulos, bitácora de auditoría
  encadenada por hash, registro de errores con código de referencia, dashboard estadístico, reportes en Excel y respaldo de la base de
  datos. Está construido en cuatro capas (Domain, Data, Business y Web), aplica las recomendaciones de OWASP y los principios SOLID y DRY,
  y concentra todas las operaciones criptográficas en un único contrato, <code>ICryptoService</code>, con tres implementaciones.</p>
  <p>Este documento especifica 24 requisitos funcionales, 32 no funcionales y 23 reglas de negocio; modela 30 casos de uso y presenta
  26 diagramas UML (casos de uso, paquetes, clases, componentes, secuencia, estados, actividad, entidad-relación y despliegue), junto con
  la estrategia de pruebas (65 pruebas automatizadas), las evidencias de funcionamiento y la matriz de trazabilidad.</p>
  <p class="palabras"><b>Palabras clave:</b> gestión de eventos académicos, certificación digital, firma RSA, código QR, arquitectura en
  capas, UML, ASP.NET Core, OWASP.</p>
  <h2 style="margin-top:7mm">Enlaces del proyecto</h2>
  <div class="enlaces">
    <div class="enlace"><b>Repositorio</b><span><a href="{e(d['repositorio'])}">{e(d['repositorio'])}</a></span></div>
    <div class="enlace"><b>Diagramas en SVG</b><span><a href="{e(d['repositorio'])}/tree/main/docs/analisis-y-diseno/diagramas">docs/analisis-y-diseno/diagramas</a></span></div>
    <div class="enlace"><b>Documentación técnica</b><span><a href="{e(d['repositorio'])}/tree/main/docs">docs/</a></span></div>
  </div>
</section>"""


def indice(paginas) -> str:
    filas = []
    for nivel, num, titulo, ancla in base.INDICE:
        pg = paginas.get(ancla, "")
        filas.append(f'<li class="n{nivel}"><span class="t"><span class="num">{e(num)}</span>{e(titulo)}</span>'
                     f'<span class="pts"></span><span class="p">{pg}</span></li>')
    return f'<section class="indice pagina-nueva" style="string-set: capitulo \'Índice\'"><h1>Índice</h1><ol>{"".join(filas)}</ol></section>'


def cuerpo(d) -> str:
    base.INDICE.clear(); base.FIGURAS.clear(); base.TABLAS.clear()
    partes = [A.introduccion(), A.descripcion_general(), A.requisitos_funcionales(), A.requisitos_no_funcionales(),
              A.reglas_negocio(), B.casos_de_uso(), C.modelo_estructural(), C.modelo_dinamico(), C.modelo_datos(),
              C.despliegue(d), C.seguridad(), C.pruebas(), C.evidencias(), C.trazabilidad(d), C.conclusiones()]
    partes.append(C.anexos(d, list(base.FIGURAS)))
    return "".join(partes)


def documento(d, paginas) -> str:
    contenido = cuerpo(d)
    css = open(os.path.join(AQUI, "estilos.css"), encoding="utf-8").read()
    return (f'<!doctype html><html lang="es"><head><meta charset="utf-8"><title>SIGEA · Documentación de análisis y diseño</title>'
            f'<meta name="author" content="{e(d["desarrollador"])}"><style>{css}</style></head><body>'
            f'{uml.DEFS}{portada(d)}{resumen(d)}{indice(paginas)}{contenido}</body></html>')


def imprimir(html_path, pdf_path):
    url = "file:///" + html_path.replace("\\", "/").replace(" ", "%20")
    r = subprocess.run([CHROME, "--headless=new", "--disable-gpu", "--no-pdf-header-footer", "--hide-scrollbars",
                        "--run-all-compositor-stages-before-draw", "--virtual-time-budget=8000",
                        f"--print-to-pdf={pdf_path}", url], capture_output=True, text=True, timeout=240)
    if not os.path.exists(pdf_path):
        raise SystemExit("Chrome no generó el PDF:\n" + r.stderr)


def compacto(t: str) -> str:
    return re.sub(r"\s+", "", t)


def ubicar_paginas(pdf_path):
    txt = subprocess.run([PDFTOTEXT, "-enc", "UTF-8", pdf_path, "-"], capture_output=True).stdout.decode("utf-8", "replace")
    paginas = [compacto(x) for x in txt.split("\f")]
    resultado, desde = {}, None
    for nivel, num, titulo, ancla in base.INDICE:
        objetivo = compacto(f"{num}.{titulo}" if nivel == 1 else f"{num}{titulo}")
        inicio = desde if desde is not None else 0
        for i in range(inicio, len(paginas)):
            if objetivo in paginas[i]:
                resultado[ancla] = i + 1
                desde = i
                break
        else:
            print("  ! no se encontró:", num, titulo)
    return resultado, len(paginas) - (1 if paginas and not paginas[-1] else 0)


def svg_independiente(svg: str) -> str:
    """Convierte el SVG del documento en un archivo que se abre solo: incluye los marcadores, fondo blanco y tamaño."""
    inicio = uml.DEFS.index("<defs>")
    defs = uml.DEFS[inicio:uml.DEFS.index("</defs>") + len("</defs>")]
    vb = re.search(r'viewBox="0 0 ([\d.]+) ([\d.]+)"', svg)
    w, h = vb.group(1), vb.group(2)
    svg = svg.replace('class="uml" ', "", 1).replace("<svg ", f'<svg width="{w}" height="{h}" ', 1)
    cierre = svg.index(">") + 1
    return ('<?xml version="1.0" encoding="UTF-8"?>\n' + svg[:cierre] + defs
            + '<rect width="100%" height="100%" fill="#fff"/>' + svg[cierre:] + "\n")


def exportar_svg():
    os.makedirs(CARPETA_SVG, exist_ok=True)
    faltan = set(diagramas.TODOS) - {k for k, _ in NOMBRES_SVG}
    if faltan:
        raise SystemExit("Diagramas sin nombre de archivo: " + ", ".join(sorted(faltan)))
    for clave, nombre in NOMBRES_SVG:
        with open(os.path.join(CARPETA_SVG, nombre + ".svg"), "w", encoding="utf-8", newline="\n") as f:
            f.write(svg_independiente(diagramas.TODOS[clave]()))
    print(f"SVG: {len(NOMBRES_SVG)} diagramas en {CARPETA_SVG}")


def main():
    exportar_svg()
    if "--svg" in sys.argv:
        return
    os.makedirs(TRABAJO, exist_ok=True)
    d = cargar_datos()
    for intento in range(3):
        paginas = {} if intento == 0 else paginas_prev
        with open(HTML, "w", encoding="utf-8") as f:
            f.write(documento(d, paginas))
        destino = TMP if intento < 2 else SALIDA
        if os.path.exists(destino):
            os.remove(destino)
        imprimir(HTML, destino)
        paginas_prev, total = ubicar_paginas(destino)
        print(f"pasada {intento + 1}: {total} páginas, {len(paginas_prev)}/{len(base.INDICE)} títulos ubicados")
        if intento >= 1 and paginas_prev == paginas:
            if destino != SALIDA:
                shutil.copyfile(destino, SALIDA)
            break
    if os.path.exists(TMP):
        os.remove(TMP)
    print("PDF:", SALIDA)


if __name__ == "__main__":
    main()
