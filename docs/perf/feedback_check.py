"""Does "Give feedback" open the form (Phase 24.1)? Needs a build with an address in Resources/feedback-link.txt.
Usage: python docs/perf/feedback_check.py <build dir> <out dir> mouse|pad|note
mouse and pad press the title's button; note plays the benchmark up to the note after the lungs. BROWSER= as in browser.py.
The browser's own pop-up blocking is left on, and the pad is worked by timers in the page: a script's call would count as a click."""
import http.server, threading, sys, os, time
from playwright.sync_api import sync_playwright
import browser
root, out, how = sys.argv[1:4]; os.makedirs(out, exist_ok=True)
class H(http.server.SimpleHTTPRequestHandler):
    def __init__(s, *a): super().__init__(*a, directory=root)
    def log_message(s, *a): pass
srv = http.server.ThreadingHTTPServer(("127.0.0.1", 0), H); threading.Thread(target=srv.serve_forever, daemon=True).start()
PAD = """(() => { const pad = {id:'Xbox 360 Controller (STANDARD GAMEPAD Vendor: 045e Product: 028e)', index:0, connected:true, mapping:'standard',
    timestamp:0, axes:[0,0,0,0], buttons:Array.from({length:17},()=>({pressed:false,touched:false,value:0}))};
  navigator.getGamepads = () => [pad, null, null, null];
  const set = (i,v) => { pad.buttons[i] = {pressed:!!v,touched:!!v,value:v}; pad.timestamp = performance.now(); };
  let f; Object.defineProperty(window,'lysogenicReady',{configurable:true,get:()=>f,set:v=>{f=()=>{v(); if(window.__went) return; window.__went=true;
    const e = new Event('gamepadconnected'); e.gamepad = pad; window.dispatchEvent(e);
    // Down to the third button (New game, Settings, Give feedback), then A, well after any activation has run out.
    [13,13,13,0].forEach((b,i) => { setTimeout(()=>set(b,1), 7000+i*600); setTimeout(()=>set(b,0), 7150+i*600); });
    setTimeout(()=>{ window.__pressed = navigator.userActivation ? navigator.userActivation.isActive : null; }, 8800);
  }}}); })()"""
with sync_playwright() as p:
    if browser.FIREFOX: b = p.firefox.launch(headless=False)
    else: b = p.chromium.launch(headless=False, ignore_default_args=["--disable-popup-blocking"], args=["--use-angle=d3d11", "--enable-gpu", "--ignore-gpu-blocklist", "--disable-features=CalculateNativeWinOcclusion"],
                                **({} if browser.NAME == "chromium" else {"channel": browser.NAME}))
    ctx = b.new_context(viewport={"width": 1600, "height": 900}); opened, lines, errs = [], [], []
    ctx.route("https://example.com/**", lambda r: r.fulfill(body="form"))
    pg = ctx.new_page(); ctx.on("page", lambda q: opened.append(q))
    pg.on("console", lambda m: (lines if "[Bench]" in m.text else errs if m.type == "error" else []).append(m.text[:200]))
    if how == "pad": pg.add_init_script(PAD)
    pg.goto(f"http://127.0.0.1:{srv.server_port}/" + ("?bench" if how == "note" else ""))
    if how == "note":
        t0 = time.time()
        while time.time() - t0 < 150 and not any("cough-blasts:" in l for l in lines): pg.wait_for_timeout(500)
        for i in range(6): pg.wait_for_timeout(4000); pg.screenshot(path=f"{out}/note-{i}.png")
    else:
        pg.wait_for_function("!document.getElementById('loader')", timeout=90000); pg.wait_for_timeout(1500)
        pg.screenshot(path=f"{out}/{how}-before.png")
        if how == "mouse": pg.mouse.move(790, 500); pg.wait_for_timeout(300); pg.mouse.click(800, 502); pg.wait_for_timeout(1500)
        else: pg.wait_for_timeout(9500)
        pg.screenshot(path=f"{out}/{how}-after.png")
        if how == "pad": print("still counted as a click:", pg.evaluate("window.__pressed"))
    print(browser.NAME, how, "| opened:", [q.url for q in opened] or "nothing", "| errors:", errs or "none"); b.close()
srv.shutdown()
