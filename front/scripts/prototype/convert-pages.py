# -*- coding: utf-8 -*-
"""
تبدیل صفحات HTML پروتوتایپ (Knowledge/html) به کامپوننت‌های JSX پروژهٔ فرانت.

قواعد:
  - فقط محتوای <main> هر صفحه تبدیل می‌شود؛ هدر/سایدبار/نوبار در React
    به‌صورت پوسته (layout) پیاده شده‌اند.
  - <script> و <style> حذف می‌شوند.
  - hrefها از مسیر نسبی فایل به مسیر React Router نگاشت می‌شوند.
  - رنگ‌های خام inline style به توکن‌های CSS تبدیل می‌شوند.
  - مسیر تصاویر به /assets/img/... (پوشهٔ public) تغییر می‌کند.
"""
import io
import os
import posixpath
import re
import sys

from lxml import html as LH

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))))
BASE = os.path.join(ROOT, 'Knowledge', 'html')
OUT = os.path.join(ROOT, 'front', 'src')
FRONT = os.path.join(ROOT, 'front')

# ── نگاشت فایل ← مسیر React ────────────────────────────────────────────────
FILE_ROUTES = {
    "Asly.html": "/",
    "404.html": "/404",
    "about.html": "/about",
    "contact.html": "/contact",
    "terms.html": "/terms",
    "privacy.html": "/privacy",
    "faq.html": "/faq",
    "search.html": "/search",
    "notifications.html": "/notifications",
    "more.html": "/more",
    "vorod.html": "/login",
    "complete-profile.html": "/complete-profile",
    "khabarino.html": "/news",
    "education.html": "/education",
    "nameshgah.html": "/expo",
    "expo/vip.html": "/expo/vip",
    "mahsool.html": "/product/1",
    "sherkatha.html": "/companies",
    "sherkat.html": "/company/1",
    "damdariha.html": "/livestocks",
    "damdar.html": "/livestock/1",
    "khadamtdahndegan.html": "/services",
    "services/detail.html": "/service/1",
    "services/vet.html": "/services/vet",
    "services/consultant.html": "/services/consultant",
    "karjooyan.html": "/jobs",
    "jobs/detail.html": "/job-seeker/1",
    "jobs/list.html": "/jobs/list",
    "jobs/apply.html": "/jobs/apply",
    "jobs/my.html": "/jobs/my",
    "agahiha.html": "/ads",
    "agahi.html": "/ads/1",
    "ads/new.html": "/ads/new",
    "ads/my.html": "/ads/my",
    "ads-request.html": "/ads-request",
    "booth.html": "/booth",
    "plans.html": "/plans",
    "checkout.html": "/checkout",
    "order.html": "/order",
    "checklist/index.html": "/checklist",
    "checklist/run.html": "/checklist/run",
    "checklist/result.html": "/checklist/result",
    "chat/index.html": "/chat",
    "chat/room.html": "/chat/1",
    "profile/index.html": "/profile",
    "profile/status.html": "/profile/status",
    "profile/orders.html": "/profile/orders",
    "profile/messages.html": "/profile/messages",
    "profile/checklists.html": "/profile/checklists",
    "profile/favorites.html": "/profile/favorites",
    "profile/settings.html": "/profile/settings",
    "profile/resume.html": "/profile/resume",
    "news/article.html": "/news/article",
    "news/vip.html": "/news/vip",
    "news/cafe.html": "/news/cafe",
    "news/news.html": "/news/news",
    "news/education.html": "/news/education",
    "news/continue.html": "/news/continue",
    "superadmin.html": "/admin",
    "index.html": "/splash",
}

# ── نام‌های نسخهٔ جدید پروتوتایپ (v1.0) ──────────────────────────────────────
# نسخهٔ جدید نام فایل‌های صفحه را به انگلیسی یکدست کرد؛ نگاشت‌های بالا برای
# پروتوتایپ قدیمی می‌مانند تا هر دو نسخه قابل تبدیل باشند.
FILE_ROUTES.update(
    {
        "home.html": "/",
        "companies.html": "/companies",
        "livestock-farms.html": "/livestocks",
        "livestock-profile.html": "/livestock/1",
        "service-providers.html": "/services",
        "job-seekers.html": "/jobs",
        "exhibition.html": "/expo",
        "ads.html": "/ads",
        "ad.html": "/ads/1",
        "ads/new.html": "/ads/new",
        "ads/my.html": "/ads/my",
        "news-hub.html": "/news",
        "product.html": "/product/1",
        "company-profile.html": "/company/1",
    }
)

for panel in ("company", "farm", "sv", "vet", "consultant", "seller", "jobseeker"):
    root = os.path.join(BASE, panel)
    if not os.path.isdir(root):
        continue
    for dirpath, _dirs, files in os.walk(root):
        for fn in files:
            if not fn.endswith(".html"):
                continue
            full = os.path.join(dirpath, fn)
            rel = os.path.relpath(full, BASE).replace("\\", "/")
            route = "/" + rel[: -len(".html")]
            FILE_ROUTES[rel] = route

for fn in os.listdir(os.path.join(BASE, "admin")):
    if fn.endswith(".html"):
        FILE_ROUTES["admin/" + fn] = "/admin/" + fn[: -len(".html")]

# ── نگاشت پیشوند مسیرهای اسلگ‌دار ──────────────────────────────────────────
PREFIX_ROUTES = [
    ("/admin/", None),
    ("/ads/new", "/ads/new"),
    ("/ads/my", "/ads/my"),
    ("/ads/", "/ads/1"),
    ("/company/", "/company/1"),
    ("/livestock/", "/livestock/1"),
    ("/jobs/list", "/jobs/list"),
    ("/jobs/my", "/jobs/my"),
    ("/jobs/apply", "/jobs/apply"),
    ("/jobs/", "/job-seeker/1"),
    ("/job-seeker/", "/job-seeker/1"),
    ("/services/vet", "/services/vet"),
    ("/services/consultant", "/services/consultant"),
    ("/services/", "/service/1"),
    ("/service/", "/service/1"),
    ("/news/", "/news/article"),
    ("/expo/", "/expo/vip"),
    ("/chat/room", "/chat/1"),
    ("/chat/", "/chat/1"),
    ("/product/", "/product/1"),
    ("/profile/", None),
]

