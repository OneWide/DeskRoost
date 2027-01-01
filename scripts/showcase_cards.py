"""Compose high-contrast README showcase cards from docs/images screenshots.

Crops the native Windows 7 frame off dialog captures and places them on a
DeskRoost-palette twilight backdrop with soft shadows and crisp rounded corners.
Keeps zero baked-in prose so both README.md and README.zh-CN.md share the assets.

Run from the repository root:
    python scripts/showcase_cards.py
"""

from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter

IMAGES = Path(__file__).resolve().parent.parent / "docs" / "images"

# Exact client area inside the captured Windows 7 Aero window borders.
DIALOG_INSET = (3, 26, 3, 3)

# DeskRoost night-sky palette matching scripts/brand.mjs social.png.
SKY_TOP = (22, 20, 44)
SKY_MID = (42, 31, 69)
SKY_BOT = (89, 54, 96)
GOLD = (255, 212, 119)
MINT = (153, 255, 236)
CREAM = (255, 244, 200)
LAVENDER = (152, 124, 173)
BORDER = (118, 95, 152, 150)


def lerp_rgb(c1, c2, t):
    return tuple(int(round(a + (b - a) * t)) for a, b in zip(c1, c2))


def make_backdrop(width, height, seed=17, glow_centers=()):
    bg = Image.new("RGBA", (width, height), SKY_TOP + (255,))
    px = bg.load()
    # Smooth twilight vertical gradient
    for y in range(height):
        t = y / max(1, height - 1)
        if t < 0.58:
            col = lerp_rgb(SKY_TOP, SKY_MID, t / 0.58)
        else:
            col = lerp_rgb(SKY_MID, SKY_BOT, (t - 0.58) / 0.42)
        col_a = col + (255,)
        for x in range(width):
            px[x, y] = col_a

    # Subtle radial color glows behind featured cards
    glow = Image.new("RGBA", (width, height), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    for cx, cy, r, rgb, alpha in glow_centers:
        gd.ellipse((cx - r, cy - r, cx + r, cy + r), fill=rgb + (alpha,))
    glow = glow.filter(ImageFilter.GaussianBlur(radius=90))
    bg = Image.alpha_composite(bg, glow)

    # Deterministic pixel stars on a crisp 4px grid matching brand.mjs vibe
    rng = seed
    def rand(n):
        nonlocal rng
        rng = (rng * 1664525 + 1013904223) & 0xFFFFFFFF
        return (rng * n) >> 32

    sd = ImageDraw.Draw(bg)
    star_colors = [
        (152, 124, 173, 120),
        (98, 86, 148, 110),
        (248, 179, 149, 105),
        (153, 255, 236, 95),
    ]
    for i in range(95):
        x = rand(width // 4) * 4
        y = rand(height // 4) * 4
        sd.rectangle((x, y, x + 3, y + 3), fill=star_colors[i % len(star_colors)])

    # A few cross sparkles near the edges
    sparkles = [
        (36, 36, MINT, 3),
        (width - 44, 40, GOLD, 3),
        (60, height - 40, GOLD, 2),
        (width - 56, height - 38, MINT, 2),
        (width // 2, 26, CREAM, 2),
    ]
    for sx, sy, rgb, size in sparkles:
        s = 3
        sd.rectangle((sx, sy - size * s, sx + s - 1, sy + (size + 1) * s - 1), fill=rgb + (210,))
        sd.rectangle((sx - size * s, sy, sx + (size + 1) * s - 1, sy + s - 1), fill=rgb + (210,))
        sd.rectangle((sx, sy, sx + s - 1, sy + s - 1), fill=(255, 253, 226, 240))

    return bg


def crop_dialog(name):
    im = Image.open(IMAGES / name).convert("RGBA")
    l, t, r, b = DIALOG_INSET
    return im.crop((l, t, im.width - r, im.height - b))


def round_and_shadow(card, radius=14, shadow_alpha=155, shadow_blur=24, shadow_offset=(0, 14)):
    w, h = card.size
    mask = Image.new("L", (w, h), 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, w - 1, h - 1), radius=radius, fill=255)

    rounded = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    rounded.paste(card, (0, 0), mask)

    # Crisp subtle frame around the rounded window
    border = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    ImageDraw.Draw(border).rounded_rectangle((0, 0, w - 1, h - 1), radius=radius, outline=BORDER, width=2)
    rounded = Image.alpha_composite(rounded, border)

    pad = shadow_blur * 2 + max(abs(shadow_offset[0]), abs(shadow_offset[1]))
    layer = Image.new("RGBA", (w + pad * 2, h + pad * 2), (0, 0, 0, 0))
    sx = pad + shadow_offset[0]
    sy = pad + shadow_offset[1]
    shadow_shape = Image.new("RGBA", (w, h), (8, 6, 18, shadow_alpha))
    layer.paste(shadow_shape, (sx, sy), mask)
    layer = layer.filter(ImageFilter.GaussianBlur(radius=shadow_blur))
    layer.alpha_composite(rounded, (pad, pad))
    return layer, pad


def draw_pixel_arrow(canvas, cx, cy):
    d = ImageDraw.Draw(canvas)
    s = 4
    # Dotted shaft
    for i in range(-4, 1):
        x = cx + i * s * 2
        d.rectangle((x - s, cy - s // 2, x + s - 1, cy + s // 2 + 1), fill=LAVENDER + (210,))
    # Crisp chevron head
    for dy in range(-3, 4):
        x = cx + (5 - abs(dy)) * s
        y = cy + dy * s
        d.rectangle((x, y, x + s * 2 - 1, y + s - 1), fill=GOLD + (245,))


def build_pair_card(left_name, right_name, out_name, target_h=540, gap=76, arrow=False, seed=17):
    left = crop_dialog(left_name)
    right = crop_dialog(right_name)

    def scale_to_h(im, h):
        w = round(im.width * h / im.height)
        return im.resize((w, h), Image.Resampling.LANCZOS)

    left = scale_to_h(left, target_h)
    right = scale_to_h(right, target_h)

    pad_x = 56
    pad_y = 52
    cw = pad_x * 2 + left.width + gap + right.width
    ch = pad_y * 2 + target_h

    bg = make_backdrop(
        cw,
        ch,
        seed=seed,
        glow_centers=[
            (pad_x + left.width // 2, ch // 2, 340, (98, 72, 168), 85),
            (pad_x + left.width + gap + right.width // 2, ch // 2, 340, (232, 126, 134), 70),
        ],
    )

    l_layer, l_pad = round_and_shadow(left, radius=14)
    r_layer, r_pad = round_and_shadow(right, radius=14)

    lx = pad_x
    rx = pad_x + left.width + gap
    bg.alpha_composite(l_layer, (lx - l_pad, pad_y - l_pad))
    bg.alpha_composite(r_layer, (rx - r_pad, pad_y - r_pad))

    if arrow:
        draw_pixel_arrow(bg, lx + left.width + gap // 2 - 4, pad_y + target_h // 2)

    out_path = IMAGES / out_name
    bg.convert("RGB").save(out_path, optimize=True)
    print(f"Saved {out_path} ({bg.width}x{bg.height})")


def build_desktop_modes(out_name="showcase-modes.png"):
    cw, ch = 1548, 620
    bg = make_backdrop(
        cw,
        ch,
        seed=41,
        glow_centers=[
            (432, 312, 370, (245, 165, 125), 72),
            (1165, 310, 330, (82, 200, 206), 64),
        ],
    )

    # Left: Daylight room at exact native 3x pixel size (768x492), zero resampling
    room = Image.open(IMAGES / "Agents.png").convert("RGBA")
    room_w, room_h = room.size
    room_shadow = Image.new("RGBA", room.size, (10, 7, 20, 125))
    room_layer = Image.new("RGBA", (room_w + 80, room_h + 80), (0, 0, 0, 0))
    room_layer.paste(room_shadow, (40, 52), room.getchannel("A"))
    room_layer = room_layer.filter(ImageFilter.GaussianBlur(radius=16))
    room_layer.alpha_composite(room, (40, 40))
    bg.alpha_composite(room_layer, (48 - 40, (ch - room_h) // 2 - 40 - 4))

    # Right: Minimal dark editor window mockup with PartnerMini floating at bottom-right
    ed_w, ed_h = 628, 474
    editor = Image.new("RGBA", (ed_w, ed_h), (24, 24, 37, 255))
    ed = ImageDraw.Draw(editor)
    # Title bar
    ed.rectangle((0, 0, ed_w, 36), fill=(32, 32, 49, 255))
    for i, dot in enumerate([(243, 139, 168), (249, 226, 175), (166, 227, 161)]):
        cx = 22 + i * 22
        ed.ellipse((cx - 5, 13, cx + 5, 23), fill=dot + (235,))
    # Active tab pill
    ed.rounded_rectangle((96, 8, 228, 36), radius=6, fill=(24, 24, 37, 255))
    ed.rectangle((114, 19, 208, 24), fill=(137, 180, 250, 170))
    # Inactive tab bar hint
    ed.rectangle((246, 19, 318, 24), fill=(108, 112, 134, 110))
    # Sidebar rail
    ed.rectangle((0, 36, 48, ed_h), fill=(18, 18, 29, 255))
    for i in range(4):
        y = 58 + i * 38
        col = (203, 166, 247, 160) if i == 0 else (88, 91, 112, 120)
        ed.rounded_rectangle((14, y, 34, y + 20), radius=4, fill=col)

    # Abstract syntax-highlighted code lines (no fake unreadable text)
    lines = [
        [(74, 48, (203, 166, 247)), (132, 86, (137, 180, 250)), (228, 34, (148, 226, 213))],
        [(74, 36, (137, 180, 250)), (120, 110, (166, 227, 161)), (240, 58, (249, 226, 175))],
        [],
        [(74, 62, (203, 166, 247)), (146, 98, (245, 194, 231)), (254, 40, (250, 179, 135))],
        [(98, 44, (137, 180, 250)), (152, 132, (205, 214, 244))],
        [(98, 72, (166, 227, 161)), (180, 64, (249, 226, 175)), (254, 88, (137, 180, 250))],
        [(98, 52, (148, 226, 213)), (160, 96, (205, 214, 244))],
        [(98, 86, (203, 166, 247)), (194, 52, (250, 179, 135))],
        [(74, 18, (147, 153, 178))],
        [],
        [(74, 58, (137, 180, 250)), (142, 74, (249, 226, 175))],
        [(98, 128, (166, 227, 161)), (236, 46, (148, 226, 213))],
        [(98, 84, (205, 214, 244)), (192, 66, (245, 194, 231))],
        [(98, 60, (250, 179, 135)), (168, 92, (137, 180, 250))],
        [(74, 18, (147, 153, 178))],
        [],
        [(74, 44, (108, 112, 134)), (128, 118, (108, 112, 134))],
        [(74, 80, (203, 166, 247)), (164, 54, (166, 227, 161))],
        [(74, 110, (137, 180, 250))],
    ]
    for idx, segs in enumerate(lines):
        y = 62 + idx * 20
        ed.rectangle((56, y, 64, y + 7), fill=(88, 91, 112, 110))
        for x, lw, col in segs:
            ed.rounded_rectangle((x, y, x + lw, y + 7), radius=3, fill=col + (185,))

    # Subtle status bar at bottom
    ed.rectangle((0, ed_h - 24, ed_w, ed_h), fill=(30, 30, 46, 255))
    ed.rectangle((14, ed_h - 15, 78, ed_h - 9), fill=(137, 180, 250, 165))
    ed.rectangle((92, ed_h - 15, 154, ed_h - 9), fill=(166, 227, 161, 145))

    ed_layer, ed_pad = round_and_shadow(editor, radius=14)
    ed_x = cw - ed_w - 58
    ed_y = (ch - ed_h) // 2
    bg.alpha_composite(ed_layer, (ed_x - ed_pad, ed_y - ed_pad))

    # Float PartnerMini at exact 2x integer pixel scale (432 -> 144 -> 288)
    mini = Image.open(IMAGES / "PartnerMini.png").convert("RGBA")
    mini_1x = mini.resize((mini.width // 3, mini.height // 3), Image.Resampling.NEAREST)
    mini_resized = mini_1x.resize((mini_1x.width * 2, mini_1x.height * 2), Image.Resampling.NEAREST)
    mini_size = mini_resized.width
    mini_shadow = Image.new("RGBA", mini_resized.size, (6, 4, 14, 165))
    mini_layer = Image.new("RGBA", (mini_size + 72, mini_size + 72), (0, 0, 0, 0))
    mini_layer.paste(mini_shadow, (36, 48), mini_resized.getchannel("A"))
    mini_layer = mini_layer.filter(ImageFilter.GaussianBlur(radius=14))
    mini_layer.alpha_composite(mini_resized, (36, 36))
    bg.alpha_composite(mini_layer, (ed_x + ed_w - mini_size - 4 - 36, ed_y + ed_h - mini_size - 16 - 36))

    out_path = IMAGES / out_name
    bg.convert("RGB").save(out_path, optimize=True)
    print(f"Saved {out_path} ({bg.width}x{bg.height})")


if __name__ == "__main__":
    build_pair_card("Recovery.png", "Reviving.png", "showcase-recovery.png", arrow=True, seed=23)
    build_pair_card("Cast.png", "Awards.png", "showcase-windows.png", arrow=False, seed=31)
    samples = IMAGES.parents[1] / "desktop" / ".checks"
    if all((samples / name).exists() for name in ("Recovery.en.png", "Reviving.en.png", "Cast.en.png", "Awards.en.png")):
        build_pair_card(samples / "Recovery.en.png", samples / "Reviving.en.png", "showcase-recovery-en.png", arrow=True, seed=23)
        build_pair_card(samples / "Cast.en.png", samples / "Awards.en.png", "showcase-windows-en.png", arrow=False, seed=31)
    build_desktop_modes("showcase-modes.png")
