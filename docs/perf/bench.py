"""
Phase 20.6's framerate check: serves a WebGL build, opens it in Chromium with ?bench (Dev/PerfBench.cs plays the
game by itself) and collects its [Bench] lines into bench-<label>.json.

    python docs/perf/bench.py Builds/WebGL base                     # the laptop's own choice of GPU (integrated)
    python docs/perf/bench.py Builds/WebGL nodof "bench&dof=0"      # with a switch (see PerfBench)
    python docs/perf/bench.py Builds/WebGL shots                    # also screenshots the lungs and the cough

Besides the fps it prints [Cpu] lines: how long the game's own code held the page's main thread each frame. On integrated
graphics the GPU sets the fps, so compare builds that differ only in code (Phase 23.1) by these. "[Cpu] first bench line"
is how long after opening the page the game was up and running.

BROWSER=chrome, msedge or firefox runs it in that browser instead (see browser.py).

Arguments: <build dir> <label> [query] [gpu: low|high] [width height device-pixel-ratio]. Needs Playwright for
Python. The window is a real (headed) one so the GPU is used as a player's would be; keep the machine otherwise idle.
"""
import http.server,threading,sys,time,json,os
os.makedirs("bench-shots",exist_ok=True)
if os.name=="nt":
    # Keep the display awake until this script ends: a sleeping one drops the page to 1 frame a second.
    import ctypes; ctypes.windll.kernel32.SetThreadExecutionState(0x80000000|0x1|0x2)
from playwright.sync_api import sync_playwright
import browser
root,label=sys.argv[1],sys.argv[2]; q=sys.argv[3] if len(sys.argv)>3 else "bench"; gpu=sys.argv[4] if len(sys.argv)>4 else "low"
w,h,dpr=(int(sys.argv[5]),int(sys.argv[6]),float(sys.argv[7])) if len(sys.argv)>7 else (1536,864,1.25)
class H(http.server.SimpleHTTPRequestHandler):
    def __init__(s,*a): super().__init__(*a,directory=root)
    def log_message(s,*a): pass
srv=http.server.ThreadingHTTPServer(("127.0.0.1",8124),H); threading.Thread(target=srv.serve_forever,daemon=True).start()
args=["--autoplay-policy=no-user-gesture-required","--use-angle=d3d11","--enable-gpu","--ignore-gpu-blocklist","--disable-background-timer-throttling","--disable-renderer-backgrounding","--disable-backgrounding-occluded-windows",
      # Windows: a covered window (or a sleeping display) otherwise drops to 1 frame a second.
      "--disable-features=CalculateNativeWinOcclusion"]
if gpu=="high": args.append("--force_high_performance_gpu")
lines=[]; errs=[]
with sync_playwright() as p:
    b=browser.launch(p,args)
    pg=b.new_page(viewport={"width":w,"height":h},device_scale_factor=dpr)
    def on(m):
        if "[Bench]" in m.text or "[Page]" in m.text or "[Cpu]" in m.text: lines.append(m.text); print(m.text,flush=True)
        if m.type=="error": errs.append(m.text[:200])
    # Count every sound the page starts (Unity's web audio plays each through an AudioBufferSourceNode).
    pg.add_init_script("""(()=>{window.__sounds=0;const s=AudioBufferSourceNode.prototype.start;
      AudioBufferSourceNode.prototype.start=function(){window.__sounds++;return s.apply(this,arguments)};})()""")
    # Note when the page is hidden (a throttled window shows as 1 fps, which is the browser, not the game).
    pg.add_init_script("""document.addEventListener('visibilitychange',()=>console.log('[Page] '+document.visibilityState+' at '+(performance.now()/1000).toFixed(1)+' s'))""")
    # The main thread's time per frame: Unity's requestAnimationFrame callbacks, added up per screen refresh. Summed up at each
    # [Bench] result line, so a part also counts the few frames of setup before it.
    pg.add_init_script("""(()=>{let ms=[],last=-1;const raf=window.requestAnimationFrame.bind(window);
      window.requestAnimationFrame=f=>raf(t=>{const a=performance.now();try{f(t)}finally{const d=performance.now()-a;if(t===last&&ms.length)ms[ms.length-1]+=d;else ms.push(d);last=t}});
      const log=console.log.bind(console);let first=true;
      console.log=(...a)=>{log(...a);const line=String(a[0]);if(!line.startsWith('[Bench]'))return;
        if(first){first=false;log('[Cpu] first bench line at '+(performance.now()/1000).toFixed(1)+' s')}
        const m=/^\\[Bench\\] ([\\w-]+): \\d+ frames/.exec(line);if(!m||!ms.length)return;
        ms.sort((x,y)=>x-y);const at=q=>ms[Math.min(ms.length-1,Math.floor(q*ms.length))].toFixed(1);
        log('[Cpu] '+m[1]+': '+ms.length+' frames, avg '+(ms.reduce((x,y)=>x+y,0)/ms.length).toFixed(2)+' ms, median '+at(.5)+' ms, p95 '+at(.95)+' ms');ms=[]}})()""")
    pg.on("console",on); pg.on("pageerror",lambda e: errs.append("PAGE "+str(e)[:200]))
    pg.goto("http://127.0.0.1:8124/?"+q)
    print("renderer:",pg.evaluate("""()=>{const c=document.createElement('canvas').getContext('webgl2');const e=c.getExtension('WEBGL_debug_renderer_info');return e?c.getParameter(e.UNMASKED_RENDERER_WEBGL):'?'}"""),flush=True)
    t0=time.time()
    shot={"lungs":"shots" not in label,"cough":"shots" not in label}
    while time.time()-t0<300 and not any("[Bench] done" in l for l in lines):
        pg.wait_for_timeout(500)
        if not shot["lungs"] and any("lungs-tour" in l for l in lines) is False and any("[Bench] title" in l for l in lines):
            pg.wait_for_timeout(5000); pg.screenshot(path=f"bench-shots/bench-{label}-lungs.png"); shot["lungs"]=True
        if not shot["cough"] and any("[Bench] cough-warning:" in l for l in lines):
            pg.wait_for_timeout(1800); pg.screenshot(path=f"bench-shots/bench-{label}-cough.png"); shot["cough"]=True
    sounds=pg.evaluate("()=>window.__sounds"); print("sounds started:",sounds); lines.append(f"[Bench] sounds started: {sounds}")
    print("canvas px:",pg.evaluate("()=>{const c=document.getElementById('unity-canvas');return c.width+'x'+c.height}"))
    pg.screenshot(path=f"bench-shots/bench-{label}.png"); b.close()
srv.shutdown()
print("errors",errs[:10])
json.dump({"label":label,"lines":lines,"errors":errs},open(f"bench-{label}.json","w"))