COLOR_MAP = {
    "#172e23": "var(--primary)",
    "#2d4438": "var(--primary-container)",
    "#354c3f": "var(--primary-light)",
    "#755a24": "var(--secondary)",
    "#fed896": "var(--secondary-container)",
    "#ba1a1a": "var(--danger)",
    "#ed6c02": "var(--warning)",
    "#2e7d32": "var(--success)",
    "#0288d1": "var(--info)",
    "#f9f9f6": "var(--surface)",
    "#ffffff": "var(--surface-container-lowest)",
    "#fff": "var(--surface-container-lowest)",
    "#eeeeeb": "var(--surface-container)",
    "#e2e3e0": "var(--surface-container-highest)",
    "#c2c8c2": "var(--outline-variant)",
    "#727974": "var(--outline)",
    "#1a1c1b": "var(--on-surface)",
    "#424844": "var(--on-surface-variant)",
    "#d4af37": "var(--vip-gold)",
    "#000": "var(--inverse-surface)",
    "#000000": "var(--inverse-surface)",
}

ATTR_MAP = {
    "class": "className",
    "for": "htmlFor",
    "tabindex": "tabIndex",
    "colspan": "colSpan",
    "rowspan": "rowSpan",
    "readonly": "readOnly",
    "maxlength": "maxLength",
    "minlength": "minLength",
    "autocomplete": "autoComplete",
    "autofocus": "autoFocus",
    "contenteditable": "contentEditable",
    "novalidate": "noValidate",
    "srcset": "srcSet",
    "allowfullscreen": "allowFullScreen",
    "frameborder": "frameBorder",
    "accesskey": "accessKey",
    "cellpadding": "cellPadding",
    "cellspacing": "cellSpacing",
    "crossorigin": "crossOrigin",
    "datetime": "dateTime",
    "enctype": "encType",
    "formaction": "formAction",
    "formenctype": "formEncType",
    "formmethod": "formMethod",
    "formnovalidate": "formNoValidate",
    "formtarget": "formTarget",
    "hreflang": "hrefLang",
    "http-equiv": "httpEquiv",
    "inputmode": "inputMode",
    "max": "max",
    "min": "min",
    "minlength": "minLength",
    "playsinline": "playsInline",
    "referrerpolicy": "referrerPolicy",
    "spellcheck": "spellCheck",
    "srcdoc": "srcDoc",
    "usemap": "useMap",
}

EVENT_ATTRS = re.compile(r"^on[a-z]+$")

VOID_TAGS = {
    "area", "base", "br", "col", "embed", "hr", "img", "input", "link",
    "meta", "param", "source", "track", "wbr",
}

BOOLEAN_ATTRS = {
    "disabled", "readonly", "required", "checked", "selected", "multiple",
    "autofocus", "novalidate", "hidden", "allowfullscreen", "playsinline",
    "loop", "muted", "controls", "autoplay", "open", "default", "reversed",
    "formnovalidate", "itemscope",
}

SVG_ATTR_MAP = {
    "class": "className",
    "clip-path": "clipPath",
    "clip-rule": "clipRule",
    "fill-rule": "fillRule",
    "stroke-width": "strokeWidth",
    "stroke-linecap": "strokeLinecap",
    "stroke-linejoin": "strokeLinejoin",
    "stroke-dasharray": "strokeDasharray",
    "stroke-dashoffset": "strokeDashoffset",
    "stroke-miterlimit": "strokeMiterlimit",
    "stop-color": "stopColor",
    "stop-opacity": "stopOpacity",
    "text-anchor": "textAnchor",
    "font-family": "fontFamily",
    "font-size": "fontSize",
    "font-weight": "fontWeight",
    "letter-spacing": "letterSpacing",
    "dominant-baseline": "dominantBaseline",
    "vector-effect": "vectorEffect",
    "fill-opacity": "fillOpacity",
    "stroke-opacity": "strokeOpacity",
    "xmlns:xlink": "xmlnsXlink",
    "xlink:href": "xlinkHref",
    "preserveaspectratio": "preserveAspectRatio",
    "viewbox": "viewBox",
}


def esc_text(text):
    """متن HTML را به متن امن JSX تبدیل می‌کند."""
    if not text:
        return ""
    text = text.replace("{", "{\"{\"}").replace("}", "{\"}\"}")
    text = text.replace("<", "{\"<\"}")
    text = text.replace(">", "{\">\"}")
    return text


def esc_attr(value):
    return value.replace("\\", "\\\\").replace('"', "&quot;")


def camel(prop):
    if prop.startswith("-ms-"):
        return "ms" + prop[4:].title().replace("-", "")
    if prop.startswith("-"):
        return "Webkit" + prop[1:].title().replace("-", "")
    parts = prop.split("-")
    return parts[0] + "".join(p.title() for p in parts[1:])


# در پروتوتایپ (Tailwind v3) واریانت واکنش‌گرا مثل `md:text-body-lg` بر
# `leading-*` بدون پیشوند اولویت دارد؛ در v4 برعکس است. برای همان ارتفاع خط،
# لیدینگ معادل واکنش‌گرا اضافه می‌شود.
LEADING_FIXUPS = {
    "md:text-body-lg": ("1.65", "md:leading-[1.65]"),
}


def fix_leading(classes):
    extra = []
    for marker, (_, utility) in LEADING_FIXUPS.items():
        if marker in classes and "leading-loose" in classes and utility not in classes:
            extra.append(utility)
    return classes + ((" " + " ".join(extra)) if extra else "")


# در پروتوتایپ (Tailwind v3) واریانت واکنش‌گرای `md:text-*` بعد از کلاس وزن
# (`font-bold`) در CSS می‌آید و وزن توکن را برمی‌گرداند؛ در v4 کلاس وزن برنده
# می‌شود. برای همان وزن مرجع، وزن معادل واکنش‌گرا اضافه می‌شود.
TEXT_WEIGHTS = {
    "display-lg": "bold",
    "headline-lg": "semibold",
    "headline-lg-mobile": "semibold",
    "headline-md": "semibold",
    "headline-sm": "semibold",
    "title-md": "medium",
    "body-lg": "normal",
    "body-md": "normal",
    "body-sm": "normal",
    "label-md": "medium",
    "label-sm": "medium",
}
WEIGHT_CLASSES = (
    "font-thin", "font-extralight", "font-light", "font-normal", "font-medium",
    "font-semibold", "font-bold", "font-extrabold", "font-black",
)
RESPONSIVE_TOKEN_RE = re.compile(
    r"(?:^|:)(sm|md|lg|xl|2xl):text-("
    + "|".join(re.escape(token) for token in TEXT_WEIGHTS)
    + r")$"
)


def fix_weight(classes):
    """وزن واکنش‌گرا را با پروتوتایپ هم‌راستا می‌کند (کلاس وزن بدون پیشوند می‌ماند)."""
    parts = classes.split()
    if not any(part in WEIGHT_CLASSES for part in parts):
        return classes
    extra = []
    for part in parts:
        match = RESPONSIVE_TOKEN_RE.search(part)
        if not match:
            continue
        breakpoint, token = match.group(1), match.group(2)
        utility = f"{breakpoint}:font-{TEXT_WEIGHTS[token]}"
        if utility not in parts and utility not in extra:
            extra.append(utility)
    return classes + ((" " + " ".join(extra)) if extra else "")


