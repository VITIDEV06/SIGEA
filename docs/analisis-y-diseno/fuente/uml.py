"""
Mini-librería para dibujar diagramas UML en SVG con medidas de texto reales
(Segoe UI medido con Pillow), de modo que el texto nunca se sale de las figuras.
"""
from __future__ import annotations

import html
import math
from PIL import ImageFont

FUENTES = "C:/Windows/Fonts/"
INK = "#1E2A38"
PRI = "#156082"
PRI50 = "#E8F1F5"
PRI100 = "#D3E4EC"
NAVY = "#15253A"
GOLD = "#B8892B"
GOLD50 = "#FBF4E6"
MUTED = "#66768A"
LINE = "#3A4A5C"
SOFT = "#F5F7FA"
GREEN = "#1E7B4F"
GREEN50 = "#E6F4EC"
RED = "#B4232C"
RED50 = "#FBEAEA"

_cache: dict = {}


def _font(size: float, bold=False, italic=False):
    key = (size, bold, italic)
    if key not in _cache:
        nombre = "segoeuiz.ttf" if bold and italic else "segoeuib.ttf" if bold else "segoeuii.ttf" if italic else "segoeui.ttf"
        _cache[key] = ImageFont.truetype(FUENTES + nombre, int(size * 8))
    return _cache[key]


def tw(s: str, size=12, bold=False, italic=False) -> float:
    """Ancho en px del texto con Segoe UI."""
    return _font(size, bold, italic).getlength(s) / 8


def wrap(s: str, maxw: float, size=12, bold=False) -> list[str]:
    lineas = []
    for parrafo in s.split("\n"):
        actual = ""
        for palabra in parrafo.split(" "):
            prueba = (actual + " " + palabra).strip()
            if actual and tw(prueba, size, bold) > maxw:
                lineas.append(actual)
                actual = palabra
            else:
                actual = prueba
        lineas.append(actual)
    return lineas


def esc(s) -> str:
    return html.escape(str(s), quote=True)


# ---------------------------------------------------------------- marcadores
DEFS = f"""
<svg width="0" height="0" style="position:absolute" aria-hidden="true"><defs>
 <marker id="m-open" viewBox="0 0 12 12" refX="11" refY="6" markerWidth="12" markerHeight="12" markerUnits="userSpaceOnUse" orient="auto-start-reverse">
   <path d="M1,1.5 L11,6 L1,10.5" fill="none" stroke="{LINE}" stroke-width="1.4" stroke-linejoin="round"/></marker>
 <marker id="m-fill" viewBox="0 0 12 12" refX="11.5" refY="6" markerWidth="11" markerHeight="11" markerUnits="userSpaceOnUse" orient="auto-start-reverse">
   <path d="M0.5,1.2 L11.5,6 L0.5,10.8 z" fill="{LINE}"/></marker>
 <marker id="m-tri" viewBox="0 0 16 16" refX="15" refY="8" markerWidth="15" markerHeight="15" markerUnits="userSpaceOnUse" orient="auto-start-reverse">
   <path d="M1,1 L15,8 L1,15 z" fill="#fff" stroke="{LINE}" stroke-width="1.3" stroke-linejoin="round"/></marker>
 <marker id="m-dia" viewBox="0 0 22 12" refX="21" refY="6" markerWidth="20" markerHeight="11" markerUnits="userSpaceOnUse" orient="auto-start-reverse">
   <path d="M1,6 L11,1 L21,6 L11,11 z" fill="{LINE}" stroke="{LINE}" stroke-width="1"/></marker>
 <marker id="m-odia" viewBox="0 0 22 12" refX="21" refY="6" markerWidth="20" markerHeight="11" markerUnits="userSpaceOnUse" orient="auto-start-reverse">
   <path d="M1,6 L11,1 L21,6 L11,11 z" fill="#fff" stroke="{LINE}" stroke-width="1.2"/></marker>
 <marker id="er-one" viewBox="0 0 22 20" refX="22" refY="10" markerWidth="22" markerHeight="20" markerUnits="userSpaceOnUse" orient="auto-start-reverse">
   <path d="M0,10 L22,10 M13,3 L13,17 M17.5,3 L17.5,17" fill="none" stroke="{LINE}" stroke-width="1.3"/></marker>
 <marker id="er-zone" viewBox="0 0 22 20" refX="22" refY="10" markerWidth="22" markerHeight="20" markerUnits="userSpaceOnUse" orient="auto-start-reverse">
   <path d="M0,10 L5,10 M13,10 L22,10 M17.5,3 L17.5,17" fill="none" stroke="{LINE}" stroke-width="1.3"/>
   <circle cx="9" cy="10" r="4" fill="#fff" stroke="{LINE}" stroke-width="1.3"/></marker>
 <marker id="er-many" viewBox="0 0 22 20" refX="22" refY="10" markerWidth="22" markerHeight="20" markerUnits="userSpaceOnUse" orient="auto-start-reverse">
   <path d="M0,10 L22,10 M11,10 L22,3 M11,10 L22,17 M7,3 L7,17" fill="none" stroke="{LINE}" stroke-width="1.3"/></marker>
 <marker id="er-zmany" viewBox="0 0 22 20" refX="22" refY="10" markerWidth="22" markerHeight="20" markerUnits="userSpaceOnUse" orient="auto-start-reverse">
   <path d="M8,10 L22,10 M12,10 L22,3 M12,10 L22,17" fill="none" stroke="{LINE}" stroke-width="1.3"/>
   <circle cx="4.5" cy="10" r="3.6" fill="#fff" stroke="{LINE}" stroke-width="1.3"/></marker>
</defs></svg>
"""


