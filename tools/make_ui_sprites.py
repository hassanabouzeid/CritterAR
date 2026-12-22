#!/usr/bin/env python3
"""Generates CritterAR's UI sprites (original artwork, drawn with cairo).

Design system
  * Glass   - dark translucent circle with a thin light rim: secondary actions.
  * Primary - warm orange gradient (Bulkbot's colour): the main action of each mode.
  * Icons   - white line icons, 2.5 px stroke at 64 px design size, drawn on a 256 px canvas.
  * Pill    - rounded bar for BOARD/LAND and the hint banner.

Usage: python3 tools/make_ui_sprites.py [output_dir]
Default output: CritterAR-Unity/Assets/CritterAR/Art/UI
"""

import math
import os
import sys

import cairocffi as cairo

S = 256  # canvas size for round sprites
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(
    os.path.dirname(__file__), "..", "CritterAR-Unity", "Assets", "CritterAR", "Art", "UI")
os.makedirs(OUT, exist_ok=True)

# v0.6 retro palette: red primary buttons, navy glass, yellow rims (red/blue/white/yellow/black).
ORANGE_TOP = (0.94, 0.32, 0.27)     # (kept name) primary = red gradient
ORANGE_BOTTOM = (0.72, 0.09, 0.09)
NAVY_TOP = (0.16, 0.27, 0.55)
NAVY_BOTTOM = (0.05, 0.10, 0.27)
YELLOW = (0.98, 0.79, 0.13)


def surface(w=S, h=S):
    surf = cairo.ImageSurface(cairo.FORMAT_ARGB32, w, h)
    return surf, cairo.Context(surf)


def save(surf, name):
    surf.write_to_png(os.path.join(OUT, name + ".png"))


# ----------------------------------------------------------------------------- backgrounds

def circle_glass():
    surf, c = surface()
    r = S / 2 - 6
    c.arc(S / 2, S / 2, r, 0, 2 * math.pi)
    g = cairo.LinearGradient(0, 0, 0, S)
    g.add_color_stop_rgba(0, *NAVY_TOP, 0.82)
    g.add_color_stop_rgba(1, *NAVY_BOTTOM, 0.82)
    c.set_source(g)
    c.fill_preserve()
    c.set_line_width(6)
    c.set_source_rgba(*YELLOW, 0.75)
    c.stroke()
    # soft top highlight
    c.arc(S / 2, S / 2, r - 10, math.pi * 1.1, math.pi * 1.9)
    c.set_line_width(6)
    c.set_line_cap(cairo.LINE_CAP_ROUND)
    c.set_source_rgba(1, 1, 1, 0.12)
    c.stroke()
    save(surf, "btn_glass")


def circle_primary():
    surf, c = surface()
    r = S / 2 - 6
    c.arc(S / 2, S / 2, r, 0, 2 * math.pi)
    g = cairo.LinearGradient(0, 0, 0, S)
    g.add_color_stop_rgb(0, *ORANGE_TOP)
    g.add_color_stop_rgb(1, *ORANGE_BOTTOM)
    c.set_source(g)
    c.fill_preserve()
    c.set_line_width(5)
    c.set_source_rgba(1, 1, 1, 0.55)
    c.stroke()
    c.arc(S / 2, S / 2, r - 12, math.pi * 1.1, math.pi * 1.9)
    c.set_line_width(8)
    c.set_line_cap(cairo.LINE_CAP_ROUND)
    c.set_source_rgba(1, 1, 1, 0.25)
    c.stroke()
    save(surf, "btn_primary")


def cooldown_ring():
    """White disc used as a radial 'Filled' image over a button while it reloads."""
    surf, c = surface()
    c.arc(S / 2, S / 2, S / 2 - 6, 0, 2 * math.pi)
    c.set_source_rgba(0, 0, 0, 0.55)
    c.fill()
    save(surf, "cooldown")


def pill(name, primary):
    w, h = 640, 180
    surf, c = surface(w, h)
    r = h / 2 - 6
    c.new_path()
    c.arc(h / 2, h / 2, r, math.pi / 2, 3 * math.pi / 2)
    c.arc(w - h / 2, h / 2, r, -math.pi / 2, math.pi / 2)
    c.close_path()
    g = cairo.LinearGradient(0, 0, 0, h)
    if primary:
        g.add_color_stop_rgb(0, *ORANGE_TOP)
        g.add_color_stop_rgb(1, *ORANGE_BOTTOM)
    else:
        g.add_color_stop_rgba(0, *NAVY_TOP, 0.85)
        g.add_color_stop_rgba(1, *NAVY_BOTTOM, 0.85)
    c.set_source(g)
    c.fill_preserve()
    c.set_line_width(5)
    c.set_source_rgba(*((1, 1, 1, 0.55) if primary else (*YELLOW, 0.7)))
    c.stroke()
    save(surf, name)