def norm_px(value):
    return re.sub(r"^0px$", "0", value)


def convert_style(raw):
    """inline style → شیء style در JSX."""
    decls = re.split(r";(?![^()]*\))", raw)
    pairs = []
    for decl in decls:
        if ":" not in decl:
            continue
        prop, value = decl.split(":", 1)
        prop = prop.strip()
        value = value.strip()
        if not prop or not value:
            continue

        # رنگ‌های خام → توکن
        def sub_color(m):
            token = COLOR_MAP.get(m.group(0).lower())
            return token or m.group(0)

        value = re.sub(
            r"(#[0-9a-fA-F]{3,8})|rgba?\([^)]*\)",
            lambda m: (
                sub_color(m)
                if m.group(0).startswith("#")
                else convert_rgba(m.group(0))
            ),
            value,
        )
        value = re.sub(r"(\d+\.\d{4,})", lambda m: f"{float(m.group(1)):.3f}", value)
        value = norm_px(value)
        # مسیرهای نسبی داخل url(...) باید مطلق شوند، وگرنه در مسیرهای تودرتو
        # مرورگر آن‌ها را نسبت به آدرس صفحه درخواست می‌کند و تصویر نمی‌آید.
        # عکس‌های اینترنتی هم به نسخهٔ محلی نگاشت می‌شوند (کارکرد آفلاین).
        value = re.sub(
            r"url\((['\"]?)((?!data:)[^)'\"]+)\1\)",
            lambda m: "url('%s')" % convert_src(m.group(2)),
            value,
        )
        pairs.append(f"{camel(prop)}: \"{esc_attr(value)}\"")
    return "{ " + ", ".join(pairs) + " }"


def convert_rgba(raw):
    m = re.match(r"rgba?\(\s*(\d+)\s*,\s*(\d+)\s*,\s*(\d+)\s*(?:,\s*([\d.]+)\s*)?\)", raw)
    if not m:
        return raw
    r, g, b = int(m.group(1)), int(m.group(2)), int(m.group(3))
    a = m.group(4)
    token = None
    if (r, g, b) == (23, 46, 35):
        token = "var(--primary)"
    elif (r, g, b) == (45, 68, 56):
        token = "var(--primary-container)"
    elif (r, g, b) == (186, 26, 26):
        token = "var(--danger)"
    elif (r, g, b) == (0, 0, 0):
        return f"rgba(0, 0, 0, {a})" if a else "rgb(0, 0, 0)"
    elif (r, g, b) == (255, 255, 255):
        return f"rgba(255, 255, 255, {a})" if a else "rgb(255, 255, 255)"
    if token:
        if a is None:
            return token
        pct = round(float(a) * 100, 1)
        return f"color-mix(in srgb, {token} {pct}%, transparent)"
    return f"rgba({r}, {g}, {b}, {a})" if a else f"rgb({r}, {g}, {b})"


LOCAL_IMAGES = []


def local_image_for(url):
    """عکس‌های Unsplash پروتوتایپ → نسخهٔ محلی با همان شناسهٔ عکس.

    پروژه باید آفلاین کار کند؛ برای هر `photo-<id>` یک فایل محلی در
    `front/public/assets/img` هست. اگر نبود، آدرس اصلی حفظ می‌شود.
    """
    match = re.search(r"/photo-([0-9a-z-]+)\?", url) or re.search(r"/photo-([0-9a-z-]+)$", url)
    if not match:
        return None
    if not LOCAL_IMAGES:
        folder = os.path.join(FRONT, "public/assets/img")
        if os.path.isdir(folder):
            LOCAL_IMAGES.extend(sorted(os.listdir(folder)))
    prefix = "photo-" + match.group(1) + "_"
    for name in LOCAL_IMAGES:
        if name.startswith(prefix):
            return "/assets/img/" + name
    return None


def convert_src(value):
    """مسیر تصویر/ویدئوی نسبی → /assets/..."""
    if value.startswith(("http:", "https:")):
        return local_image_for(value) or value
    if "assets/" in value and not value.startswith("data:"):
        idx = value.find("assets/")
        return "/" + value[idx:]
    return value


def resolve_href(href, src_dir):
    if not href:
        return href
    if re.match(r"^(#|mailto:|tel:|https?:|data:|javascript:)", href):
        return href

    # جداکردن query/hash
    m = re.match(r"^([^?#]*)([?#].*)?$", href)
    path = m.group(1) or ""
    suffix = m.group(2) or ""

    if not path:
        return href

    if path.startswith("/"):
        target = path.lstrip("/")
    else:
        target = posixpath.normpath(posixpath.join(src_dir, path))

    target = target.replace("\\", "/")

    if target in FILE_ROUTES:
        return FILE_ROUTES[target] + suffix

    route = "/" + target
    for prefix, dest in PREFIX_ROUTES:
        if route.startswith(prefix):
            if dest:
                return dest + suffix
            if route in FILE_ROUTES:
                return FILE_ROUTES[route] + suffix
            return route + suffix

    if route in FILE_ROUTES:
        return FILE_ROUTES[route] + suffix

    return "/" + target if target else href


