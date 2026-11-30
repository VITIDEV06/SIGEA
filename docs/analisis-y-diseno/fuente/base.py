"""Utilidades de maquetación: capítulos, secciones, tablas, figuras y fichas de casos de uso."""
import html as _html
import os

import diagramas

AQUI = os.path.dirname(os.path.abspath(__file__))
SIGEA = os.path.normpath(os.path.join(AQUI, "..", "..", ".."))

INDICE: list[tuple[int, str, str, str]] = []   # (nivel, numero, titulo, ancla)
FIGURAS: list[tuple[str, str]] = []           # (numero, titulo)
TABLAS: list[tuple[str, str]] = []
_estado = {"cap": 0, "fig": 0, "tab": 0}


def e(t: str) -> str:
    return _html.escape(str(t), quote=True)


def ruta(*partes) -> str:
    """URL file:/// para imágenes locales."""
    p = os.path.join(SIGEA, *partes).replace("\\", "/")
    return "file:///" + p.replace(" ", "%20")


def cap(numero: str, titulo: str) -> str:
    _estado["cap"] = numero
    _estado["fig"] = 0
    _estado["tab"] = 0
    ancla = f"c{numero}"
    INDICE.append((1, numero, titulo, ancla))
    return f'<h1 class="cap" id="{ancla}"><span class="n">{numero}.</span> {e(titulo)}</h1>'


def sec(numero: str, titulo: str) -> str:
    ancla = "s" + numero.replace(".", "-")
    INDICE.append((2, numero, titulo, ancla))
    return f'<h2 id="{ancla}"><span class="n">{numero}</span> {e(titulo)}</h2>'


def sub(titulo: str) -> str:
    return f"<h3>{e(titulo)}</h3>"


def p(*parrafos: str) -> str:
    return "".join(f"<p>{x}</p>" for x in parrafos)


def ul(items, ordenada=False) -> str:
    tag = "ol" if ordenada else "ul"
    return f"<{tag}>" + "".join(f"<li>{x}</li>" for x in items) + f"</{tag}>"


def caja(contenido: str, titulo: str = "", tipo: str = "") -> str:
    t = f'<span class="t">{titulo}</span>' if titulo else ""
    return f'<div class="caja {tipo}">{t}{contenido}</div>'


def tabla(cabeceras, filas, titulo: str = "", cls: str = "", ids: bool = True, anchos=None) -> str:
    """Tabla con encabezado repetido en cada página. La primera columna se resalta como Id."""
    cap_html = ""
    if titulo:
        _estado["tab"] += 1
        num = f'{_estado["cap"]}.{_estado["tab"]}'
        TABLAS.append((num, titulo))
        cap_html = f'<figcaption style="text-align:left;margin:0 0 1.2mm"><b>Tabla {num}.</b> {e(titulo)}</figcaption>'
    th = "".join(f'<th{" class=id" if (i == 0 and ids) else ""}>{c}</th>' for i, c in enumerate(cabeceras))
    cuerpo = []
    for f in filas:
        tds = "".join(f'<td{" class=id" if (i == 0 and ids) else ""}>{c}</td>' for i, c in enumerate(f))
        cuerpo.append(f"<tr>{tds}</tr>")
    cols = ("<colgroup>" + "".join(f'<col style="width:{w}">' for w in anchos) + "</colgroup>") if anchos else ""
    return f'{cap_html}<table class="{cls}"{' style="table-layout:fixed"' if anchos else ''}>{cols}<thead><tr>{th}</tr></thead><tbody>{"".join(cuerpo)}</tbody></table>'


def _num_fig(titulo):
    _estado["fig"] += 1
    num = f'{_estado["cap"]}.{_estado["fig"]}'
    FIGURAS.append((num, titulo))
    return num


def fig(diagrama: str, titulo: str, nota: str = "") -> str:
    svg = diagramas.TODOS[diagrama]()
    num = _num_fig(titulo)
    n = f" {nota}" if nota else ""
    return f'<figure><div class="lienzo">{svg}</div><figcaption><b>Figura {num}.</b> {e(titulo)}.{n}</figcaption></figure>'


def fig_ancha(numero: str, titulo_sec: str, diagrama: str, titulo: str, texto: str = "") -> str:
    """Sección en una página horizontal propia (diagramas grandes)."""
    svg = diagramas.TODOS[diagrama]()
    h = sec(numero, titulo_sec)
    num = _num_fig(titulo)
    return (f'<div class="fig-ancha">{h}{texto}<figure><div class="lienzo">{svg}</div>'
            f'<figcaption><b>Figura {num}.</b> {e(titulo)}.</figcaption></figure></div>')


def img(src: str, titulo: str, ancho: str = "100%") -> str:
    num = _num_fig(titulo)
    return (f'<figure><img src="{src}" style="width:{ancho};margin:0 auto" alt="{e(titulo)}">'
            f'<figcaption><b>Figura {num}.</b> {e(titulo)}.</figcaption></figure>')


def prioridad(nivel: str) -> str:
    cls = {"Alta": "t-alta", "Media": "t-media", "Baja": "t-baja"}[nivel]
    return f'<span class="tag {cls}">{nivel}</span>'


def ficha_cu(cod, nombre, actor, objetivo, rf, pre, post, flujo, alternos, reglas="", frecuencia="", secundarios="—") -> str:
    def lista(xs):
        return "<ol>" + "".join(f"<li>{x}</li>" for x in xs) + "</ol>"

    def alt(xs):
        return "".join(f"<div style='margin-bottom:1mm'><b>{a}</b> {b}</div>" for a, b in xs)

    filas = [
        ("Actor principal", actor), ("Actores secundarios", secundarios), ("Objetivo", objetivo), ("Requisitos", rf),
        ("Precondiciones", pre), ("Postcondiciones", post), ("Flujo básico", lista(flujo)),
        ("Flujos alternos y excepciones", alt(alternos)),
    ]
    if reglas:
        filas.append(("Reglas de negocio", reglas))
    if frecuencia:
        filas.append(("Frecuencia / prioridad", frecuencia))
    cuerpo = "".join(f'<tr><th class="lado">{a}</th><td>{b}</td></tr>' for a, b in filas)
    return (f'<table class="ficha-cu"><thead><tr class="cab"><th colspan="2"><span class="cod">{cod}</span>{e(nombre)}</th></tr></thead>'
            f"<tbody>{cuerpo}</tbody></table>")
