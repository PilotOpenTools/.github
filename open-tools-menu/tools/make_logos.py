#!/usr/bin/env python3
"""Пересобирает значки-логотипы в OpenToolsMenu.cs: logos/*.svg -> PNG 48x48 -> base64 между метками // <logos> и // </logos>.

Логотипы берутся из docs/images/icon.svg каждого репозитория (и знак организации из profile/social.svg), так что
значок пункта меню совпадает с тем, что на странице репозитория. Запуск: python3 tools/make_logos.py (нужны node + playwright и Pillow).
"""
import base64, io, os, re, subprocess, sys, tempfile
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SIZE = 48
NAMES = [("Org", "org"), ("Chat", "chat"), ("LookUp", "lookup"), ("Reports", "reports"), ("TestHost", "testhost"), ("Dynamo", "dynamo")]

def main():
    work = tempfile.mkdtemp()
    subprocess.check_call(["node", os.path.join(ROOT, "tools", "render-logos.js"), os.path.join(ROOT, "logos"), work])
    lines = []
    for const, file in NAMES:
        big = Image.open(os.path.join(work, file + ".png")).convert("RGBA")
        small = big.resize((SIZE, SIZE), Image.LANCZOS)
        buf = io.BytesIO()
        small.save(buf, "PNG", optimize=True)
        lines.append('        public const string %s = "%s";' % (const, base64.b64encode(buf.getvalue()).decode("ascii")))
    path = os.path.join(ROOT, "OpenToolsMenu.cs")
    text = open(path, encoding="utf-8").read()
    block = "        // <logos> создано tools/make_logos.py из logos/*.svg, руками не править\n" + "\n".join(lines) + "\n        // </logos>"
    new, n = re.subn(r"        // <logos>.*?// </logos>", lambda m: block, text, flags=re.S)
    if n != 1:
        sys.exit("в OpenToolsMenu.cs нет меток // <logos> ... // </logos>")
    open(path, "w", encoding="utf-8", newline="").write(new)
    print("готово:", ", ".join("%s %d байт" % (c, len(l)) for (c, _), l in zip(NAMES, lines)))

if __name__ == "__main__":
    main()
