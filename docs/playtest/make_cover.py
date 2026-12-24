"""The itch.io cover, 630x500 (Phase 24.2), from the game's own picture and title font: python docs/playtest/make_cover.py"""
import pathlib
from playwright.sync_api import sync_playwright
here = pathlib.Path(__file__).resolve().parent; root = here.parents[1]
html = f"""<style>@font-face{{font-family:G;src:url("{(root / 'Assets/_Project/Resources/Fonts/Grandstander-ExtraBold.ttf').as_uri()}")}}
body{{margin:0;width:630px;height:500px;overflow:hidden;position:relative;background:url("{(root / 'docs/art/frames/immune-line-up.png').as_uri()}") -96px 0/889px 500px}}
h1{{position:absolute;left:0;right:0;top:-1px;margin:0;text-align:center;font:800 80px/1.1 G;color:#3FE0B5;-webkit-text-stroke:13px #24122E;paint-order:stroke fill}}</style><h1>Lysogenic</h1>"""
page = here / "cover.html"; page.write_text(html, encoding="utf-8")
try:
    with sync_playwright() as p:
        b = p.chromium.launch(); pg = b.new_page(viewport={"width": 630, "height": 500}, device_scale_factor=2)
        pg.goto(page.as_uri()); pg.evaluate("document.fonts.ready"); pg.wait_for_timeout(300); pg.screenshot(path=str(here / "itch" / "cover.png")); b.close()
finally:
    page.unlink()