class Converter:
    def __init__(self, src_dir):
        self.src_dir = src_dir
        self.used_link = False

    def attrs(self, el, is_svg=False, is_link=False, extra=""):
        out = []
        tag = el.tag.lower() if isinstance(el.tag, str) else ""
        for name, value in el.attrib.items():
            lower = name.lower()
            if EVENT_ATTRS.match(lower) or lower in ("style",):
                continue
            # فیلدهای فرم ثابت: `value`/`checked` بدون onChange در React
            # فقط‌خواندنی می‌شوند و هشدار می‌دهند؛ نسخهٔ `default*` همان مقدار
            # اولیهٔ HTML را می‌سازد و فیلد قابل ویرایش می‌ماند.
            if lower == "checked" and tag == "input":
                out.append('defaultChecked')
                continue
            if lower == "value" and tag in ("input", "textarea", "select"):
                out.append(f'defaultValue="{esc_attr(value)}"')
                continue
            if lower == "selected" and tag == "option":
                continue
            if lower in ("class",) and is_svg:
                out.append(f'className="{esc_attr(value)}"')
                continue
            if lower == "class":
                out.append(f'className="{esc_attr(fix_weight(fix_leading(value)))}"')
                continue
            if lower == "style":
                continue
            if lower == "href":
                attr = "to" if is_link else "href"
                out.append(f'{attr}="{esc_attr(resolve_href(value, self.src_dir))}"')
                continue
            if lower in ("src", "poster", "data-img", "data-poster", "data-src"):
                attr = lower if lower.startswith("data-") else lower
                out.append(f'{attr}="{esc_attr(convert_src(value))}"')
                continue
            if lower == "srcset":
                out.append(f'srcSet="{esc_attr(convert_src(value))}"')
                continue
            if lower in ("action",):
                out.append(f'action="{esc_attr(value)}"')
                continue
            if is_svg:
                attr_name = SVG_ATTR_MAP.get(lower, camel(lower))
            else:
                attr_name = ATTR_MAP.get(lower)
                if attr_name is None:
                    attr_name = lower if ("-" in lower or ":" in lower) else camel(lower)
            if value == "":
                out.append(f'{attr_name}=""' if lower not in BOOLEAN_ATTRS else attr_name)
            elif lower in BOOLEAN_ATTRS:
                out.append(attr_name)
            else:
                out.append(f'{attr_name}="{esc_attr(value)}"')
        return (" " + " ".join(out)) if out else ""

    def style_attr(self, el):
        raw = el.get("style")
        if not raw:
            return ""
        return f" style={{{convert_style(raw)}}}"

    def render(self, el, is_svg=False, depth=0):
        tag = el.tag
        if not isinstance(tag, str):
            # comment / processing instruction
            return ""
        tag = tag.lower()

        if tag in ("script", "style", "link", "meta", "title"):
            return ""

        is_link = False
        if tag == "a":
            raw_href = el.get("href") or ""
            resolved = resolve_href(raw_href, self.src_dir)
            if raw_href and resolved.startswith("/"):
                tagn = "Link"
                is_link = True
                self.used_link = True
            else:
                tagn = "a"
        else:
            tagn = tag

        if tag == "img":
            return f"<img{self.attrs(el)} />"
        if tag in VOID_TAGS:
            return f"<{tag}{self.attrs(el)} />"

        is_svg_here = is_svg or tag == "svg"
        inner = esc_text(el.text or "")
        for child in el:
            inner += self.render(child, is_svg_here, depth + 1)
            inner += esc_text(child.tail or "")

        extra = ""
        if tag == "select":
            # مرورگر گزینهٔ `selected` را انتخاب می‌کرد؛ در React باید
            # `defaultValue` روی خود select بیاید.
            selected = el.xpath(".//option[@selected]")
            if selected:
                option = selected[0]
                chosen = option.get("value") or (option.text or "").strip()
                extra = f' defaultValue="{esc_attr(chosen)}"'
        elif tag == "textarea":
            text = (el.text or "").strip()
            if text:
                extra = f' defaultValue="{esc_attr(text)}"'
                inner = ""

        attrs = self.attrs(el, is_svg_here, is_link) + extra
        style = self.style_attr(el)

        if not inner.strip() and tag not in ("a", "button", "span", "div", "label", "p", "textarea"):
            return f"<{tagn}{attrs}{style} />"

        return f"<{tagn}{attrs}{style}>{inner}</{tagn}>"


def find_main(doc):
    mains = doc.xpath("//main")
    if not mains:
        return None
    return mains[0]


SHELL_TAGS = {
    "header", "aside", "nav", "footer", "script", "style", "template",
    "link", "meta", "noscript",
}


def stray_sections(doc, main):
    """بخش‌هایی که پروتوتایپ بیرون از `<main>` گذاشته (مثل پنل استوری admin/news).

    مولد پروتوتایپ بعضی محتواها را بعد از پوسته (خواهر `<main>`) تزریق کرده؛
    این‌ها هم بخشی از صفحه‌اند و باید داخل صفحهٔ React بیایند.
    """
    body = doc.body if doc.body is not None else doc
    result = []
    for child in body:
        if not isinstance(child.tag, str) or child.tag in SHELL_TAGS:
            continue
        # دیالوگ‌های پنهان (مودال/اورلی) در این فاز لازم نیستند؛ اگر داخل صفحه
        # هم آمده باشند، افزودن دوباره‌شان DOM را تکراری می‌کند.
        classes = (child.get("class") or "").split()
        if "hidden" in classes:
            continue
        if child is main or main in list(child.iter()):
            continue
        if main in child.iterancestors():
            continue
        result.append(child)
    return result


def convert_children(nodes, conv):
    """هر گره را با تگ خودش رندر می‌کند (نه فقط فرزندانش)."""
    out = ""
    for node in nodes:
        if not isinstance(node.tag, str):
            continue
        out += conv.render(node)
        out += esc_text(node.tail or "")
    return out


def convert_file(rel_path):
    full = os.path.join(BASE, rel_path)
    src = io.open(full, encoding="utf-8").read()
    doc = LH.document_fromstring(src)
    main = find_main(doc)
    if main is None:
        raise RuntimeError("no <main> in " + rel_path)

    src_dir = posixpath.dirname(rel_path)
    conv = Converter(src_dir)

    # حذف اسکریپت/استایل داخل main
    for bad in main.xpath(".//script | .//style"):
        bad.getparent().remove(bad)

    inner = convert_children(list(main), conv)

    for stray in stray_sections(doc, main):
        inner += "\n" + conv.render(stray) + esc_text(stray.tail or "")

    # ساده‌سازی فاصله‌ها (بدون تغییر متن)
    inner = re.sub(r"[ \t]+\n", "\n", inner)
    inner = re.sub(r"\n{3,}", "\n\n", inner)
    return inner


def jsx_string(value):
    return value.replace("\\", "\\\\").replace('"', '\\"').replace("\n", "\\n")


def write_page(out_rel, component_name, rel_html, title, extra_header=""):
    src_dir = posixpath.dirname(rel_html)
    conv = Converter(src_dir)
    doc = LH.document_fromstring(io.open(os.path.join(BASE, rel_html), encoding="utf-8").read())
    main = find_main(doc)
    if main is None:
        raise RuntimeError("no <main> in " + rel_html)
    for bad in main.xpath(".//script | .//style"):
        bad.getparent().remove(bad)
    inner = convert_children(list(main), conv)
    for stray in stray_sections(doc, main):
        inner += "\n" + conv.render(stray) + esc_text(stray.tail or "")
    inner = re.sub(r"[ \t]+\n", "\n", inner)
    inner = re.sub(r"\n{3,}", "\n\n", inner)

    route = FILE_ROUTES.get(rel_html, "")
    out_path = os.path.join(OUT, out_rel)
    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    imports = "import { Link } from 'react-router-dom';\n\n" if conv.used_link else ""
    body = f"""/* صفحهٔ «{title}» — برگردان پروتوتایپ HTML ({rel_html})، مسیر: {route}
   ظاهر عیناً حفظ شده؛ منطق تعاملی در گام بعد به کامپوننت‌های React منتقل می‌شود. */
{imports}const {component_name} = () => (
  <>
{inner}
  </>
);

export default {component_name};
"""
    io.open(out_path, "w", encoding="utf-8", newline="\n").write(body)
    return out_path, len(inner)


