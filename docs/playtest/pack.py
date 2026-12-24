"""Packs the browser build for itch.io (Phase 24.2): python docs/playtest/pack.py [build dir: Builds/WebGL] [zip: Builds/lysogenic-web.zip]
Stops if the build breaks one of itch.io's limits for browser games, or isn't a release build."""
import os, sys, zipfile
root = sys.argv[1] if len(sys.argv) > 1 else "Builds/WebGL"
out = sys.argv[2] if len(sys.argv) > 2 else "Builds/lysogenic-web.zip"
if not os.path.isfile(os.path.join(root, "index.html")): sys.exit(f"No build in {root}: in Unity, choose Lysogenic > Build WebGL first.")
files = sorted(os.path.relpath(os.path.join(d, f), root).replace("\\", "/") for d, _, fs in os.walk(root) for f in fs)
size = {f: os.path.getsize(os.path.join(root, f)) for f in files}
wrong = []
# itch.io: 1,000 files, 240 characters a path, 200 MB a file, 500 MB in all.
if len(files) > 1000: wrong.append(f"{len(files)} files (at most 1,000)")
wrong += [f"path too long: {f}" for f in files if len(f) > 240]
wrong += [f"over 200 MB: {f}" for f in files if size[f] > 200 << 20]
if sum(size.values()) > 500 << 20: wrong.append("over 500 MB in all")
if not any(f.endswith(".wasm.unityweb") for f in files): wrong.append("not a release build (no compressed .wasm.unityweb)")
if wrong: sys.exit("Not packed:\n  " + "\n  ".join(wrong))
with zipfile.ZipFile(out, "w", zipfile.ZIP_DEFLATED) as z:
    for f in files: z.write(os.path.join(root, f), f)
print(f"{out}: {os.path.getsize(out) / 1048576:.1f} MB, {len(files)} files, index.html at the top")
