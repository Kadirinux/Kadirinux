"""Yazı tipini üçgenlere çevirir ki oyun yazıyı da şekil gibi çizsin (kalın kontur, eğme, zıplatma).

Kullanım: python bake.py <çıktı.cs> <SınıfAdı>=<font1.woff2,font2.woff2> ...
Gerekenler: fonttools, brotli, shapely, mapbox_earcut, numpy
"""
from __future__ import annotations

import base64
import struct
import sys

import mapbox_earcut as earcut
import numpy as np
from fontTools.pens.recordingPen import DecomposingRecordingPen
from fontTools.ttLib import TTFont
from shapely.geometry import MultiPolygon, Polygon
from shapely.geometry.polygon import orient
from shapely.ops import unary_union

CHARACTERS = "".join(chr(code) for code in range(33, 127)) + "ÇĞİÖŞÜçğıöşüÂâ’“”…×–•"
OUTLINE_EM = 0.085  # Konturun harften taşma payı.
UNITS = 2000  # Bir em'in tamsayı karşılığı.
CURVE_STEPS = 5


def flatten(recording: list) -> list[list[tuple[float, float]]]:
    contours: list[list[tuple[float, float]]] = []
    current: list[tuple[float, float]] = []
    for command, points in recording:
        if command == "moveTo":
            current = [points[0]]
        elif command == "lineTo":
            current.append(points[0])
        elif command == "curveTo":
            start = current[-1]
            for step in range(1, CURVE_STEPS + 1):
                t = step / CURVE_STEPS
                current.append(tuple(
                    (1 - t) ** 3 * start[k] + 3 * (1 - t) ** 2 * t * points[0][k]
                    + 3 * (1 - t) * t * t * points[1][k] + t ** 3 * points[2][k] for k in (0, 1)))
        elif command == "qCurveTo":
            controls = list(points)
            if controls[-1] is None:  # Üzerinde nokta olmayan TrueType konturu.
                first = tuple((controls[0][k] + controls[-2][k]) / 2 for k in (0, 1))
                current = [first]
                controls[-1] = first
            for index in range(len(controls) - 1):
                start, control = current[-1], controls[index]
                end = controls[index + 1] if index == len(controls) - 2 else tuple(
                    (control[k] + controls[index + 1][k]) / 2 for k in (0, 1))
                for step in range(1, CURVE_STEPS + 1):
                    t = step / CURVE_STEPS
                    current.append(tuple(
                        (1 - t) ** 2 * start[k] + 2 * (1 - t) * t * control[k] + t * t * end[k] for k in (0, 1)))
        elif command in ("closePath", "endPath"):
            contours.append(current)
    return contours


def to_shape(contours: list[list[tuple[float, float]]]) -> Polygon | MultiPolygon:
    """Sıfırdan farklı sarım kuralı: dış ve iç konturlar yönlerinden ayrılır."""
    solids, holes = [], []
    areas = [(Polygon(c).buffer(0), sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(c, c[1:] + c[:1]))) for c in contours if len(c) > 2]
    if not areas:
        return Polygon()
    outer_sign = max(areas, key=lambda item: item[0].area)[1] > 0
    for shape, area in areas:
        (solids if (area > 0) == outer_sign else holes).append(shape)
    return unary_union(solids).difference(unary_union(holes)) if holes else unary_union(solids)


def pack_mesh(shape: Polygon | MultiPolygon, em: float) -> bytes:
    rings: list[np.ndarray] = []
    triangles: list[int] = []
    base = 0
    for polygon in getattr(shape, "geoms", [shape]):
        if polygon.is_empty or polygon.area < em * em * 1e-5:
            continue
        polygon = orient(polygon.simplify(em * 0.0022), 1.0)
        parts = [np.array(ring.coords[:-1]) for ring in (polygon.exterior, *polygon.interiors)]
        points = np.concatenate(parts)
        ends = np.cumsum([len(part) for part in parts]).astype(np.uint32)
        triangles += [int(i) + base for i in earcut.triangulate_float64(points, ends)]
        base += len(points)
        rings += parts
    data = struct.pack("<B", len(rings))
    for ring in rings:
        data += struct.pack("<H", len(ring))
        for x, y in ring:
            data += struct.pack("<hh", round(x / em * UNITS), round(-y / em * UNITS))
    return data + struct.pack("<H", len(triangles)) + struct.pack(f"<{len(triangles)}H", *triangles)


def bake(paths: list[str]) -> bytes:
    fonts = [TTFont(path) for path in paths]
    data = b""
    count = 0
    for character in CHARACTERS:
        font = next((f for f in fonts if ord(character) in f.getBestCmap()), None)
        if font is None:
            print("Eksik karakter:", character)
            continue
        em = font["head"].unitsPerEm
        glyphs = font.getGlyphSet()
        name = font.getBestCmap()[ord(character)]
        pen = DecomposingRecordingPen(glyphs)
        glyphs[name].draw(pen)
        shape = to_shape(flatten(pen.value))
        data += struct.pack("<HH", ord(character), round(font["hmtx"][name][0] / em * UNITS))
        data += pack_mesh(shape, em) + pack_mesh(shape.buffer(em * OUTLINE_EM, quad_segs=3), em)
        count += 1
    spaced = next(font for font in fonts if 32 in font.getBestCmap())
    space = round(spaced["hmtx"][spaced.getBestCmap()[32]][0] / spaced["head"].unitsPerEm * UNITS)
    return struct.pack("<HH", count, space) + data


def main() -> None:
    lines = ["// Tools/FontBake/bake.py üretir, elle değiştirme. Yazı tipleri SIL OFL 1.1 lisanslıdır.",
             "namespace Yawa.Bazaar.Core", "{", "    internal static class GlyphData", "    {"]
    for argument in sys.argv[2:]:
        name, paths = argument.split("=")
        text = base64.b64encode(bake(paths.split(","))).decode()
        print(name, len(text))
        rows = [f'            "{text[i:i + 160]}"' for i in range(0, len(text), 160)]
        lines += [f"        public const string {name} =", " +\n".join(rows) + ";"]
    lines += ["    }", "}"]
    with open(sys.argv[1], "w", encoding="utf-8") as file:
        file.write("\n".join(lines) + "\n")


if __name__ == "__main__":
    main()
