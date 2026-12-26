# -*- coding: utf-8 -*-
"""تولید پیکربندی گروه‌های سایدبار پنل‌ها از سایدبار پروتوتایپ.

استفاده:
    python front/scripts/prototype/gen-panel-sidebars.py [PROTOTYPE_DIR]

اگر PROTOTYPE_DIR داده نشود، `Knowledge/html` (نسخهٔ پروتوتایپ داخل مخزن) خوانده
می‌شود. برای همگام‌سازی با نسخهٔ تازهٔ پروتوتایپ، مسیر همان نسخه را بدهید.

از نسخهٔ ۱.۰ پروتوتایپ، سایدبار همهٔ پنل‌ها **یکپارچه** است: همان گروه‌های سایت
(اکتشاف/آگهی‌ها/محتوا/عملیات/تنظیمات/پشتیبانی) به‌علاوهٔ اقلام اختصاصی همان نقش،
و کارت پلن از سایدبار حذف شده است. بنابراین همهٔ گروه‌ها نوشته می‌شوند و لایهٔ
چیدمان دیگر گروه‌های سایت را جداگانه اضافه نمی‌کند.

این اسکریپت به lxml وابسته نیست (فقط استاندارد پایتون) تا بدون نصب بستهٔ اضافی
اجرا شود؛ فهرست مسیرهای معتبر اپ را از `AppRouter.jsx` می‌خواند و اقلامی که
مسیرشان در اپ وجود ندارد را رد می‌کند و گزارش می‌دهد.
"""
import io
import os
import posixpath
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))))
BASE = os.path.abspath(sys.argv[1]) if len(sys.argv) > 1 else os.path.join(ROOT, 'Knowledge', 'html')
ROUTER = os.path.join(ROOT, 'front', 'src', 'app', 'router', 'AppRouter.jsx')
OUT = os.path.join(ROOT, 'front', 'src', 'app', 'navigation', 'panelSidebars.js')

PAGES = {
    "admin": "admin/users.html",
    "company": "company/dashboard.html",
    "farm": "farm/dashboard.html",
    "sv": "sv/dashboard.html",
    "vet": "vet/dashboard.html",
    "consultant": "consultant/dashboard.html",
    "seller": "seller/dashboard.html",
    "jobseeker": "jobseeker/dashboard.html",
}

PANELS = ("company", "farm", "sv", "vet", "consultant", "seller", "jobseeker")

# صفحه‌های ریشه‌ای پروتوتایپ → مسیر اپ (نسخهٔ جدید، نام‌های انگلیسی)
ROOT_ROUTES = {
    "home.html": "/",
    "404.html": "/404",
    "about.html": "/about",
    "contact.html": "/contact",
    "terms.html": "/terms",
    "privacy.html": "/privacy",
    "faq.html": "/faq",
    "search.html": "/search",
    "notifications.html": "/notifications",
    "more.html": "/more",
    "login.html": "/login",
    "complete-profile.html": "/complete-profile",
    "news-hub.html": "/news",
    "news/article.html": "/news/article",
    "news/vip.html": "/news/vip",
    "news/cafe.html": "/news/cafe",
    "news/news.html": "/news/news",
    "news/education.html": "/news/education",
    "news/continue.html": "/news/continue",
    "education.html": "/education",
    "companies.html": "/companies",
    "company-profile.html": "/company/1",
    "livestock-farms.html": "/livestocks",
    "livestock-profile.html": "/livestock/1",
    "service-providers.html": "/services",
    "services/vet.html": "/services/vet",
    "services/consultant.html": "/services/consultant",
    "services/detail.html": "/service/1",
    "exhibition.html": "/expo",
    "expo/vip.html": "/expo/vip",
    "product.html": "/product/1",
    "job-seekers.html": "/jobs",
    "jobs/list.html": "/jobs/list",
    "jobs/apply.html": "/jobs/apply",
    "jobs/my.html": "/jobs/my",
    "ads.html": "/ads",
    "ad.html": "/ads/1",
    "ads/new.html": "/ads/new",
    "ads/my.html": "/ads/my",
    "ads-request.html": "/ads-request",
    "booth.html": "/booth",
    "plans.html": "/plans",
    "checkout.html": "/checkout",
    "order.html": "/order",
    "checklist/index.html": "/checklist",
    "chat/index.html": "/chat",
    "profile/index.html": "/profile",
    "profile/orders.html": "/profile/orders",
    "profile/messages.html": "/profile/messages",
    "superadmin.html": "/admin",
}

TITLE_RE = re.compile(r'<div class="text-label-sm text-outline px-3 py-2">([^<]+)</div>')
ITEM_RE = re.compile(r'<a href="([^"]+)"[^>]*>([\s\S]*?)</a>', re.S)
ICON_RE = re.compile(r'<span class="material-symbols-outlined[^"]*">([a-z0-9_]+)</span>')
LABEL_RE = re.compile(r'<span class="(?:nav-label[^"]*|text-label-sm[^"]*)"[^>]*>([^<]+)</span>')

SKIPPED = []

# پروتوتایپ آیتم «تیکت‌ها» را در پنل‌های غیردامداری به notifications.html وصل
# کرده؛ اپ صفحهٔ واقعی `/support` را دارد (همان قرارداد `tickets.read`).
TICKET_LABEL = "تیکت‌ها".replace("\u200c", "")
TICKET_HREF_REPLACEMENT = "/support"


def _tag_end(src, start):
    """پایان تگ JSX را با احتساب رشته­ها و آکولادها پیدا می‌کند."""
    i, depth, quote = start, 0, None
    while i < len(src):
        c = src[i]
        if quote:
            if c == quote:
                quote = None
        elif c in '"\'`':
            quote = c
        elif c == "{":
            depth += 1
        elif c == "}":
            depth -= 1
        elif c == ">" and depth == 0:
            return i
        i += 1
    return -1


