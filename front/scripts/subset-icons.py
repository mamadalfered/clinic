#!/usr/bin/env python3
"""
subset-icons.py — ساخت فونت subset آیکون‌ها از مانیفست.

فونت کامل Material Symbols (~۳٫۴MB) در scripts/fonts نگه داشته می‌شود و
خروجی subset (فقط آیکون‌های src/shared/ui/icon-names.txt) جای فونت عمومی می‌نشیند.

چرا نام‌ها کافی است: در این فونت هر آیکون با لیگاچر حروف لاتین (مثل
«agriculture») در GSUB به گلیف مقصد نگاشت می‌شود؛ چند نام قدیمی (مثل
«location_on») به گلیف تغییرنام‌یافته («place») اشاره می‌کنند. پس برخلاف
pyftsubset --text، گلیف مقصد باید صریح نگه داشته شود، وگرنه متن خام رندر
می‌شود.

استفاده (از پوشهٔ front):
  python scripts/subset-icons.py
  npm run icons:subset          ← همان دستور از طریق npm

پیش‌نیاز: pip install fonttools brotli
"""

from __future__ import annotations

import sys
from pathlib import Path

from fontTools import subset
from fontTools.ttLib import TTFont

ROOT = Path(__file__).resolve().parent.parent
FULL_FONT = ROOT / "scripts/fonts/material-symbols-outlined.full.woff2"
MANIFEST = ROOT / "src/shared/ui/icon-names.txt"
OUTPUT = ROOT / "public/assets/fonts/material-symbols-outlined.woff2"
REQUIRED_AXES = ("FILL", "GRAD", "opsz", "wght")


def read_manifest() -> list[str]:
    names = []
    for line in MANIFEST.read_text(encoding="utf-8").splitlines():
        line = line.strip()
        if line and not line.startswith("#"):
            names.append(line)
    return names


def ligature_map(font: TTFont) -> dict[tuple[str, tuple[str, ...]], str]:
    """(گلیف اول، گلیف‌های بعدی) → گلیف مقصد؛ ExtensionSubst باز می‌شود."""
    table = font["GSUB"].table
    ligatures: dict[tuple[str, tuple[str, ...]], str] = {}

    for lookup in table.LookupList.Lookup:
        for subtable in lookup.SubTable:
            subtables = [subtable]
            if getattr(subtable, "ExtSubTable", None) is not None:
                subtables = [subtable.ExtSubTable]

            for current in subtables:
                for first, entries in (getattr(current, "ligatures", {}) or {}).items():
                    for ligature in entries:
                        ligatures[(first, tuple(ligature.Component))] = ligature.LigGlyph

    return ligatures


def resolve(cmap: dict[int, str], ligatures, name: str) -> str | None:
    glyphs = [cmap.get(ord(char)) for char in name]
    if None in glyphs:
        return None
    return ligatures.get((glyphs[0], tuple(glyphs[1:])))


def signature(font: TTFont, glyph_name: str):
    """اثر انگشت شکل گلیف — چون subsetter نام‌ها را به uniXXXX تغییر می‌دهد."""
    glyph = font["glyf"][glyph_name]
    coordinates, end_points, flags = glyph.getCoordinates(font["glyf"])
    return glyph.numberOfContours, tuple(coordinates), tuple(end_points), tuple(flags)


def main() -> int:
    if not FULL_FONT.exists():
        print(f"✖ فونت کامل پیدا نشد: {FULL_FONT}", file=sys.stderr)
        return 1

    names = read_manifest()
    if not names:
        print("✖ مانیفست خالی است؛ اول node scripts/check-icons.mjs --update", file=sys.stderr)
        return 1

    full = TTFont(FULL_FONT)
    cmap = full.getBestCmap()
    ligatures = ligature_map(full)
    order = set(full.getGlyphOrder())

    targets: dict[str, str] = {}
    shapes: dict[str, tuple] = {}
    fill_axis: dict[str, bool] = {}
    full_gvar = full["gvar"].variations if "gvar" in full else {}
    problems: list[str] = []
    keep: set[str] = {".notdef"}

    for name in names:
        target = resolve(cmap, ligatures, name)
        if target is None:
            problems.append(f"{name}: لیگاچر/GSUB پیدا نشد")
            continue
        if target not in order:
            problems.append(f"{name}: گلیف مقصد {target} در فونت نیست")
            continue
        targets[name] = target
        shapes[name] = signature(full, target)
        fill_axis[name] = any(
            "FILL" in variation.axes for variation in full_gvar.get(target, [])
        )
        keep.add(target)
        keep.update(cmap[ord(char)] for char in name)

    if problems:
        print("✖ مانیفست با فونت هم‌خوان نیست:", file=sys.stderr)
        for problem in problems:
            print(f"   - {problem}", file=sys.stderr)
        return 1

    options = subset.Options()
    options.flavor = "woff2"
    options.layout_features = ["*"]
    options.layout_scripts = ["*"]
    # بدون این، pyftsubset کل فونت را از طریق closure لیگاچرها نگه می‌دارد.
    options.layout_closure = False

    font = subset.load_font(str(FULL_FONT), options)
    subsetter = subset.Subsetter(options=options)
    subsetter.populate(glyphs=sorted(keep))
    subsetter.subset(font)
    subset.save_font(font, str(OUTPUT), options)
    font.close()
    full.close()

    # ---- بازبینی خروجی ----
    check = TTFont(OUTPUT)
    axes = tuple(axis.axisTag for axis in check["fvar"].axes) if "fvar" in check else ()
    missing_axes = [axis for axis in REQUIRED_AXES if axis not in axes]
    if missing_axes:
        print(f"✖ محورهای متغیر گم شدند: {missing_axes}", file=sys.stderr)
        return 1

    out_cmap = check.getBestCmap()
    out_ligatures = ligature_map(check)
    out_order = set(check.getGlyphOrder())
    gvar = check["gvar"].variations if "gvar" in check else {}

    for name, target in targets.items():
        resolved = resolve(out_cmap, out_ligatures, name)
        if resolved is None or resolved not in out_order:
            print(f"✖ {name}: پس از subset لیگاچر ندارد", file=sys.stderr)
            return 1
        if signature(check, resolved) != shapes[name]:
            print(f"✖ {name}: گلیف مقصد پس از subset با {target} یکسان نیست", file=sys.stderr)
            return 1
        has_fill = any("FILL" in variation.axes for variation in gvar.get(resolved, []))
        if fill_axis[name] and not has_fill:
            print(f"✖ {name}: دلتای محور FILL برای {resolved} از دست رفت", file=sys.stderr)
            return 1

    check.close()

    full_bytes = FULL_FONT.stat().st_size
    out_bytes = OUTPUT.stat().st_size
    ratio = out_bytes / full_bytes * 100
    print(f"✔ فونت subset ساخته شد: {OUTPUT.relative_to(ROOT)}")
    print(f"   آیکون‌ها: {len(targets)} | گلیف‌ها: {len(keep)} نگه‌داشته‌شده")
    print(f"   حجم: {full_bytes:,} → {out_bytes:,} بایت ({ratio:.1f}% فونت اصلی)")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
