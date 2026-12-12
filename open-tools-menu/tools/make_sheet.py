#!/usr/bin/env python3
"""Собирает icons.png: значки меню в светлой (Jedi) и тёмной (Sith) теме клиента. Берёт данные из OpenToolsMenu.cs. Запуск: python3 tools/make_sheet.py"""
import os, re, subprocess, tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
text = open(os.path.join(ROOT, "OpenToolsMenu.cs"), encoding="utf-8").read()
logos = dict(re.findall(r'public const string (\w+) = "(iVBOR[^"]+)"', text))
glyphs = dict(re.findall(r'public static readonly OpenToolsIcon (\w+) = new OpenToolsIcon\("([^"]+)"\);', text))

TOOLS = [("Org", "PilotOpenTools (корень)"), ("Chat", "Чат с ИИ"), ("LookUp", "PilotLookUp"), ("Reports", "PilotReport"), ("Dynamo", "DynamoPilot"), ("TestHost", "PilotTestHost")]
COMMANDS = [("LookSelected", "LookSelected"), ("LookDb", "LookDB"), ("Search", "Search"), ("Events", "EventMonitor"), ("Settings", "Настройки…"), ("Access", "Права на объект"), ("Ask", "Спросить у ИИ")]
THEMES = [("Jedi (светлая тема)", "#FFFFFF", "#000000", "#606161", "#7F95C8"), ("Sith (тёмная тема)", "#1E1E1E", "#F0F0F0", "#F0F0F0", "#333333")]

def logo(name, px):
    return '<img src="data:image/png;base64,%s" width="%d" height="%d">' % (logos[name], px, px)

def glyph(name, color, px):
    return ('<svg xmlns="http://www.w3.org/2000/svg" width="%d" height="%d" viewBox="0 0 24 24"><path d="%s" fill="none" stroke="%s" '
            'stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"/></svg>') % (px, px, glyphs[name], color)

html = ['<!doctype html><meta charset="utf-8"><style>body{margin:0;font:13px "Segoe UI","DejaVu Sans",Arial,sans-serif}section{padding:16px 20px}'
        'h3{margin:0 0 10px;font-size:13px;font-weight:600}.grid{display:grid;grid-template-columns:repeat(3,1fr);gap:6px 14px}'
        '.it{display:flex;align-items:center;gap:8px;height:34px}.bar{display:inline-flex;gap:6px;padding:3px 6px;border-radius:4px}</style>']
for title, bg, fg, glyph_color, bar in THEMES:
    html.append('<section style="background:%s;color:%s"><h3>%s</h3><div class="grid">' % (bg, fg, title))
    for name, label in TOOLS:
        icons = logo(name, 16) + logo(name, 24) + logo(name, 32)
        icons = '<span class="bar" style="background:%s">%s</span>' % (bar, icons) if name == "Org" else '<span style="display:inline-flex;gap:6px">%s</span>' % icons
        html.append('<div class="it">%s<span>%s</span></div>' % (icons, label))
    for name, label in COMMANDS:
        html.append('<div class="it"><span style="display:inline-flex;gap:6px">%s%s</span><span>%s</span></div>' % (glyph(name, glyph_color, 16), glyph(name, glyph_color, 24), label))
    html.append('</div></section>')
tmp = tempfile.mkdtemp()
path = os.path.join(tmp, "sheet.html")
open(path, "w", encoding="utf-8").write("".join(html))
subprocess.check_call(["node", os.path.join(ROOT, "tools", "shot.js"), path, os.path.join(ROOT, "icons.png"), "760"])
print("icons.png обновлён")