def app_routes():
    """مسیرهای واقعی اپ را از تودرتویی Routeهای AppRouter می‌خواند."""
    src = io.open(ROUTER, encoding="utf-8").read()
    routes, stack, i = set(), [], 0
    while True:
        close = src.find("</Route>", i)
        open_ = src.find("<Route", i)
        if open_ < 0 and close < 0:
            break
        if close >= 0 and (open_ < 0 or close < open_):
            if stack:
                stack.pop()
            i = close + len("</Route>")
            continue

        end = _tag_end(src, open_ + len("<Route"))
        if end < 0:
            break
        tag = src[open_ : end + 1]
        self_closing = tag.rstrip().endswith("/>")
        m = re.search(r'path="([^"]+)"', tag)
        parent = stack[-1] if stack else ""
        if m:
            path = m.group(1)
            full = path if path.startswith("/") else "/" + "/".join(x for x in (parent, path) if x)
            full = "/" + full.lstrip("/")
            routes.add(full.rstrip("/") or "/")
        else:
            full = parent
        if not self_closing:
            stack.append(full)
        i = end + 1
    return routes


def resolve_href(href, src_dir):
    m = re.match(r"^([^?#]*)([?#].*)?$", href)
    path, suffix = (m.group(1) or ""), (m.group(2) or "")
    if not path:
        return href
    if path.startswith("/"):
        target = path.lstrip("/")
    else:
        target = posixpath.normpath(posixpath.join(src_dir, path))
    target = target.replace("\\", "/")
    if target in ROOT_ROUTES:
        return ROOT_ROUTES[target] + suffix
    for panel in PANELS:
        if target.startswith(panel + "/") and target.endswith(".html"):
            return "/" + target[: -len(".html")] + suffix
    if target.startswith("admin/") and target.endswith(".html"):
        return "/" + target[: -len(".html")] + suffix
    return None


def parse_aside(html_rel):
    src_dir = posixpath.dirname(html_rel)
    raw = io.open(os.path.join(BASE, html_rel), encoding="utf-8").read()
    aside = re.search(r"<aside[\s\S]*?</aside>", raw).group(0)

    groups = []
    for block in re.split(r'<div class="p-3">', aside)[1:]:
        title_m = TITLE_RE.search(block)
        if not title_m:
            continue
        items = []
        for m in ITEM_RE.finditer(block):
            href, inner = m.groups()
            icon_m = ICON_RE.search(inner)
            label_m = LABEL_RE.search(inner)
            if not icon_m or not label_m:
                continue
            route = resolve_href(href, src_dir)
            if not route:
                SKIPPED.append((html_rel, href))
                continue
            items.append(
                {
                    "href": route,
                    "icon": icon_m.group(1),
                    "label": re.sub(r"\s+", " ", label_m.group(1)).strip(),
                }
            )
        if items:
            groups.append({"title": title_m.group(1).strip(), "items": items})
    return groups


def main():
    routes = app_routes()
    routes.add("/")
    panel_groups = {}
    for key, rel in PAGES.items():
        groups = parse_aside(rel)
        for group in groups:
            keep = []
            for item in group["items"]:
                if (
                    item["href"] == "/notifications"
                    and item["label"].replace("\u200c", "") == TICKET_LABEL
                ):
                    item["href"] = TICKET_HREF_REPLACEMENT

                base = item["href"].split("#")[0].split("?")[0]
                if base.rstrip("/") not in routes and base not in routes:
                    SKIPPED.append((rel, item["href"]))
                    continue
                keep.append(item)
            group["items"] = keep
        panel_groups[key] = [g for g in groups if g["items"]]

    out = [
        "/**",
        " * گروه‌های سایدبار پنل‌ها — مستقیماً از سایدبار پروتوتایپ استخراج شده‌اند.",
        " *",
        " * ⚠️ سایدبار همهٔ پنل‌ها یکپارچه است: اقلام سایت + اقلام اختصاصی همان نقش",
        " * در یک فهرست گروه‌بندی‌شده. لایهٔ چیدمان نباید گروه‌های سایت را دوباره",
        " * اضافه کند (وگرنه اقلام تکرار می‌شوند).",
        " * ⚠️ دستی ویرایش نکنید؛ با تغییر پروتوتایپ دوباره تولید شود:",
        " *    python front/scripts/prototype/gen-panel-sidebars.py <prototype-dir>",
        " */",
        "",
        "export const PANEL_SIDEBARS = {",
    ]
    for key, groups in panel_groups.items():
        out.append(f"  {key}: [")
        for group in groups:
            out.append("    {")
            out.append("      title: '%s'," % group["title"].replace("'", "\\'"))
            out.append("      items: [")
            for item in group["items"]:
                out.append(
                    "        { href: '%s', icon: '%s', label: '%s' },"
                    % (item["href"], item["icon"], item["label"].replace("'", "\\'"))
                )
            out.append("      ],")
            out.append("    },")
        out.append("  ],")
    out.append("};")
    text = "\n".join(out) + "\n"
    text = text.replace("\\u200c", "\u200c")
    io.open(OUT, "w", encoding="utf-8", newline="\n").write(text)

    print("BASE:", BASE)
    print("routes:", len(routes))
    for key, groups in panel_groups.items():
        print(f"  {key}: {[(g['title'], len(g['items'])) for g in groups]}")
    if SKIPPED:
        print("skipped (route missing in app / unknown page):")
        for rel, href in SKIPPED:
            print("   ", rel, "->", href)


if __name__ == "__main__":
    main()
