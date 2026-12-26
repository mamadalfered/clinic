#!/usr/bin/env python
# -*- coding: utf-8 -*-
"""مقایسهٔ پیکسلی خروجی `npm run parity`.

دو عدد می‌دهد:
  ۱) diff — اختلاف کل (شامل نواحی‌ای که پروتوتایپ تصویر اینترنتی دارد و
     آفلاین خالی می‌ماند).
  ۲) layout — اختلاف بدون آن نواحی؛ یعنی خطای واقعی چیدمان/رنگ/فونت.

«ناحیهٔ تصویر» = پیکسلی که در پروتوتایپ تخت است (بیشینه-کمینهٔ کانال < ۶) و
در نسخهٔ React اختلاف دارد. این تعریف تجربی است، ولی برای تفکیک «عکس محلی»
از «خطای چیدمان» در عمل پایدار است.

اجرا:
    python scripts/prototype/parity-diff.py                 # ۱۴۴۰px
    python scripts/prototype/parity-diff.py --dir .preview/parity-390
    python scripts/prototype/parity-diff.py --filter "^/admin"
"""

import argparse
import glob
import os
import re
import statistics
import sys

try:
    from PIL import Image
except ImportError:  # pragma: no cover
    print("Pillow لازم است: python -m pip install pillow", file=sys.stderr)
    raise SystemExit(2)

THRESHOLD = 12
FLAT_SPREAD = 6


def diff_pair(app_path, proto_path):
    import numpy as np

    app = Image.open(app_path).convert("RGB")
    proto = Image.open(proto_path).convert("RGB")
    width = min(app.width, proto.width)
    height = min(app.height, proto.height)
    a = np.asarray(app.crop((0, 0, width, height)), dtype=np.int16)
    p = np.asarray(proto.crop((0, 0, width, height)), dtype=np.int16)

    delta = np.abs(a - p).max(axis=2)
    mask = delta > THRESHOLD
    total = float(mask.sum())
    spread = p.max(axis=2).astype(np.int16) - p.min(axis=2).astype(np.int16)
    image_area = mask & (spread < FLAT_SPREAD)
    pixels = float(width * height)
    return {
        "diff": 100.0 * total / pixels,
        "layout": 100.0 * (total - float(image_area.sum())) / pixels,
        "height": (app.height, proto.height),
    }


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--dir", default=".preview/parity")
    parser.add_argument("--filter", default=None)
    parser.add_argument(
        "--all",
        action="store_true",
        help="نمایش جدول کامل (یا صفحه‌های زیر آستانه با --below)",
    )
    parser.add_argument(
        "--below",
        type=float,
        default=None,
        help="فقط صفحه‌های با layout کمتر از این درصد را نشان بده",
    )
    args = parser.parse_args()

    pattern = re.compile(args.filter) if args.filter else None
    root = os.path.abspath(args.dir)
    rows = []
    for app_path in sorted(glob.glob(os.path.join(root, "app__*.png"))):
        name = os.path.basename(app_path)[len("app__"):]
        proto_path = os.path.join(root, "proto__" + name)
        if not os.path.exists(proto_path):
            continue
        route = "/" + name[:-4].replace("__", "/").strip("_")
        if pattern and not pattern.search(route):
            continue
        rows.append((route, diff_pair(app_path, proto_path)))

    if not rows:
        print("تصویری برای مقایسه پیدا نشد.")
        return 1

    rows.sort(key=lambda row: row[1]["layout"], reverse=True)
    if args.below is not None:
        rows = [row for row in rows if row[1]["layout"] < args.below]

    print(f"{'route':38s} {'layout':>7s} {'diff':>7s}  height")
    shown = rows if args.all or args.below is not None else rows[:15]
    for route, data in shown:
        print(
            f"{route:38s} {data['layout']:6.2f}% {data['diff']:6.2f}%  "
            f"{data['height'][0]}/{data['height'][1]}"
        )
    layouts = [data["layout"] for _, data in rows]
    diffs = [data["diff"] for _, data in rows]
    print(
        f"\npages={len(rows)}  layout median={statistics.median(layouts):.2f}% "
        f"mean={statistics.mean(layouts):.2f}%  |  diff median={statistics.median(diffs):.2f}%"
    )
    print(
        "layout<1%: "
        + str(sum(1 for value in layouts if value < 1.0))
        + "  layout<1.5%: "
        + str(sum(1 for value in layouts if value < 1.5))
    )
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
