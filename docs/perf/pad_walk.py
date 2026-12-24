"""Walk a WebGL build with a gamepad only: a standard pad is faked through navigator.getGamepads, no key or mouse is touched.
Usage: python pad_walk.py <build dir> <out dir> <steps.json>
BROWSER=chrome, msedge or firefox picks the browser (see browser.py).
steps: ["wait", ms] | ["press", button, times?] | ["hold", button, ms] | ["stick", "L"|"R", x, y, ms] | ["shot", name]"""
import http.server, threading, sys, json, os
from playwright.sync_api import sync_playwright
import browser
root, out, steps = sys.argv[1], sys.argv[2], json.load(open(sys.argv[3]))
os.makedirs(out, exist_ok=True)
B = dict(A=0, B=1, X=2, Y=3, LB=4, RB=5, LT=6, RT=7, View=8, Start=9, L3=10, R3=11, Up=12, Down=13, Left=14, Right=15)
FAKE = """(() => {
  const pad = {id:'Xbox 360 Controller (STANDARD GAMEPAD Vendor: 045e Product: 028e)', index:0, connected:true, mapping:'standard',
    timestamp:performance.now(), axes:[0,0,0,0], buttons:Array.from({length:17},()=>({pressed:false,touched:false,value:0}))};
  window.__pad = pad;
  navigator.getGamepads = () => [pad, null, null, null];
  window.__btn = (i,v) => { pad.buttons[i] = {pressed:v>0.5,touched:v>0,value:v}; pad.timestamp = performance.now(); };
  window.__axis = (i,v) => { pad.axes[i] = v; pad.timestamp = performance.now(); };
  window.__plug = () => { const e = new Event('gamepadconnected'); e.gamepad = pad; window.dispatchEvent(e); };
})()"""
class H(http.server.SimpleHTTPRequestHandler):
    def __init__(s, *a): super().__init__(*a, directory=root)
    def log_message(s, *a): pass
srv = http.server.ThreadingHTTPServer(("127.0.0.1", 8126), H); threading.Thread(target=srv.serve_forever, daemon=True).start()
errs = []
with sync_playwright() as p:
    b = browser.launch(p, args=["--autoplay-policy=no-user-gesture-required", "--use-angle=d3d11", "--enable-gpu", "--ignore-gpu-blocklist"])
    pg = b.new_page(viewport={"width": 1600, "height": 900}, device_scale_factor=1)
    pg.add_init_script(FAKE)
    # Whoever is at the desk may move the real mouse over the window, which hides the focus ring: the page never sees it.
    pg.add_init_script("""['mousemove','mousedown','mouseup','mouseenter','mouseover','pointermove','pointerdown','pointerup','wheel']
      .forEach(t => window.addEventListener(t, e => { e.stopImmediatePropagation(); e.preventDefault(); }, {capture:true, passive:false}))""")
    pg.on("console", lambda m: errs.append(m.text[:200]) if m.type == "error" else None)
    pg.on("pageerror", lambda e: errs.append("PAGE " + str(e)[:200]))
    pg.goto("http://127.0.0.1:8126/" + os.environ.get("QUERY", ""))
    pg.wait_for_selector("#unity-canvas", timeout=60000)
    def btn(n, v): pg.evaluate(f"__btn({B[n]},{v})")
    plugged = False
    for s in steps:
        k = s[0]
        if k != "wait" and not plugged: pg.evaluate("__plug()"); pg.wait_for_timeout(500); plugged = True
        if k == "wait": pg.wait_for_timeout(s[1])
        elif k == "press":
            for _ in range(s[2] if len(s) > 2 else 1):
                btn(s[1], 1); pg.wait_for_timeout(110); btn(s[1], 0); pg.wait_for_timeout(260)
        elif k == "hold": btn(s[1], 1); pg.wait_for_timeout(s[2]); btn(s[1], 0)
        elif k == "stick":
            a = 0 if s[1] == "L" else 2
            pg.evaluate(f"__axis({a},{s[2]});__axis({a+1},{-s[3]})"); pg.wait_for_timeout(s[4]); pg.evaluate(f"__axis({a},0);__axis({a+1},0)")
        elif k == "shot": pg.screenshot(path=os.path.join(out, s[1] + ".png")); print("shot", s[1], flush=True)
    b.close()
srv.shutdown()
print("errors", errs[:10])