def joystick():
    surf, c = surface(384, 384)
    cx = cy = 192
    c.arc(cx, cy, 180, 0, 2 * math.pi)
    g = cairo.RadialGradient(cx, cy, 60, cx, cy, 182)
    g.add_color_stop_rgba(0, 1, 1, 1, 0.04)
    g.add_color_stop_rgba(1, 1, 1, 1, 0.14)
    c.set_source(g)
    c.fill_preserve()
    c.set_line_width(5)
    c.set_source_rgba(1, 1, 1, 0.35)
    c.stroke()
    # direction ticks
    c.set_source_rgba(1, 1, 1, 0.45)
    for k in range(4):
        a = k * math.pi / 2
        x, y = cx + math.cos(a) * 150, cy + math.sin(a) * 150
        c.save()
        c.translate(x, y)
        c.rotate(a)
        c.move_to(8, 0)
        c.line_to(-8, -12)
        c.line_to(-8, 12)
        c.close_path()
        c.fill()
        c.restore()
    save(surf, "joystick_base")

    surf, c = surface(192, 192)
    c.arc(96, 96, 86, 0, 2 * math.pi)
    g = cairo.RadialGradient(76, 70, 10, 96, 96, 90)
    g.add_color_stop_rgba(0, 1, 1, 1, 0.95)
    g.add_color_stop_rgba(1, 0.80, 0.84, 0.90, 0.85)
    c.set_source(g)
    c.fill_preserve()
    c.set_line_width(4)
    c.set_source_rgba(0, 0, 0, 0.15)
    c.stroke()
    save(surf, "joystick_knob")


# ----------------------------------------------------------------------------- icons

def icon(name, draw):
    """Draws a white line icon on a 64-unit grid, scaled into the 256 canvas."""
    surf, c = surface()
    c.scale(S / 64, S / 64)
    c.set_source_rgb(1, 1, 1)
    c.set_line_width(4.2)
    c.set_line_cap(cairo.LINE_CAP_ROUND)
    c.set_line_join(cairo.LINE_JOIN_ROUND)
    draw(c)
    save(surf, "icon_" + name)


def arrow_up(c, y0=46, y1=18):
    c.move_to(32, y0); c.line_to(32, y1); c.stroke()
    c.move_to(21, y1 + 11); c.line_to(32, y1); c.line_to(43, y1 + 11); c.stroke()


def d_jump(c):
    arrow_up(c, 40, 14)
    c.move_to(16, 50); c.curve_to(24, 44, 40, 44, 48, 50); c.stroke()


def d_run(c):
    for dx in (0, 12):
        c.move_to(20 + dx, 18); c.line_to(32 + dx, 32); c.line_to(20 + dx, 46); c.stroke()


def d_bump(c):
    # impact burst
    for k in range(8):
        a = k * math.pi / 4
        r0, r1 = (9, 22) if k % 2 == 0 else (12, 17)
        c.move_to(32 + math.cos(a) * r0, 32 + math.sin(a) * r0)
        c.line_to(32 + math.cos(a) * r1, 32 + math.sin(a) * r1)
        c.stroke()
    c.arc(32, 32, 4, 0, 2 * math.pi); c.fill()


def d_rocket(c):
    c.save()
    c.translate(32, 32); c.rotate(math.radians(45))
    # body
    c.move_to(0, -22); c.curve_to(7, -14, 7, 4, 6, 12); c.line_to(-6, 12); c.curve_to(-7, 4, -7, -14, 0, -22)
    c.close_path(); c.stroke()
    # fins
    c.move_to(-6, 4); c.line_to(-12, 14); c.line_to(-6, 12); c.stroke()
    c.move_to(6, 4); c.line_to(12, 14); c.line_to(6, 12); c.stroke()
    # window + flame
    c.arc(0, -6, 3, 0, 2 * math.pi); c.stroke()
    c.move_to(-3, 16); c.line_to(0, 23); c.line_to(3, 16); c.stroke()
    c.restore()