PAGES = [
    # (پوشه/فایل خروجی، نام کامپوننت، فایل HTML، عنوان)
    # ── سایت عمومی ──
    ("features/site/pages/HomePage.jsx", "HomePage", "Asly.html", "خانه"),
    ("features/site/pages/MorePage.jsx", "MorePage", "more.html", "خدمات"),
    ("features/site/pages/SearchPage.jsx", "SearchPage", "search.html", "جستجو"),
    ("features/site/pages/NotificationsPage.jsx", "NotificationsPage", "notifications.html", "اعلان‌ها"),
    ("features/site/pages/AboutPage.jsx", "AboutPage", "about.html", "درباره ما"),
    ("features/site/pages/ContactPage.jsx", "ContactPage", "contact.html", "تماس با ما"),
    ("features/site/pages/TermsPage.jsx", "TermsPage", "terms.html", "قوانین و مقررات"),
    ("features/site/pages/PrivacyPage.jsx", "PrivacyPage", "privacy.html", "حریم خصوصی"),
    ("features/site/pages/FaqPage.jsx", "FaqPage", "faq.html", "سوالات متداول"),
    ("features/site/pages/NotFoundPage.jsx", "NotFoundPage", "404.html", "صفحه پیدا نشد"),

    # ── خبرینو/آموزش ──
    ("features/news/pages/NewsHubPage.jsx", "NewsHubPage", "khabarino.html", "خبرینو"),
    ("features/news/pages/NewsArticlePage.jsx", "NewsArticlePage", "news/article.html", "مقاله"),
    ("features/news/pages/NewsVipPage.jsx", "NewsVipPage", "news/vip.html", "خبرینو ویژه"),
    ("features/news/pages/NewsCafePage.jsx", "NewsCafePage", "news/cafe.html", "کافه خبر"),
    ("features/news/pages/NewsNewsPage.jsx", "NewsNewsPage", "news/news.html", "اخبار"),
    ("features/news/pages/NewsEducationPage.jsx", "NewsEducationPage", "news/education.html", "خبرینو آموزشی"),
    ("features/news/pages/NewsContinuePage.jsx", "NewsContinuePage", "news/continue.html", "ادامهٔ تماشا"),
    ("features/news/pages/EducationPage.jsx", "EducationPage", "education.html", "آموزش"),

    # ── دایرکتوری‌ها/نمایشگاه/محصول ──
    ("features/catalog/pages/CompaniesPage.jsx", "CompaniesPage", "sherkatha.html", "شرکت‌ها"),
    ("features/catalog/pages/CompanyProfilePage.jsx", "CompanyProfilePage", "sherkat.html", "پروفایل شرکت"),
    ("features/catalog/pages/LivestocksPage.jsx", "LivestocksPage", "damdariha.html", "دامداری‌ها"),
    ("features/catalog/pages/LivestockProfilePage.jsx", "LivestockProfilePage", "damdar.html", "پروفایل دامداری"),
    ("features/catalog/pages/ExpoPage.jsx", "ExpoPage", "nameshgah.html", "نمایشگاه"),
    ("features/catalog/pages/ExpoVipPage.jsx", "ExpoVipPage", "expo/vip.html", "نمایشگاه ویژه"),
    ("features/catalog/pages/ProductPage.jsx", "ProductPage", "mahsool.html", "جزئیات محصول"),

    # ── خدمات ──
    ("features/services/pages/ServicesPage.jsx", "ServicesPage", "khadamtdahndegan.html", "خدمات‌دهندگان"),
    ("features/services/pages/ServiceDetailPage.jsx", "ServiceDetailPage", "services/detail.html", "جزئیات خدمت"),
    ("features/services/pages/VetProfilePage.jsx", "VetProfilePage", "services/vet.html", "پروفایل دامپزشک"),
    ("features/services/pages/ConsultantProfilePage.jsx", "ConsultantProfilePage", "services/consultant.html", "پروفایل مشاور"),

    # ── کار و کارجو ──
    ("features/jobs/pages/JobsPage.jsx", "JobsPage", "karjooyan.html", "کارجویان"),
    ("features/jobs/pages/JobSeekerProfilePage.jsx", "JobSeekerProfilePage", "jobs/detail.html", "پروفایل کارجو"),
    ("features/jobs/pages/JobsListPage.jsx", "JobsListPage", "jobs/list.html", "جستجوی شغل"),
    ("features/jobs/pages/JobApplyPage.jsx", "JobApplyPage", "jobs/apply.html", "درخواست شغل"),
    ("features/jobs/pages/JobsMyPage.jsx", "JobsMyPage", "jobs/my.html", "درخواست‌های من"),

    # ── آگهی‌ها ──
    ("features/ads/pages/AdsPage.jsx", "AdsPage", "agahiha.html", "آگهی‌ها"),
    ("features/ads/pages/AdDetailPage.jsx", "AdDetailPage", "agahi.html", "جزئیات آگهی"),
    ("features/ads/pages/AdNewPage.jsx", "AdNewPage", "ads/new.html", "ثبت آگهی"),
    ("features/ads/pages/AdsMyPage.jsx", "AdsMyPage", "ads/my.html", "آگهی‌های من"),
    ("features/ads/pages/AdsRequestPage.jsx", "AdsRequestPage", "ads-request.html", "درخواست تبلیغات"),

    # ── چک‌لیست/چت ──
    ("features/checklist/pages/ChecklistPage.jsx", "ChecklistPage", "checklist/index.html", "چک‌لیست"),
    ("features/checklist/pages/ChecklistRunPage.jsx", "ChecklistRunPage", "checklist/run.html", "اجرای چک‌لیست"),
    ("features/checklist/pages/ChecklistResultPage.jsx", "ChecklistResultPage", "checklist/result.html", "نتیجهٔ چک‌لیست"),
    ("features/chat/pages/ChatListPage.jsx", "ChatListPage", "chat/index.html", "چت"),
    ("features/chat/pages/ChatRoomPage.jsx", "ChatRoomPage", "chat/room.html", "اتاق گفتگو"),

    # ── مالی/پلن ──
    ("features/billing/pages/PlansPage.jsx", "PlansPage", "plans.html", "پلن‌ها"),
    ("features/billing/pages/CheckoutPage.jsx", "CheckoutPage", "checkout.html", "پرداخت"),
    ("features/billing/pages/OrderPage.jsx", "OrderPage", "order.html", "سفارش"),
    ("features/billing/pages/BoothPage.jsx", "BoothPage", "booth.html", "غرفه نمایشگاه"),

    # ── ورود/تکمیل پروفایل ──
    ("features/auth/pages/LoginPage.jsx", "LoginPage", "vorod.html", "ورود"),
    ("features/auth/pages/CompleteProfilePage.jsx", "CompleteProfilePage", "complete-profile.html", "تکمیل پروفایل"),

    # ── پروفایل کاربر ──
    ("features/profile/pages/ProfilePage.jsx", "ProfilePage", "profile/index.html", "پروفایل"),
    ("features/profile/pages/ProfileStatusPage.jsx", "ProfileStatusPage", "profile/status.html", "وضعیت حساب"),
    ("features/profile/pages/ProfileOrdersPage.jsx", "ProfileOrdersPage", "profile/orders.html", "سفارش‌های من"),
    ("features/profile/pages/ProfileMessagesPage.jsx", "ProfileMessagesPage", "profile/messages.html", "پیام‌ها"),
    ("features/profile/pages/ProfileChecklistsPage.jsx", "ProfileChecklistsPage", "profile/checklists.html", "چک‌لیست‌های من"),
    ("features/profile/pages/ProfileFavoritesPage.jsx", "ProfileFavoritesPage", "profile/favorites.html", "علاقه‌مندی‌ها"),
    ("features/profile/pages/ProfileSettingsPage.jsx", "ProfileSettingsPage", "profile/settings.html", "تنظیمات"),
    ("features/profile/pages/ProfileResumePage.jsx", "ProfileResumePage", "profile/resume.html", "رزومه"),

    # ── پنل شرکت ──
    ("features/company/pages/CompanyDashboardPage.jsx", "CompanyDashboardPage", "company/dashboard.html", "داشبورد شرکت"),
    ("features/company/pages/CompanyProductsPage.jsx", "CompanyProductsPage", "company/products.html", "محصولات شرکت"),
    ("features/company/pages/CompanyProductNewPage.jsx", "CompanyProductNewPage", "company/products/new.html", "محصول جدید"),
    ("features/company/pages/CompanyChecklistsPage.jsx", "CompanyChecklistsPage", "company/checklists.html", "چک‌لیست‌های شرکت"),
    ("features/company/pages/CompanyRequestsPage.jsx", "CompanyRequestsPage", "company/requests.html", "درخواست‌های شرکت"),
    ("features/company/pages/CompanyQuotesPage.jsx", "CompanyQuotesPage", "company/quotes.html", "استعلام قیمت"),
    ("features/company/pages/CompanyCommentsPage.jsx", "CompanyCommentsPage", "company/comments.html", "کامنت‌های شرکت"),
    ("features/company/pages/CompanyUsersPage.jsx", "CompanyUsersPage", "company/users.html", "کاربران شرکت"),

    # ── پنل دامدار ──
    ("features/farm/pages/FarmDashboardPage.jsx", "FarmDashboardPage", "farm/dashboard.html", "داشبورد دامداری"),
    ("features/farm/pages/FarmFarmsPage.jsx", "FarmFarmsPage", "farm/farms.html", "فارم‌ها"),
    ("features/farm/pages/FarmUsersPage.jsx", "FarmUsersPage", "farm/users.html", "اعضای دامداری"),
    ("features/farm/pages/FarmReportsPage.jsx", "FarmReportsPage", "farm/reports.html", "گزارش‌ها"),
    ("features/farm/pages/FarmVetRequestPage.jsx", "FarmVetRequestPage", "farm/vet-request.html", "درخواست دامپزشک"),
    ("features/farm/pages/FarmAdsNewPage.jsx", "FarmAdsNewPage", "farm/ads-new.html", "ساخت آگهی"),

    # ── پنل خدمات‌دهنده ──
    ("features/sv/pages/SvDashboardPage.jsx", "SvDashboardPage", "sv/dashboard.html", "داشبورد خدمات"),
    ("features/sv/pages/SvRequestsPage.jsx", "SvRequestsPage", "sv/requests.html", "درخواست‌های خدمات"),
    ("features/sv/pages/SvProfilePage.jsx", "SvProfilePage", "sv/profile.html", "پروفایل خدمات"),
    ("features/sv/pages/SvRatingsPage.jsx", "SvRatingsPage", "sv/ratings.html", "امتیازات خدمات"),

    # ── پنل دامپزشک ──
    ("features/vet/pages/VetDashboardPage.jsx", "VetDashboardPage", "vet/dashboard.html", "داشبورد دامپزشک"),
    ("features/vet/pages/VetRequestsPage.jsx", "VetRequestsPage", "vet/requests.html", "درخواست‌های دامپزشک"),
    ("features/vet/pages/VetAppointmentsPage.jsx", "VetAppointmentsPage", "vet/appointments.html", "نوبت‌های دامپزشک"),
    ("features/vet/pages/VetProfilePage.jsx", "VetProfilePage", "vet/profile.html", "پروفایل دامپزشک (پنل)"),
    ("features/vet/pages/VetRatingsPage.jsx", "VetRatingsPage", "vet/ratings.html", "امتیازات دامپزشک"),

    # ── پنل مشاور ──
    ("features/consultant/pages/ConsultantDashboardPage.jsx", "ConsultantDashboardPage", "consultant/dashboard.html", "داشبورد مشاور"),
    ("features/consultant/pages/ConsultantRequestsPage.jsx", "ConsultantRequestsPage", "consultant/requests.html", "درخواست‌های مشاوره"),
    ("features/consultant/pages/ConsultantAppointmentsPage.jsx", "ConsultantAppointmentsPage", "consultant/appointments.html", "جلسات مشاوره"),
    ("features/consultant/pages/ConsultantProfilePage.jsx", "ConsultantProfilePage", "consultant/profile.html", "پروفایل مشاور (پنل)"),
    ("features/consultant/pages/ConsultantRatingsPage.jsx", "ConsultantRatingsPage", "consultant/ratings.html", "امتیازات مشاور"),

    # ── پنل فروشنده ──
    ("features/seller/pages/SellerDashboardPage.jsx", "SellerDashboardPage", "seller/dashboard.html", "داشبورد فروشنده"),
    ("features/seller/pages/SellerProductsPage.jsx", "SellerProductsPage", "seller/products.html", "محصولات فروشنده"),
    ("features/seller/pages/SellerProductNewPage.jsx", "SellerProductNewPage", "seller/products/new.html", "محصول جدید فروشنده"),
    ("features/seller/pages/SellerOrdersPage.jsx", "SellerOrdersPage", "seller/orders.html", "سفارش‌های فروشنده"),
    ("features/seller/pages/SellerMessagesPage.jsx", "SellerMessagesPage", "seller/messages.html", "پیام‌های فروشنده"),
    ("features/seller/pages/SellerProfilePage.jsx", "SellerProfilePage", "seller/profile.html", "پروفایل فروشگاه"),

    # ── پنل کارجو ──
    ("features/jobseeker/pages/JobseekerDashboardPage.jsx", "JobseekerDashboardPage", "jobseeker/dashboard.html", "داشبورد کارجو"),
    ("features/jobseeker/pages/JobseekerApplicationsPage.jsx", "JobseekerApplicationsPage", "jobseeker/applications.html", "درخواست‌های کارجو"),
    ("features/jobseeker/pages/JobseekerSavedPage.jsx", "JobseekerSavedPage", "jobseeker/saved.html", "شغل‌های ذخیره‌شده"),
    ("features/jobseeker/pages/JobseekerResumePage.jsx", "JobseekerResumePage", "jobseeker/resume.html", "رزومهٔ کارجو"),

    # ── سوپرادمین ──
    ("features/admin/pages/AdminDashboardPage.jsx", "AdminDashboardPage", "superadmin.html", "داشبورد سوپرادمین"),
    ("features/admin/pages/AdminPendingPage.jsx", "AdminPendingPage", "admin/pending.html", "در انتظار تأیید"),
    ("features/admin/pages/AdminCompaniesPage.jsx", "AdminCompaniesPage", "admin/companies.html", "مدیریت شرکت‌ها"),
    ("features/admin/pages/AdminLivestocksPage.jsx", "AdminLivestocksPage", "admin/livestocks.html", "مدیریت دامداری‌ها"),
    ("features/admin/pages/AdminServicesPage.jsx", "AdminServicesPage", "admin/services.html", "مدیریت خدمات‌دهندگان"),
    ("features/admin/pages/AdminJobsPage.jsx", "AdminJobsPage", "admin/jobs.html", "مدیریت کارجویان"),
    ("features/admin/pages/AdminUsersPage.jsx", "AdminUsersPage", "admin/users.html", "مدیریت کاربران"),
    ("features/admin/pages/AdminFinancePage.jsx", "AdminFinancePage", "admin/finance.html", "مدیریت مالی"),
    ("features/admin/pages/AdminPlansPage.jsx", "AdminPlansPage", "admin/plans.html", "پلن‌ها و اشتراک"),
    ("features/admin/pages/AdminInvoicesPage.jsx", "AdminInvoicesPage", "admin/invoices.html", "فاکتورها"),
    ("features/admin/pages/AdminTicketsPage.jsx", "AdminTicketsPage", "admin/tickets.html", "تیکت‌ها"),
    ("features/admin/pages/AdminComplaintsPage.jsx", "AdminComplaintsPage", "admin/complaints.html", "شکایات"),
    ("features/admin/pages/AdminNewsPage.jsx", "AdminNewsPage", "admin/news.html", "محتوای خبرینو"),
    ("features/admin/pages/AdminAdsPage.jsx", "AdminAdsPage", "admin/ads.html", "تبلیغات"),
    ("features/admin/pages/AdminDocsPage.jsx", "AdminDocsPage", "admin/docs.html", "مستندات سایت"),
    ("features/admin/pages/AdminSecurityPage.jsx", "AdminSecurityPage", "admin/security.html", "امنیت و IAM"),
    ("features/admin/pages/AdminAuditPage.jsx", "AdminAuditPage", "admin/audit.html", "Audit Log"),
    ("features/admin/pages/AdminReportsPage.jsx", "AdminReportsPage", "admin/reports.html", "گزارش‌گیری"),
]