# ---------------------------------------------------------------- geometría
class Shape:
    def __init__(self, x, y, w, h):
        self.x, self.y, self.w, self.h = x, y, w, h

    @property
    def cx(self): return self.x + self.w / 2

    @property
    def cy(self): return self.y + self.h / 2

    @property
    def right(self): return self.x + self.w

    @property
    def bottom(self): return self.y + self.h

    def side(self, lado: str, t: float = 0.5):
        """Punto sobre un lado: top/bottom/left/right, t en [0,1]."""
        if lado == "top": return (self.x + self.w * t, self.y)
        if lado == "bottom": return (self.x + self.w * t, self.bottom)
        if lado == "left": return (self.x, self.y + self.h * t)
        if lado == "right": return (self.right, self.y + self.h * t)
        raise ValueError(lado)

    def toward(self, px, py):
        """Intersección del borde con la recta centro→punto."""
        dx, dy = px - self.cx, py - self.cy
        if dx == 0 and dy == 0: return (self.cx, self.cy)
        sx = (self.w / 2) / abs(dx) if dx else math.inf
        sy = (self.h / 2) / abs(dy) if dy else math.inf
        s = min(sx, sy)
        return (self.cx + dx * s, self.cy + dy * s)


class Ellipse(Shape):
    def toward(self, px, py):
        rx, ry = self.w / 2, self.h / 2
        dx, dy = px - self.cx, py - self.cy
        if dx == 0 and dy == 0: return (self.cx, self.cy)
        t = 1 / math.sqrt((dx / rx) ** 2 + (dy / ry) ** 2)
        return (self.cx + dx * t, self.cy + dy * t)


class Diamond(Shape):
    def toward(self, px, py):
        dx, dy = px - self.cx, py - self.cy
        if dx == 0 and dy == 0: return (self.cx, self.cy)
        t = 1 / (abs(dx) / (self.w / 2) + abs(dy) / (self.h / 2))
        return (self.cx + dx * t, self.cy + dy * t)


class Circle(Ellipse):
    pass


