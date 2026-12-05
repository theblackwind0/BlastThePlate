"""Blast The Plate app icon: a bright laser beam in front carving the rough edge off a
big golden star, on the game's magenta/purple burst background.
Writes full icon (1024), Play Store icon (512) and adaptive layers (background/foreground 432->1024)."""
import math, sys, os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageChops

out_dir = sys.argv[1]
S = 2048  # work size; downsampled for antialiasing


def star_pts(cx, cy, r_out, r_in, rot=0.0, n=5):
    pts = []
    for i in range(2 * n):
        a = -math.pi / 2 + rot + math.pi * i / n
        r = r_out if i % 2 == 0 else r_in
        pts.append((cx + math.cos(a) * r, cy + math.sin(a) * r))
    return pts


def lin_grad(w, h, top, bottom):
    t = np.linspace(0, 1, h)[:, None, None]
    a = np.array(top, float)[None, None, :]
    b = np.array(bottom, float)[None, None, :]
    g = a * (1 - t) + b * t
    return np.repeat(g, w, axis=1)


def mask_poly(pts, size=S, blur=0):
    m = Image.new("L", (size, size), 0)
    ImageDraw.Draw(m).polygon(pts, fill=255)
    if blur:
        m = m.filter(ImageFilter.GaussianBlur(blur))
    return m


def paste_color(img, mask, rgb, alpha=1.0):
    layer = Image.new("RGBA", img.size, rgb + (0,))
    a = mask.point(lambda v: int(v * alpha))
    layer.putalpha(a)
    img.alpha_composite(layer)


def paste_array(img, arr, mask):
    layer = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGB").convert("RGBA")
    layer.putalpha(mask)
    img.alpha_composite(layer)


# ------------------------------------------------------------------ background layer
def background():
    yy, xx = np.mgrid[0:S, 0:S].astype(float)
    cx, cy = S * 0.5, S * 0.5
    d = np.sqrt((xx - cx) ** 2 + (yy - cy) ** 2) / (S * 0.85)
    inner = np.array([255, 92, 140], float)
    outer = np.array([62, 22, 118], float)
    t = np.clip(d, 0, 1)[..., None] ** 0.9
    col = inner * (1 - t) + outer * t
    # sunburst rays
    ang = np.arctan2(yy - cy, xx - cx)
    rays = (np.sin(ang * 14) > 0.15).astype(float) * np.clip(1 - d * 1.1, 0, 1) * 0.16
    col = col + rays[..., None] * 255
    img = Image.fromarray(np.clip(col, 0, 255).astype(np.uint8), "RGB").convert("RGBA")
    # a few twinkles
    dr = ImageDraw.Draw(img)
    for (x, y, r) in [(0.16, 0.14, 34), (0.86, 0.2, 26), (0.12, 0.5, 20), (0.9, 0.52, 22), (0.72, 0.09, 16)]:
        dr.polygon(star_pts(x * S, y * S, r * 2.2, r * 0.6, 0, 4), fill=(255, 240, 170, 230))
    return img