def patch_admin_news_stories():
    """لیست استوری‌های خبرینو در پنل سوپرادمین (پروتوتایپ با JS پر می‌شد).

    پنج استوری پیش‌فرض پروتوتایپ (DEFAULTS در admin/news.html) به‌صورت ثابت
    بازسازی می‌شوند تا ظاهر صفحه با مرجع یکی باشد.
    """
    path = os.path.join(OUT, "features/admin/pages/AdminNewsPage.jsx")
    if not os.path.exists(path):
        return
    text = io.open(path, encoding="utf-8").read()
    if "stList" not in text or "arrow_upward" in text:
        return

    stories = [
        ("شیردوش ۵۴ واحدی", "ویدئو", "from-secondary to-primary", "photo-1550583724-b2692b85b150_828eeb04.jpg"),
        ("جیره نوین گوساله‌ها", "مشاوره", "from-primary to-primary-fixed-dim", "photo-1516467508483-a7212febe31a_47605996.jpg"),
        ("واکسیناسیون تب‌برفکی", "دامپزشکی", "from-secondary to-primary-container", "photo-1583337130417-3346a1be7dee_fcaf7a49.jpg"),
        ("تخفیف کنسانتره", "VIP", "from-secondary to-secondary-container", "photo-1595246140625-573b715d11dc_75c50191.jpg"),
        ("تله‌متری و سنسور IoT", "هوشمند", "from-primary to-secondary", "photo-1560493676-04071c5f467b_41f5b067.jpg"),
    ]
    rows = []
    last = len(stories) - 1
    for index, (title, badge, grad, image) in enumerate(stories):
        rows.append('        <li className="flex items-center gap-3 px-4 py-3">')
        rows.append(
            f'          <div className="relative w-11 h-11 rounded-full p-0.5 bg-gradient-to-tr {grad} shrink-0 flex items-center justify-center">'
        )
        rows.append('            <div className="w-full h-full rounded-full bg-surface-container-lowest p-0.5 overflow-hidden">')
        rows.append(
            '              <div className="w-full h-full rounded-full bg-cover bg-center bg-surface-container-high" '
            f'style={{{{ backgroundImage: "url(\'/assets/img/{image}\')" }}}} />'
        )
        rows.append("            </div>")
        rows.append("          </div>")
        rows.append('          <div className="min-w-0 flex flex-col flex-1">')
        rows.append(
            f'            <span className="text-body-sm font-semibold text-on-surface truncate">{title}</span>'
        )
        rows.append(
            f'            <span className="text-label-sm text-on-surface-variant truncate">بج: {badge}</span>'
        )
        rows.append("          </div>")
        rows.append('          <div className="flex items-center gap-1 shrink-0">')
        for label, icon, disabled, extra in (
            ("بالا", "arrow_upward", index == 0, ""),
            ("پایین", "arrow_downward", index == last, ""),
            ("ویرایش", "edit", False, ""),
            ("حذف", "delete", False, "text-error hover:bg-error/10 "),
        ):
            base = "w-9 h-9 rounded-lg flex items-center justify-center transition-colors "
            cls = base + (extra if extra else "text-on-surface-variant hover:bg-surface-container ")
            if disabled:
                cls += "opacity-30 pointer-events-none"
            rows.append(
                f'            <button type="button" aria-label="{label}" className="{cls}">'
                f'<span className="material-symbols-outlined text-[20px]">{icon}</span></button>'
            )
        rows.append("          </div>")
        rows.append("        </li>")

    ul = (
        '    <ul id="stList" className="flex flex-col divide-y divide-outline-variant/30">\n'
        + "\n".join(rows)
        + "\n    </ul>"
    )
    text = re.sub(r'\s*<ul id="stList"[^>]*/>', "\n" + ul, text, count=1)
    io.open(path, "w", encoding="utf-8", newline="\n").write(text)