# ---------------------------------------------------------------- diagrama
class D:
    def __init__(self, w, h, frame: str | None = None):
        self.w, self.h = w, h
        self.p: list[str] = []
        self.frame = frame

    # -- básicos
    def add(self, s): self.p.append(s)

    def text(self, x, y, s, size=12, anchor="middle", bold=False, italic=False, fill=INK, halo=False, cls=None, underline=False):
        attrs = f'x="{x:.1f}" y="{y:.1f}" font-size="{size}" text-anchor="{anchor}" fill="{fill}"'
        if bold: attrs += ' font-weight="700"'
        if italic: attrs += ' font-style="italic"'
        if halo: attrs += ' stroke="#fff" stroke-width="4" stroke-linejoin="round" paint-order="stroke"'
        if underline: attrs += ' text-decoration="underline"'
        if cls: attrs += f' class="{cls}"'
        self.add(f"<text {attrs}>{esc(s)}</text>")

    def lines(self, cx, cy, lineas, size=12, bold=False, italic=False, fill=INK, lh=None, anchor="middle"):
        """Bloque de líneas centrado verticalmente en cy."""
        lh = lh or size * 1.25
        y0 = cy - (len(lineas) - 1) * lh / 2 + size * 0.36
        for i, l in enumerate(lineas):
            self.text(cx, y0 + i * lh, l, size, anchor, bold, italic, fill)

    def rect(self, x, y, w, h, rx=0, fill="#fff", stroke=LINE, sw=1.3, dash=None, extra=""):
        d = f' stroke-dasharray="{dash}"' if dash else ""
        self.add(f'<rect x="{x:.1f}" y="{y:.1f}" width="{w:.1f}" height="{h:.1f}" rx="{rx}" fill="{fill}" stroke="{stroke}" stroke-width="{sw}"{d} {extra}/>')

    def path(self, pts, end=None, start=None, dash=None, stroke=LINE, sw=1.3, fill="none", rounded=True):
        d = "M" + " L".join(f"{x:.1f},{y:.1f}" for x, y in pts)
        attrs = f'd="{d}" fill="{fill}" stroke="{stroke}" stroke-width="{sw}" stroke-linejoin="round"'
        if dash: attrs += f' stroke-dasharray="{dash}"'
        if end: attrs += f' marker-end="url(#{end})"'
        if start: attrs += f' marker-start="url(#{start})"'
        self.add(f"<path {attrs}/>")

    # -- marco UML (pentágono con el nombre del diagrama)
    def _frame(self):
        if not self.frame: return ""
        w = tw(self.frame, 11.5, True) + 22
        return (f'<rect x="1" y="1" width="{self.w - 2}" height="{self.h - 2}" fill="none" stroke="{MUTED}" stroke-width="1"/>'
                f'<path d="M1,1 H{w} V15 L{w - 9},24 H1 Z" fill="{PRI50}" stroke="{MUTED}" stroke-width="1"/>'
                f'<text x="9" y="16.5" font-size="11.5" font-weight="700" fill="{NAVY}">{esc(self.frame)}</text>')

    def svg(self, cls="uml") -> str:
        return (f'<svg class="{cls}" viewBox="0 0 {self.w} {self.h}" xmlns="http://www.w3.org/2000/svg" '
                f'font-family="Segoe UI, system-ui, sans-serif">{self._frame()}{"".join(self.p)}</svg>')

    # ------------------------------------------------------------ conectores
    def connect(self, a: Shape, b: Shape, end=None, start=None, dash=None, label=None, lsize=10.5, loff=(0, -5), via=None, litalic=False):
        """Línea recta (o con puntos intermedios) entre los bordes de dos figuras."""
        via = via or []
        p1 = a.toward(*(via[0] if via else (b.cx, b.cy)))
        p2 = b.toward(*(via[-1] if via else (a.cx, a.cy)))
        pts = [p1, *via, p2]
        self.path(pts, end=end, start=start, dash=dash)
        if label:
            i = len(pts) // 2
            (x1, y1), (x2, y2) = pts[i - 1], pts[i]
            self.text((x1 + x2) / 2 + loff[0], (y1 + y2) / 2 + loff[1], label, lsize, halo=True, fill=NAVY, italic=litalic)
        return pts

    def assoc(self, actor: Shape, uc: Shape, lado="left"):
        """Asociación actor–caso de uso que llega a la punta lateral del óvalo (evita cruzar otros óvalos)."""
        tip = (uc.x, uc.cy) if lado == "left" else (uc.right, uc.cy)
        p1 = actor.toward(*tip)
        self.path([p1, tip])

    def ortho(self, pts, end=None, start=None, dash=None, label=None, lpos=None, lsize=10.5, anchor="middle", lfill=NAVY):
        self.path(pts, end=end, start=start, dash=dash)
        if label:
            x, y = lpos if lpos else ((pts[0][0] + pts[1][0]) / 2, (pts[0][1] + pts[1][1]) / 2 - 5)
            self.text(x, y, label, lsize, anchor, halo=True, fill=lfill)

    # ------------------------------------------------------------ casos de uso
    def actor(self, cx, top, nombre, size=11.5, abstract=False) -> Shape:
        s = 1.0
        hy = top + 8
        self.add(f'<g stroke="{NAVY}" stroke-width="1.6" fill="none" stroke-linecap="round">'
                 f'<circle cx="{cx}" cy="{hy}" r="7.5" fill="#fff"/>'
                 f'<path d="M{cx},{hy + 7.5} V{hy + 27} M{cx - 13},{hy + 14} H{cx + 13} M{cx},{hy + 27} L{cx - 10},{hy + 41} M{cx},{hy + 27} L{cx + 10},{hy + 41}"/></g>')
        lineas = wrap(nombre, 110, size, True)
        for i, l in enumerate(lineas):
            self.text(cx, top + 66 + i * 13.5, l, size, bold=True, italic=abstract, fill=NAVY)
        s = Shape(cx - 18, top + 2, 36, 50)   # el cuerpo: las asociaciones salen de la figura
        s.label_bottom = top + 58 + len(lineas) * 13.5
        return s

    def usecase(self, cx, cy, texto, w=150, size=11, fill=PRI50, stroke=PRI, code=None) -> Ellipse:
        lineas = wrap(texto, w - 34, size)
        if code: lineas = [code] + lineas
        h = max(40, len(lineas) * size * 1.22 + 18)
        self.add(f'<ellipse cx="{cx}" cy="{cy}" rx="{w / 2}" ry="{h / 2}" fill="{fill}" stroke="{stroke}" stroke-width="1.3"/>')
        lh = size * 1.22
        y0 = cy - (len(lineas) - 1) * lh / 2 + size * 0.36
        for i, l in enumerate(lineas):
            if code and i == 0:
                self.text(cx, y0, l, size - 1.5, bold=True, fill=PRI)
            else:
                self.text(cx, y0 + i * lh, l, size)
        return Ellipse(cx - w / 2, cy - h / 2, w, h)

    def boundary(self, x, y, w, h, nombre):
        self.rect(x, y, w, h, rx=6, fill="#fff", stroke=NAVY, sw=1.4)
        self.text(x + w / 2, y + 18, nombre, 12, bold=True, fill=NAVY)

    # ------------------------------------------------------------ clases
    def klass(self, x, y, nombre, attrs=(), ops=(), stereo=None, w=None, size=10.5, italic=False,
              head=PRI, headtext="#fff", body="#fff", min_w=120) -> Shape:
        lh = size * 1.38
        titulo_h = 22 + (13 if stereo else 0)
        anchos = [tw(nombre, size + 1, True) + 24] + [tw(a, size) + 18 for a in [*attrs, *ops]]
        if stereo: anchos.append(tw(f"«{stereo}»", size - 1) + 20)
        w = w or max(min_w, max(anchos))
        ah = (len(attrs) * lh + 8) if attrs else 8
        oh = (len(ops) * lh + 8) if ops else 0
        h = titulo_h + ah + oh
        self.rect(x, y, w, h, rx=3, fill=body, stroke=LINE)
        self.add(f'<path d="M{x},{y + 3} Q{x},{y} {x + 3},{y} H{x + w - 3} Q{x + w},{y} {x + w},{y + 3} V{y + titulo_h} H{x} Z" fill="{head}" stroke="{LINE}" stroke-width="1.3"/>')
        ty = y + 15
        if stereo:
            self.text(x + w / 2, ty - 1, f"«{stereo}»", size - 1.5, fill=headtext, italic=False)
            ty += 13
        self.text(x + w / 2, ty + 1, nombre, size + 1, bold=True, italic=italic, fill=headtext)
        yy = y + titulo_h
        for i, a in enumerate(attrs):
            self.text(x + 8, yy + 4 + lh * (i + 0.75), a, size, anchor="start")
        if ops:
            yo = yy + ah
            self.add(f'<line x1="{x}" y1="{yo}" x2="{x + w}" y2="{yo}" stroke="{LINE}" stroke-width="1"/>')
            for i, o in enumerate(ops):
                self.text(x + 8, yo + 4 + lh * (i + 0.75), o, size, anchor="start", italic=o.endswith("{abstract}"))
        return Shape(x, y, w, h)

    def mult(self, x, y, s, anchor="middle"):
        self.text(x, y, s, 10, anchor, fill=NAVY, halo=True)

    # ------------------------------------------------------------ paquetes / componentes / nodos
    def package(self, x, y, w, h, nombre, fill="#fff", stereo=None, tabw=None) -> Shape:
        tabw = tabw or max(70, tw(nombre, 11, True) + 20)
        self.add(f'<path d="M{x},{y} H{x + tabw} V{y + 16} H{x} Z" fill="{fill}" stroke="{LINE}" stroke-width="1.3"/>')
        self.rect(x, y + 16, w, h - 16, fill=fill, stroke=LINE)
        self.text(x + 8, y + 12, nombre, 11, "start", bold=True, fill=NAVY)
        if stereo: self.text(x + w - 8, y + 30, f"«{stereo}»", 9.5, "end", fill=MUTED)
        return Shape(x, y, w, h)

    def component(self, x, y, w, h, nombre, stereo="component", fill="#fff", size=11, detalle=None) -> Shape:
        self.rect(x, y, w, h, rx=3, fill=fill, stroke=LINE)
        ix, iy = x + w - 22, y + 7
        self.add(f'<g stroke="{LINE}" stroke-width="1.1" fill="#fff"><rect x="{ix + 4}" y="{iy}" width="13" height="16"/>'
                 f'<rect x="{ix}" y="{iy + 3}" width="8" height="4"/><rect x="{ix}" y="{iy + 9}" width="8" height="4"/></g>')
        cy = y + 18
        if stereo:
            self.text(x + (w - 18) / 2, cy, f"«{stereo}»", 9.5, fill=MUTED)
            cy += 14
        for i, l in enumerate(wrap(nombre, w - 34, size, True)):
            self.text(x + (w - 18) / 2, cy + i * 14, l, size, bold=True, fill=NAVY)
            last = cy + i * 14
        if detalle:
            for j, l in enumerate(detalle):
                self.text(x + w / 2, last + 16 + j * 13, l, 9.5, fill=MUTED)
        return Shape(x, y, w, h)

    def node(self, x, y, w, h, nombre, stereo="device", fill=SOFT, depth=10) -> Shape:
        d = depth
        self.add(f'<path d="M{x},{y + d} L{x + d},{y} H{x + w + d} V{y + h - d} L{x + w},{y + h} " fill="{PRI100}" stroke="{LINE}" stroke-width="1.3"/>')
        self.add(f'<path d="M{x + w},{y + d} L{x + w + d},{y}" stroke="{LINE}" stroke-width="1.3"/>')
        self.rect(x, y + d, w, h - d, fill=fill, stroke=LINE)
        self.text(x + w / 2, y + d + 16, f"«{stereo}»", 9.5, fill=MUTED)
        self.text(x + w / 2, y + d + 31, nombre, 11.5, bold=True, fill=NAVY)
        return Shape(x, y + d, w, h - d)

    def artifact(self, x, y, w, h, nombre, stereo="artifact", fill="#fff") -> Shape:
        self.rect(x, y, w, h, rx=2, fill=fill, stroke=LINE)
        fx, fy = x + w - 16, y + 5
        self.add(f'<path d="M{fx},{fy} h7 l4,4 v10 h-11 z M{fx + 7},{fy} v4 h4" fill="#fff" stroke="{LINE}" stroke-width="1"/>')
        self.text(x + (w - 14) / 2, y + 16, f"«{stereo}»", 9, fill=MUTED)
        for i, l in enumerate(wrap(nombre, w - 26, 10.5, True)):
            self.text(x + (w - 14) / 2, y + 31 + i * 13, l, 10.5, bold=True, fill=NAVY)
        return Shape(x, y, w, h)

    def lollipop(self, x, y, nombre, lado="top", largo=18, anchor=None):
        """Interfaz provista (círculo) que sale de (x,y)."""
        dx, dy = {"top": (0, -1), "bottom": (0, 1), "left": (-1, 0), "right": (1, 0)}[lado]
        ex, ey = x + dx * largo, y + dy * largo
        cx, cy = ex + dx * 6, ey + dy * 6
        self.add(f'<line x1="{x}" y1="{y}" x2="{ex}" y2="{ey}" stroke="{LINE}" stroke-width="1.3"/>'
                 f'<circle cx="{cx}" cy="{cy}" r="6" fill="#fff" stroke="{LINE}" stroke-width="1.3"/>')
        if nombre:
            ox, oy = {"top": (0, -12), "bottom": (0, 20), "left": (-10, 4), "right": (10, 4)}[lado]
            self.text(cx + ox, cy + oy, nombre, 9.5, anchor or ("end" if lado == "left" else "start" if lado == "right" else "middle"), fill=NAVY, halo=True)
        return (cx, cy)

    def database(self, cx, y, w, h, nombre, sub=None) -> Shape:
        rx, ry = w / 2, 8
        x = cx - rx
        self.add(f'<path d="M{x},{y + ry} V{y + h - ry} A{rx},{ry} 0 0 0 {x + w},{y + h - ry} V{y + ry}" fill="{PRI50}" stroke="{LINE}" stroke-width="1.3"/>'
                 f'<ellipse cx="{cx}" cy="{y + ry}" rx="{rx}" ry="{ry}" fill="{PRI100}" stroke="{LINE}" stroke-width="1.3"/>')
        self.text(cx, y + h / 2 + 6, nombre, 11, bold=True, fill=NAVY)
        if sub: self.text(cx, y + h / 2 + 20, sub, 9.5, fill=MUTED)
        return Shape(x, y, w, h)

    def note(self, x, y, w, texto, size=10, fill=GOLD50) -> Shape:
        lineas = wrap(texto, w - 18, size)
        h = len(lineas) * size * 1.3 + 12
        self.add(f'<path d="M{x},{y} H{x + w - 10} L{x + w},{y + 10} V{y + h} H{x} Z" fill="{fill}" stroke="{GOLD}" stroke-width="1.1"/>'
                 f'<path d="M{x + w - 10},{y} V{y + 10} H{x + w}" fill="none" stroke="{GOLD}" stroke-width="1.1"/>')
        for i, l in enumerate(lineas):
            self.text(x + 8, y + 6 + size * 1.3 * (i + 0.8), l, size, "start")
        return Shape(x, y, w, h)

    # ------------------------------------------------------------ estados / actividad
    def state(self, x, y, w, h, nombre, detalle=(), fill=PRI50, stroke=PRI) -> Shape:
        self.rect(x, y, w, h, rx=12, fill=fill, stroke=stroke, sw=1.4)
        if detalle:
            self.text(x + w / 2, y + 17, nombre, 11.5, bold=True, fill=NAVY)
            self.add(f'<line x1="{x}" y1="{y + 25}" x2="{x + w}" y2="{y + 25}" stroke="{stroke}" stroke-width="1"/>')
            for i, l in enumerate(detalle):
                self.text(x + 8, y + 39 + i * 13, l, 9.5, "start", fill=INK)
        else:
            self.lines(x + w / 2, y + h / 2, wrap(nombre, w - 14, 11.5, True), 11.5, bold=True, fill=NAVY)
        return Shape(x, y, w, h)

    def initial(self, cx, cy, r=8) -> Circle:
        self.add(f'<circle cx="{cx}" cy="{cy}" r="{r}" fill="{NAVY}"/>')
        return Circle(cx - r, cy - r, 2 * r, 2 * r)

    def final(self, cx, cy, r=10) -> Circle:
        self.add(f'<circle cx="{cx}" cy="{cy}" r="{r}" fill="#fff" stroke="{NAVY}" stroke-width="1.5"/><circle cx="{cx}" cy="{cy}" r="{r - 4}" fill="{NAVY}"/>')
        return Circle(cx - r, cy - r, 2 * r, 2 * r)

    def action(self, cx, cy, texto, w=150, size=10.5, fill="#fff", stroke=LINE, bold=False) -> Shape:
        lineas = wrap(texto, w - 16, size, bold)
        h = max(32, len(lineas) * size * 1.25 + 14)
        x, y = cx - w / 2, cy - h / 2
        self.rect(x, y, w, h, rx=10, fill=fill, stroke=stroke, sw=1.3)
        self.lines(cx, cy, lineas, size, bold=bold)
        return Shape(x, y, w, h)

    def decision(self, cx, cy, w=26, h=26, label=None) -> Diamond:
        self.add(f'<path d="M{cx},{cy - h / 2} L{cx + w / 2},{cy} L{cx},{cy + h / 2} L{cx - w / 2},{cy} Z" fill="{GOLD50}" stroke="{LINE}" stroke-width="1.3"/>')
        if label: self.text(cx, cy - h / 2 - 5, label, 9.5, fill=MUTED)
        return Diamond(cx - w / 2, cy - h / 2, w, h)

    def bar(self, cx, cy, w=90, horizontal=True) -> Shape:
        if horizontal:
            self.rect(cx - w / 2, cy - 3, w, 6, fill=NAVY, stroke=NAVY, sw=0)
            return Shape(cx - w / 2, cy - 3, w, 6)
        self.rect(cx - 3, cy - w / 2, 6, w, fill=NAVY, stroke=NAVY, sw=0)
        return Shape(cx - 3, cy - w / 2, 6, w)

    def lanes(self, x, y, h, carriles):
        """Particiones verticales: [(nombre, ancho), ...]."""
        xx = x
        for nombre, w in carriles:
            self.rect(xx, y, w, h, fill="none", stroke=MUTED, sw=1)
            self.rect(xx, y, w, 26, fill=PRI50, stroke=MUTED, sw=1)
            self.text(xx + w / 2, y + 17, nombre, 11, bold=True, fill=NAVY)
            xx += w

    # ------------------------------------------------------------ entidad-relación
    def entity(self, x, y, nombre, cols, w=None, size=10) -> Shape:
        """cols: [(clave, nombre, tipo)] clave en {'PK','FK','PF','UQ',''}"""
        lh = size * 1.45
        w = w or max(150, tw(nombre, 11.5, True) + 30, max(tw(n, size) + tw(t, size - 0.5) + 58 for _, n, t in cols))
        h = 24 + len(cols) * lh + 8
        self.rect(x, y, w, h, rx=3, fill="#fff", stroke=LINE)
        self.add(f'<path d="M{x},{y + 3} Q{x},{y} {x + 3},{y} H{x + w - 3} Q{x + w},{y} {x + w},{y + 3} V{y + 24} H{x} Z" fill="{NAVY}" stroke="{LINE}" stroke-width="1.3"/>')
        self.text(x + w / 2, y + 16.5, nombre, 11.5, bold=True, fill="#fff")
        for i, (k, n, t) in enumerate(cols):
            yy = y + 24 + 4 + lh * (i + 0.72)
            color = GOLD if "P" in k else PRI if k in ("FK", "UQ") else MUTED
            if k: self.text(x + 8, yy, k, size - 1.5, "start", bold=True, fill=color)
            self.text(x + 34, yy, n, size, "start", bold=("P" in k))
            self.text(x + w - 8, yy, t, size - 0.5, "end", fill=MUTED)
        return Shape(x, y, w, h)


