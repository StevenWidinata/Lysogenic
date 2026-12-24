"""How long a player waits (Phase 23.2): opens a build on a slowed-down connection and times it to the title.
Usage: python docs/perf/load.py <build dir> <label> [megabits per second: 20] [out dir for pictures: load-shots]
Prints when the download was done, when the game was running, when the loading page made way for the title, and what went wrong if anything did. A picture every second.
BROWSER=chrome, msedge or firefox picks the browser (see browser.py). Firefox can't be slowed from outside, so there the server sends slowly instead."""
import http.server, threading, sys, os, time
from playwright.sync_api import sync_playwright
import browser
root, label = sys.argv[1], sys.argv[2]
mbit = float(sys.argv[3]) if len(sys.argv) > 3 else 20
out = sys.argv[4] if len(sys.argv) > 4 else "load-shots"; os.makedirs(out, exist_ok=True)
errs, missing, got, lane = [], [], [0], threading.Lock()
class H(http.server.SimpleHTTPRequestHandler):
    def __init__(s, *a): super().__init__(*a, directory=root)
    def log_message(s, *a): pass
    def copyfile(s, src, dst):
        if not browser.FIREFOX: return super().copyfile(src, dst)
        # One lane shared by every download, like a real connection.
        while part := src.read(16384):
            with lane: time.sleep(len(part) / (mbit * 125000))
            dst.write(part); got[0] += len(part)
srv = http.server.ThreadingHTTPServer(("127.0.0.1", 0), H); threading.Thread(target=srv.serve_forever, daemon=True).start()
def slow(pg):
    c = pg.context.new_cdp_session(pg); c.send("Network.enable"); c.send("Network.setCacheDisabled", {"cacheDisabled": True})
    c.on("Network.responseReceived", lambda e: missing.append(e["response"]["url"].split("/", 3)[-1]) if e["response"]["status"] == 404 else None)
    c.on("Network.loadingFinished", lambda e: got.__setitem__(0, got[0] + e["encodedDataLength"]))
    c.send("Network.emulateNetworkConditions", {"offline": False, "latency": 40, "downloadThroughput": mbit * 125000, "uploadThroughput": 1e6})
with sync_playwright() as p:
    b = browser.launch(p, args=["--use-angle=d3d11", "--enable-gpu", "--ignore-gpu-blocklist", "--disable-features=CalculateNativeWinOcclusion"])
    pg = b.new_page(viewport={"width": 1280, "height": 720})
    pg.on("console", lambda m: errs.append(m.text[:200]) if m.type == "error" else None); pg.on("pageerror", lambda e: errs.append("PAGE " + str(e)[:200]))
    # ?bench waits a second once the game is running, measures 3 more and says so: the same moment in every build.
    pg.add_init_script("""(()=>{const l=console.log.bind(console);console.log=(...a)=>{l(...a);if(String(a[0]).startsWith('[Bench] title'))window.__title=performance.now()/1000-4};
      let f;Object.defineProperty(window,'lysogenicReady',{configurable:true,get:()=>f,set:v=>{f=()=>{window.__ready=window.__ready||performance.now()/1000;v()}}})})()""")
    if browser.FIREFOX: pg.on("response", lambda r: missing.append(r.url.split("/", 3)[-1]) if r.status == 404 else None)
    else: slow(pg)
    t0 = time.time(); pg.goto(f"http://127.0.0.1:{srv.server_port}/?bench", wait_until="commit"); n = 0
    while time.time() - t0 < 60 and not pg.evaluate("window.__title"):
        pg.screenshot(path=f"{out}/{label}-{n:02d}.png"); n += 1; pg.wait_for_timeout(700)
    done = pg.evaluate("Math.max(...performance.getEntriesByType('resource').filter(r=>r.name.includes('/Build/')).map(r=>r.responseEnd))/1000")
    title, ready = pg.evaluate("[window.__title,window.__ready]"); f = lambda x: f"{x:.1f} s" if x else "never"
    print(f"{label}: {got[0]/1048576:.1f} MB at {mbit:.0f} Mbps, downloaded by {f(done)}, game running at {f(title)}, loading page gone at {f(ready)}")
    print("  errors:", errs or "none", "| missing files:", missing or "none"); b.close()
srv.shutdown()