def d_shield(c):
    c.move_to(32, 12); c.line_to(48, 18); c.curve_to(48, 34, 42, 46, 32, 52)
    c.curve_to(22, 46, 16, 34, 16, 18); c.close_path(); c.stroke()
    c.move_to(25, 32); c.line_to(30, 37); c.line_to(40, 26); c.stroke()


def d_roll(c):
    c.arc(32, 32, 16, math.radians(-60), math.radians(240)); c.stroke()
    a = math.radians(-60)
    x, y = 32 + math.cos(a) * 16, 32 + math.sin(a) * 16
    c.move_to(x - 9, y - 2); c.line_to(x, y); c.line_to(x - 2, y + 9); c.stroke()


def d_up(c):
    c.move_to(18, 38); c.line_to(32, 24); c.line_to(46, 38); c.stroke()


def d_down(c):
    c.move_to(18, 26); c.line_to(32, 40); c.line_to(46, 26); c.stroke()


def d_boost(c):
    for dx in (-10, 2, 14):
        c.move_to(18 + dx, 20); c.line_to(28 + dx, 32); c.line_to(18 + dx, 44); c.stroke()


def d_board(c):
    # arrow rising into a tub shape
    c.move_to(14, 40); c.curve_to(16, 52, 48, 52, 50, 40); c.line_to(14, 40); c.stroke()
    arrow_up(c, 36, 12)


def d_land(c):
    c.move_to(32, 12); c.line_to(32, 38); c.stroke()
    c.move_to(21, 27); c.line_to(32, 38); c.line_to(43, 27); c.stroke()
    c.move_to(14, 50); c.line_to(50, 50); c.stroke()


def d_camera(c):
    c.move_to(14, 22); c.line_to(23, 22); c.line_to(27, 16); c.line_to(37, 16); c.line_to(41, 22); c.line_to(50, 22)
    c.line_to(50, 48); c.line_to(14, 48); c.close_path(); c.stroke()
    c.arc(32, 34, 8, 0, 2 * math.pi); c.stroke()


def d_crates(c):
    for x, y in ((14, 32), (32, 32), (23, 14)):
        c.rectangle(x, y, 18, 18); c.stroke()


def d_refresh(c):
    c.arc(32, 32, 16, math.radians(200), math.radians(340)); c.stroke()
    c.arc(32, 32, 16, math.radians(20), math.radians(160)); c.stroke()
    for a in (340, 160):
        r = math.radians(a)
        x, y = 32 + math.cos(r) * 16, 32 + math.sin(r) * 16
        t = r + math.pi / 2
        c.move_to(x + math.cos(t - 2.4) * 8, y + math.sin(t - 2.4) * 8)
        c.line_to(x, y)
        c.line_to(x + math.cos(t + 2.4) * 8, y + math.sin(t + 2.4) * 8)
        c.stroke()


def d_scan(c):
    for (x, y, dx, dy) in ((14, 14, 1, 1), (50, 14, -1, 1), (14, 50, 1, -1), (50, 50, -1, -1)):
        c.move_to(x, y + 10 * dy); c.line_to(x, y); c.line_to(x + 10 * dx, y); c.stroke()
    c.move_to(18, 32); c.line_to(46, 32); c.stroke()


def d_place(c):
    c.move_to(32, 52); c.curve_to(20, 38, 18, 32, 18, 26)
    c.arc(32, 26, 14, math.pi, 0)
    c.curve_to(46, 32, 44, 38, 32, 52); c.close_path(); c.stroke()
    c.arc(32, 26, 5, 0, 2 * math.pi); c.stroke()


ICONS = {
    "jump": d_jump, "run": d_run, "bump": d_bump, "rocket": d_rocket, "shield": d_shield,
    "roll": d_roll, "up": d_up, "down": d_down, "boost": d_boost, "board": d_board,
    "land": d_land, "camera": d_camera, "crates": d_crates, "refresh": d_refresh,
    "scan": d_scan, "place": d_place,
}

if __name__ == "__main__":
    circle_glass()
    circle_primary()
    cooldown_ring()
    pill("pill_glass", False)
    pill("pill_primary", True)
    joystick()
    for n, d in ICONS.items():
        icon(n, d)
    print(f"Wrote {len(ICONS) + 7} sprites to {os.path.abspath(OUT)}")