# ------------------------------------------------------------------ foreground layer
def foreground():
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))

    # golden star piece above the hole, slightly tilted, with a rough uncut lump on one arm
    sx, sy = S * 0.45, S * 0.53
    rot = math.radians(-8)
    star = star_pts(sx, sy, S * 0.3, S * 0.132, rot)
    ta = math.radians(-18) + rot
    lx, ly = sx + math.cos(ta) * S * 0.285, sy + math.sin(ta) * S * 0.285
    lump = []
    rng0 = np.random.default_rng(3)
    for i in range(28):
        a = math.pi * 2 * i / 28
        r = S * (0.095 + (0.022 if i % 2 else 0) + rng0.uniform(-0.006, 0.006))
        lump.append((lx + math.cos(a) * r, ly + math.sin(a) * r * 0.9))
    shadow = mask_poly([(x + S * 0.012, y + S * 0.03) for x, y in star], blur=S * 0.014)
    paste_color(img, shadow, (40, 10, 50), 0.45)
    # the lump (raw material still being cut): rough, darker gold, outlined like the star
    lm = mask_poly(lump)
    paste_color(img, lm.filter(ImageFilter.MaxFilter(31)), (120, 40, 20), 1.0)
    paste_array(img, lin_grad(S, S, (240, 190, 80), (205, 115, 25)), lm)
    sm = mask_poly(star)
    gold = lin_grad(S, S, (255, 238, 120), (255, 150, 30))
    outline = sm.filter(ImageFilter.MaxFilter(31))
    paste_color(img, outline, (120, 40, 20), 1.0)
    paste_array(img, gold, sm)
    # inner bevel highlight
    hl = mask_poly(star_pts(sx - S * 0.012, sy - S * 0.02, S * 0.22, S * 0.092, rot), blur=12)
    paste_color(img, hl, (255, 252, 214), 0.55)
    paste_color(img, mask_poly(star_pts(sx, sy, S * 0.064, S * 0.028, rot), blur=4), (255, 255, 255), 0.8)

    # laser beam from the lower right into the lump edge
    tip = (lx + S * 0.085, ly + S * 0.045)
    src = (S * 1.08, S * 1.08)
    for width, col, a, blur in [(460, (70, 200, 255), 0.45, 90), (260, (90, 230, 255), 0.9, 30), (150, (150, 245, 255), 1.0, 10), (70, (255, 255, 255), 1.0, 4)]:
        m = Image.new("L", (S, S), 0)
        ImageDraw.Draw(m).line([src, tip], fill=255, width=width)
        ImageDraw.Draw(m).ellipse([tip[0] - width * 0.7, tip[1] - width * 0.7, tip[0] + width * 0.7, tip[1] + width * 0.7], fill=255)
        paste_color(img, m.filter(ImageFilter.GaussianBlur(blur)), col, a)
    # impact flash and sparks
    glow = Image.new("L", (S, S), 0)
    ImageDraw.Draw(glow).ellipse([tip[0] - 170, tip[1] - 170, tip[0] + 170, tip[1] + 170], fill=255)
    paste_color(img, glow.filter(ImageFilter.GaussianBlur(50)), (255, 255, 220), 0.9)
    dr = ImageDraw.Draw(img)
    rng = np.random.default_rng(7)
    for i in range(26):
        a = rng.uniform(-math.pi * 1.1, math.pi * 0.25)
        l = rng.uniform(90, 300)
        x0 = tip[0] + math.cos(a) * 40
        y0 = tip[1] + math.sin(a) * 40
        x1 = tip[0] + math.cos(a) * l
        y1 = tip[1] + math.sin(a) * l
        dr.line([(x0, y0), (x1, y1)], fill=(255, 230 - i * 3, 120, 255), width=int(rng.uniform(7, 15)))
    dr.polygon(star_pts(tip[0], tip[1], 150, 34, 0.3, 4), fill=(255, 255, 255, 255))
    return img


bg = background()
fg = foreground()
full = bg.copy()
full.alpha_composite(fg)

os.makedirs(out_dir, exist_ok=True)
full.resize((1024, 1024), Image.LANCZOS).convert("RGB").save(os.path.join(out_dir, "AppIcon.png"))
full.resize((512, 512), Image.LANCZOS).convert("RGB").save(os.path.join(out_dir, "PlayStoreIcon_512.png"))
bg.resize((1024, 1024), Image.LANCZOS).convert("RGB").save(os.path.join(out_dir, "AppIcon_Background.png"))
# adaptive foreground: launchers show the middle 66% (72 of 108 dp), so shrink the art to fit
fg_small = fg.resize((int(S * 0.78), int(S * 0.78)), Image.LANCZOS)
fg_ad = Image.new("RGBA", (S, S), (0, 0, 0, 0))
o = (S - fg_small.width) // 2
fg_ad.alpha_composite(fg_small, (o, o + int(S * 0.02)))
fg_ad.resize((1024, 1024), Image.LANCZOS).save(os.path.join(out_dir, "AppIcon_Foreground.png"))
print("ok")
