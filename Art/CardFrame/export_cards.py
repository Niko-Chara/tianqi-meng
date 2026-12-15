# -*- coding: utf-8 -*-
"""从本目录的 KRA 导出 Unity 卡面 PNG。

源：本目录的 card_colored*.kra（Krita 导出里自带 mergedimage.png）
出：Client/Assets/Resources/Cards/
  card_{key}.png       折叠态：只露左半，右侧补圆角边框，700x1000
  card_{key}_full.png  展开态：整张，1400x1000

改了 KRA 后重跑：python export_cards.py
需要 Pillow。
"""
import zipfile
import re
import io
import os
from PIL import Image, ImageDraw, ImageChops

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
OUT = os.path.join(ROOT, "Client", "Assets", "Resources", "Cards")
os.makedirs(OUT, exist_ok=True)

VARIANTS = [
    ("skill", "card_colored.kra"),
    ("hand", "card_colored_gray.kra"),
    ("positive", "card_colored_gold.kra"),
    ("negative", "card_colored_negative.kra"),
    ("consumable", "card_colored_consumable.kra"),
]


def line_color(z):
    svg = ""
    for n in z.namelist():
        if n.endswith("content.svg"):
            svg += z.read(n).decode("utf-8", "ignore")
    cols = re.findall(r'(?:stroke|fill)="(#[0-9A-Fa-f]{6})"', svg)
    for c in cols:
        if c.lower() != "#000000":
            return c
    return "#FFFFFF"


def hex_rgba(c):
    return (int(c[1:3], 16), int(c[3:5], 16), int(c[5:7], 16), 255)


for key, name in VARIANTS:
    z = zipfile.ZipFile(os.path.join(HERE, name))
    img = Image.open(io.BytesIO(z.read("mergedimage.png"))).convert("RGBA")
    assert img.size == (2800, 2000), img.size
    col = hex_rgba(line_color(z))

    # 展开态：整张 1x
    full = img.resize((1400, 1000), Image.LANCZOS)
    full.save(os.path.join(OUT, "card_%s_full.png" % key))

    # 折叠态：左半 + 右侧圆角边框（2x 画，最后缩到 700×1000）
    half = img.crop((0, 0, 1400, 2000))
    mask = Image.new("L", (1400, 2000), 0)
    ImageDraw.Draw(mask).rounded_rectangle((60, 60, 1379, 1939), radius=110, fill=255)
    half.putalpha(ImageChops.multiply(half.getchannel("A"), mask))

    d = ImageDraw.Draw(half)
    # 外框：路径 (60,60)-(1379,1939) r110 宽40 的居中描边
    d.rounded_rectangle((40, 40, 1399, 1959), radius=130, outline=col, width=40)
    # 内框：路径 (92,92)-(1347,1907) r82 宽12 的居中描边
    d.rounded_rectangle((86, 86, 1353, 1913), radius=88, outline=col, width=12)

    fold = half.resize((700, 1000), Image.LANCZOS)
    fold.save(os.path.join(OUT, "card_%s.png" % key))
    print("exported", key, col)

print("done ->", OUT)
