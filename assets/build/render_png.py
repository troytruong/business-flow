"""Re-render every generated page as the PNG beside it (replacing it), so the images match the prototype.

    python3 -I Business-flow/assets/build/render_png.py [path-substring ...]

Each page is captured in headless Chrome with `?shot` (proto.js hides the prototype buttons) at the PNG's
current width, and at the taller of the PNG's current height and the page's full content height.
Run build.py first. The original drawn mockups are kept in `Business-flow/_original mockups 2026-12-13/`.
"""
import html
import json
import os
import re
import shutil
import subprocess
import sys
import tempfile
import urllib.parse

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
CHROME = "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome"


def png_size(path):
    out = subprocess.run(["sips", "-g", "pixelWidth", "-g", "pixelHeight", path], capture_output=True, text=True).stdout
    return int(re.search(r"pixelWidth: (\d+)", out).group(1)), int(re.search(r"pixelHeight: (\d+)", out).group(1))


def file_url(rel):
    return "file://" + urllib.parse.quote(os.path.join(ROOT, rel)) + "?shot"


def main(filters):
    pngs = []
    for mod in ("Module 1", "Module 2"):
        for d, _, files in os.walk(os.path.join(ROOT, mod)):
            for fn in files:
                rel = os.path.relpath(os.path.join(d, fn), ROOT)
                if fn.lower().endswith(".png") and os.path.exists(os.path.join(ROOT, rel[:-4] + ".html")):
                    if not filters or any(f in rel for f in filters):
                        pngs.append(rel)
    pngs.sort()
    pages = [{"p": p[:-4] + ".html", "png": p, "w": png_size(os.path.join(ROOT, p))[0], "h": png_size(os.path.join(ROOT, p))[1]} for p in pngs]
    with tempfile.TemporaryDirectory() as tmp:
        # 1. measure each page's full content height at its width
        harness = os.path.join(tmp, "measure.html")
        with open(harness, "w", encoding="utf-8") as f:
            f.write("""<!doctype html><pre id="out"></pre><div id="host"></div><script>
var pages = %s, res = {}, i = 0;
function next() {
  if (i >= pages.length) { document.getElementById("out").textContent = "RESULT" + JSON.stringify(res); return; }
  var pg = pages[i++], f = document.createElement("iframe"), host = document.getElementById("host");
  host.innerHTML = ""; f.style.cssText = "border:0;width:" + pg.w + "px;height:" + pg.h + "px";
  f.onload = function () { setTimeout(function () {
    var d = f.contentDocument; res[pg.p] = Math.max(d.documentElement.scrollHeight, d.body.scrollHeight); next(); }, 150); };
  f.src = pg.url; host.appendChild(f);
}
next();
</script>""" % json.dumps([dict(pg, url=file_url(pg["p"])) for pg in pages]))
        dom = subprocess.run([CHROME, "--headless=new", "--disable-gpu", "--hide-scrollbars", "--allow-file-access-from-files",
                              "--user-data-dir=" + os.path.join(tmp, "prof"), "--virtual-time-budget=600000", "--dump-dom", "file://" + harness],
                             capture_output=True, text=True).stdout
        heights = json.loads(html.unescape(re.search(r"RESULT(\{.*\})", dom).group(1)))
        # 2. capture
        for pg in pages:
            h = max(pg["h"], heights[pg["p"]])
            out = os.path.join(tmp, "shot.png")
            subprocess.run([CHROME, "--headless=new", "--disable-gpu", "--hide-scrollbars", "--user-data-dir=" + os.path.join(tmp, "prof"),
                            "--virtual-time-budget=3000", "--window-size=%d,%d" % (pg["w"], h), "--screenshot=" + out, file_url(pg["p"])],
                           capture_output=True)
            if not os.path.exists(out) or not os.path.getsize(out):
                sys.exit("render failed: " + pg["p"])
            shutil.move(out, os.path.join(ROOT, pg["png"]))
            print("%4dx%-5d %s" % (pg["w"], h, pg["png"]))
    print("Rendered %d page(s)." % len(pages))


if __name__ == "__main__":
    main(sys.argv[1:])