def patch_home_page():
    """کارت «تکمیل پروفایل» در خانه برای مهمان نمایش داده می‌شود.

    پروتوتایپ این بخش را با JS باز/بسته می‌کرد (کلاس `hidden` در HTML ثابت است)،
    پس در نسخهٔ React وضعیت احراز هویت تعیین‌کننده است.
    """
    path = os.path.join(OUT, "features/site/pages/HomePage.jsx")
    if not os.path.exists(path):
        return
    text = io.open(path, encoding="utf-8").read()
    if "promptSection" in text:
        return

    text = text.replace(
        "import { Link } from 'react-router-dom';",
        "import { Link } from 'react-router-dom';\nimport { useAuth } from '@/core/auth/useAuth';",
        1,
    )
    text = text.replace(
        "const HomePage = () => (",
        "const HomePage = () => {\n"
        "  // مهمان ← دعوت به تکمیل پروفایل؛ کاربر واردشده ← پنهان (رفتار پروتوتایپ)\n"
        "  const { isAuthenticated } = useAuth();\n"
        "  const promptSection = `${isAuthenticated ? 'hidden ' : ''}px-4 md:px-6 lg:px-8 py-2 animate-fade-in`;\n\n"
        "  return (",
        1,
    )
    text = text.replace(
        '<section id="profilePrompt" className="hidden px-4 md:px-6 lg:px-8 py-2 animate-fade-in">',
        '<section id="profilePrompt" className={promptSection}>',
        1,
    )
    head, sep, tail = text.rpartition(");")
    if sep:
        text = head + "  );\n};" + tail
    io.open(path, "w", encoding="utf-8", newline="\n").write(text)