# ---------------------------------------------------------------- secuencia
class Seq:
    """Constructor de diagramas de secuencia con distribución automática."""

    def __init__(self, participantes, frame=None, min_gap=118, size=10.5):
        # participantes: [(tipo, etiqueta)] tipo: actor | obj | db | boundary
        self.part = participantes
        self.steps = []
        self.frame = frame
        self.min_gap = min_gap
        self.size = size

    def msg(self, a, b, label, kind="sync"): self.steps.append(("msg", a, b, label, kind)); return self
    def ret(self, a, b, label=""): return self.msg(a, b, label, "ret")
    def self_(self, a, label): self.steps.append(("self", a, label)); return self
    def act(self, i): self.steps.append(("act", i)); return self
    def deact(self, i): self.steps.append(("deact", i)); return self
    def frag(self, op, guard, cols=None): self.steps.append(("frag", op, guard, cols)); return self
    def else_(self, guard): self.steps.append(("else", guard)); return self
    def end(self): self.steps.append(("end",)); return self
    def note(self, i, texto, w=170): self.steps.append(("note", i, texto, w)); return self
    def gap(self, h=10): self.steps.append(("gap", h)); return self

    def render(self) -> str:
        n = len(self.part)
        bw = [max(84, tw(l, 10.5, True) + 22) for _, l in self.part]
        gaps = [max(self.min_gap, (bw[i] + bw[i + 1]) / 2 + 26) for i in range(n - 1)]
        for st in self.steps:
            if st[0] == "msg":
                a, b = sorted((st[1], st[2]))
                need = tw(st[3], self.size) + 34
                have = sum(gaps[a:b])
                if need > have and b > a:
                    extra = (need - have) / (b - a)
                    for k in range(a, b): gaps[k] += extra
            if st[0] == "self" and st[1] < n - 1:
                need = tw(st[2], self.size) + 52
                if need > gaps[st[1]]: gaps[st[1]] = need
        left = 26 + bw[0] / 2
        xs = [left]
        for g in gaps: xs.append(xs[-1] + g)
        W = xs[-1] + bw[-1] / 2 + 26
        # nota más a la derecha
        for st in self.steps:
            if st[0] == "note": W = max(W, xs[st[1]] + 14 + st[3] + 20)
            if st[0] == "self" and st[1] == n - 1: W = max(W, xs[-1] + tw(st[2], self.size) + 60)
        top = 36 if self.frame else 14
        head_h = 40
        body: list[str] = []
        d = D(W, 10, self.frame)
        # cabeceras
        for i, (tipo, lab) in enumerate(self.part):
            x = xs[i]
            if tipo == "actor":
                d.add(f'<g stroke="{NAVY}" stroke-width="1.5" fill="none" stroke-linecap="round"><circle cx="{x}" cy="{top + 6}" r="6" fill="#fff"/>'
                      f'<path d="M{x},{top + 12} V{top + 25} M{x - 9},{top + 16} H{x + 9} M{x},{top + 25} L{x - 7},{top + 34} M{x},{top + 25} L{x + 7},{top + 34}"/></g>')
                d.text(x, top + 47, lab, 10.5, bold=True, fill=NAVY)
            elif tipo == "db":
                rx = bw[i] / 2
                d.add(f'<path d="M{x - rx},{top + 6} V{top + 40} A{rx},6 0 0 0 {x + rx},{top + 40} V{top + 6}" fill="{PRI50}" stroke="{LINE}" stroke-width="1.3"/>'
                      f'<ellipse cx="{x}" cy="{top + 6}" rx="{rx}" ry="6" fill="{PRI100}" stroke="{LINE}" stroke-width="1.3"/>')
                d.text(x, top + 30, lab, 10.5, bold=True, fill=NAVY)
            else:
                fill = GOLD50 if tipo == "boundary" else "#fff"
                d.rect(x - bw[i] / 2, top, bw[i], 34, rx=3, fill=fill)
                d.text(x, top + 21.5, lab, 10.5, bold=True, fill=NAVY, underline=lab.startswith(":"))
        y = top + head_h + 26
        activos = {i: [] for i in range(n)}
        frags = []
        depth_x = lambda depth: depth * 7

        def edge(i, hacia_derecha):
            off = 5 * len(activos[i])
            return xs[i] + (off if hacia_derecha else -off) if activos[i] else xs[i]

        for st in self.steps:
            k = st[0]
            if k == "msg":
                _, a, b, lab, kind = st
                derecha = xs[b] > xs[a]
                x1 = edge(a, derecha)
                x2 = edge(b, not derecha)
                if kind == "ret":
                    d.path([(x1, y), (x2, y)], end="m-open", dash="5 4")
                elif kind == "async":
                    d.path([(x1, y), (x2, y)], end="m-open")
                else:
                    d.path([(x1, y), (x2, y)], end="m-fill")
                d.text((x1 + x2) / 2, y - 5, lab, self.size, fill=INK if kind != "ret" else MUTED, halo=True)
                y += 30
            elif k == "self":
                _, a, lab = st
                x1 = edge(a, True)
                d.path([(x1, y - 6), (x1 + 30, y - 6), (x1 + 30, y + 10), (x1 + 3, y + 10)], end="m-fill")
                d.text(x1 + 36, y + 6, lab, self.size, "start", halo=True)
                y += 34
            elif k == "act":
                activos[st[1]].append(y - 33)
            elif k == "deact":
                y0 = activos[st[1]].pop()
                lvl = len(activos[st[1]])
                body.append((st[1], lvl, y0, y - 25))
            elif k == "frag":
                _, op, guard, cols = st
                frags.append((op, guard, cols, y - 14, [], len(frags)))
                y += 26
            elif k == "else":
                frags[-1][4].append((y - 14, st[1]))
                y += 24
            elif k == "end":
                op, guard, cols, y0, elses, depth = frags.pop()
                a, b = cols if cols else (0, n - 1)
                x0 = xs[a] - bw[a] / 2 - 10 + depth_x(depth) if a == 0 else xs[a] - 46 + depth_x(depth)
                x0 = max(x0, 8 + depth_x(depth))
                x1 = xs[b] + bw[b] / 2 + 10 - depth_x(depth) if b == n - 1 else xs[b] + 46 - depth_x(depth)
                y1 = y - 8
                lw = tw(op, 10.5, True) + 16
                d.add(f'<rect x="{x0}" y="{y0}" width="{x1 - x0}" height="{y1 - y0}" fill="none" stroke="{MUTED}" stroke-width="1.1"/>'
                      f'<path d="M{x0},{y0} H{x0 + lw} V{y0 + 11} L{x0 + lw - 7},{y0 + 18} H{x0} Z" fill="{PRI50}" stroke="{MUTED}" stroke-width="1.1"/>')
                d.text(x0 + 7, y0 + 13, op, 10.5, "start", bold=True, fill=NAVY)
                d.text(x0 + lw + 6, y0 + 13, guard, 10, "start", italic=True, fill=NAVY, halo=True)
                for (ye, g) in elses:
                    d.add(f'<line x1="{x0}" y1="{ye}" x2="{x1}" y2="{ye}" stroke="{MUTED}" stroke-width="1.1" stroke-dasharray="6 4"/>')
                    d.text(x0 + 8, ye + 14, g, 10, "start", italic=True, fill=NAVY, halo=True)
                y += 12
            elif k == "note":
                _, i, texto, w = st
                s = d.note(xs[i] + 14, y - 12, w, texto, 9.5)
                y += s.h + 10
            elif k == "gap":
                y += st[1]
        H = y + 10
        # líneas de vida (debajo de todo)
        vida = "".join(f'<line x1="{xs[i]}" y1="{top + (48 if t == "actor" else 46 if t == "db" else 34)}" x2="{xs[i]}" y2="{H - 8}" stroke="{MUTED}" stroke-width="1.1" stroke-dasharray="5 4"/>'
                       for i, (t, _) in enumerate(self.part))
        barras = "".join(f'<rect x="{xs[i] - 5 + 5 * lvl}" y="{y0}" width="10" height="{max(8, y1 - y0)}" fill="{PRI100}" stroke="{LINE}" stroke-width="1.1"/>'
                         for i, lvl, y0, y1 in body)
        d.p.insert(0, vida + barras)
        d.h = H
        return d.svg()