def patch_about_cards():
    """چهار کارت «چه کاری انجام می‌دهیم» در پروتوتایپ با «undefined» تولید شده‌اند.

    جایگزین با محتوای واقعی دامنه + لینک به مسیرهای موجود (پروتوتایپ این بخش را
    با JS می‌ساخت و داده‌اش در فایل نهایی نیامده است).
    """
    path = os.path.join(OUT, "features/site/pages/AboutPage.jsx")
    if not os.path.exists(path):
        return
    text = io.open(path, encoding="utf-8").read()
    marker = '<div className="grid grid-cols-2 lg:grid-cols-4 gap-3">'
    start = text.find(marker)
    if start == -1:
        return
    end = text.find("</section>", start)
    if end == -1:
        return

    cards = [
        ("/ads", "campaign", "آگهی و بازار"),
        ("/checklist", "checklist", "چک‌لیست عملیات"),
        ("/services", "vaccines", "خدمات تخصصی"),
        ("/education", "school", "آموزش و محتوا"),
    ]
    body = []
    for href, icon, title in cards:
        body.append(
            f'            <Link to="{href}" className="flex flex-col gap-2 p-4 rounded-2xl '
            'bg-surface-container-lowest border border-outline-variant/30 shadow-sm '
            'hover:shadow-md active:scale-[0.99] transition-all">'
        )
        body.append('              <div className="w-11 h-11 rounded-xl bg-primary/10 flex items-center justify-center">')
        body.append(f'                <span className="material-symbols-outlined text-[22px] text-primary">{icon}</span>')
        body.append("              </div>")
        body.append(f'              <h3 className="text-body-md font-bold text-on-surface truncate">{title}</h3>')
        body.append("            </Link>")

    block = marker + "\n" + "\n".join(body) + "\n          </div>\n        "
    text = text[:start] + block + text[end:]
    io.open(path, "w", encoding="utf-8", newline="\n").write(text)


def patch_templates():
    """اصلاح متن‌های template-literal که در HTML پروتوتایپ داخل <main> جا مانده‌اند."""
    ads = os.path.join(OUT, "features/admin/pages/AdminAdsPage.jsx")
    if not os.path.exists(ads):
        return
    lines = io.open(ads, encoding="utf-8").read().split("\n")
    for index, line in enumerate(lines):
        if 'flex items-end justify-between gap-1.5 h-28' not in line:
            continue
        window = "\n".join(lines[index:index + 8])
        if "join(" not in window:
            continue
        fixed = [
            '              <div className="flex items-end justify-between gap-1.5 h-28 px-1">',
            '                {[62, 78, 45, 90, 70, 84, 55].map((height, index) => (',
            '                  <div key={index} className="flex-1 flex flex-col items-center gap-1">',
            '                    <div',
            '                      className="w-full rounded-t-lg bg-primary/80 transition-colors hover:bg-primary"',
            '                      style={{ height: `${height}%` }}',
            '                    />',
            '                    <span className="text-label-sm text-outline">',
            "                      {['ش', 'ی', 'د', 'س', 'چ', 'پ', 'ج'][index]}",
            '                    </span>',
            '                  </div>',
            '                ))}',
            '              </div>',
        ]
        lines[index:index + 6] = fixed
        io.open(ads, "w", encoding="utf-8", newline="\n").write("\n".join(lines))
        print("patched admin ads chart")
        return


def write_pages_manifest():
    """نقشهٔ «مسیر React ↔ فایل HTML پروتوتایپ» برای ابزار تطابق ظاهری."""
    import json

    items = [
        {
            "route": FILE_ROUTES.get(html_rel, "/" + html_rel[:-5]),
            "html": html_rel,
            "component": component,
            "title": title,
        }
        for _out_rel, component, html_rel, title in PAGES
    ]
    target = os.path.join(os.path.dirname(os.path.abspath(__file__)), "pages.json")
    io.open(target, "w", encoding="utf-8", newline="\n").write(
        json.dumps(items, ensure_ascii=False, indent=1) + "\n"
    )


if __name__ == "__main__":
    if len(sys.argv) > 1 and sys.argv[1] == "--all":
        total = 0
        for out_rel, component, html_rel, title in PAGES:
            _path, size = write_page(out_rel, component, html_rel, title)
            total += 1
        patch_admin_news_stories()
        patch_home_page()
        patch_about_cards()
        patch_templates()
        write_pages_manifest()
        print(f"generated {total} pages")
    else:
        parts = []
        for rel in sys.argv[1:]:
            parts.append(f"/* ===== {rel} ===== */\n" + convert_file(rel))
        io.open(r"K:\Animal-husbandry\_test_out.jsx", "w", encoding="utf-8").write("\n".join(parts))
        print("ok")
