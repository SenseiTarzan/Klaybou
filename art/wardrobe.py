import math
import random

import bpy
from mathutils import Euler, Vector

from claude3d import TAU, arc, ball, box, cone, empty, finish, glow, material, ring


def shiny(name, color, metallic=0.5, roughness=0.22):
    m = material(name, color, roughness, 0, 1)
    m.node_tree.nodes["Principled BSDF"].inputs["Metallic"].default_value = metallic
    return m


def turned(o, x=0, y=0, z=0):
    o.rotation_euler = [math.radians(a) for a in (x, y, z)]
    return o


def plate(points, thickness, mat, parent, location=(0, 0, 0)):
    curve = bpy.data.curves.new("plate", "CURVE")
    curve.dimensions = "2D"
    curve.fill_mode = "BOTH"
    curve.extrude = thickness
    curve.bevel_depth = 0.012
    curve.bevel_resolution = 3
    spline = curve.splines.new("POLY")
    spline.points.add(len(points) - 1)
    for p, (x, z) in zip(spline.points, points):
        p.co = (x, z, 0, 1)
    spline.use_cyclic_u = True
    o = bpy.data.objects.new("plate", curve)
    bpy.context.collection.objects.link(o)
    curve.materials.append(mat)
    o.parent = parent
    o.location = location
    o.rotation_euler = (math.pi / 2, 0, 0)
    return o


def petals(center, radius, size, count, mat, heart, on, facing="front"):
    x, y, z = center
    parts = []
    for k in range(count):
        a = TAU * k / count
        dx, dz = radius * math.cos(a), radius * math.sin(a)
        parts.append(ball((size, size * 0.6, size) if facing == "front" else (size, size, size * 0.6), (x + dx, y, z + dz) if facing == "front" else (x + dx, y + dz, z), mat, on))
    parts.append(ball((size * 0.9,) * 3, (x, y - 0.012, z) if facing == "front" else (x, y, z + 0.012), heart, on))
    return parts


def more(hero):
    on = hero.body
    white = material("cotton", (0.92, 0.92, 0.93), 0.8)
    black = material("ebony", (0.015, 0.015, 0.02), 0.35, 0, 0.5)
    red = material("poppy", (0.72, 0.02, 0.03), 0.45, 0, 0.3)
    pink = material("candy", (0.95, 0.22, 0.45), 0.5, 0.1, 0.2)
    blue = material("ocean", (0.03, 0.20, 0.75), 0.45, 0, 0.3)
    sky = material("sky", (0.20, 0.55, 0.95), 0.45, 0, 0.3)
    green = material("leafy", (0.06, 0.42, 0.08), 0.5, 0, 0.2)
    yellow = material("sunny", (1.0, 0.62, 0.03), 0.4, 0, 0.4)
    orange = material("tangerine", (1.0, 0.28, 0.02), 0.45, 0, 0.3)
    violet = material("grape", (0.24, 0.06, 0.62), 0.5, 0, 0.3)
    brown = material("cocoa", (0.20, 0.075, 0.028), 0.6, 0, 0.2)
    straw = material("straw", (0.80, 0.52, 0.18), 0.75)
    cream = material("vanilla", (0.93, 0.80, 0.58), 0.5, 0.1, 0.2)
    gold, steel = shiny("treasure", (1.0, 0.56, 0.06)), shiny("blade", (0.62, 0.66, 0.74), 0.6)
    cyan, lime = glow("neon", (0.05, 0.75, 1.0), 1.3), glow("laser", (0.12, 1.0, 0.25), 1.8)

    worn = {}

    worn["chef"] = [cone(0.27, 0.28, 0.16, (0, 0, 0.40), white, on)] + [ball((r, r, r * 0.8), (x, y, z), white, on) for x, y, z, r in ((0, 0, 0.55, 0.38), (-0.20, 0, 0.52, 0.32), (0.20, 0, 0.52, 0.32), (0, -0.14, 0.52, 0.32), (0, 0.14, 0.52, 0.32))]

    board = turned(box((0.74, 0.74, 0.035), (0, 0, 0.475), 0.012, black, on), z=45)
    worn["grad"] = [cone(0.29, 0.27, 0.14, (0, 0, 0.395), black, on), board, ball((0.06, 0.06, 0.04), (0, 0, 0.505), gold, on), arc([(0, 0, 0.505), (0.22, -0.12, 0.51), (0.40, -0.20, 0.49), (0.41, -0.21, 0.36)], 0.012, gold, on), cone(0.035, 0.02, 0.11, (0.41, -0.21, 0.32), gold, on)]

    worn["bunny"] = []
    for side in (-1, 1):
        ear = empty("ear", (side * 0.19, 0, 0.32), on)
        ear.rotation_euler = (0, math.radians(side * 12), 0)
        worn["bunny"] += [ball((0.19, 0.11, 0.48), (0, 0, 0.19), white, ear), ball((0.10, 0.06, 0.35), (0, -0.036, 0.185), pink, ear)]

    horn = [cone(0.085 - 0.02 * k, 0.068 - 0.02 * k, 0.095, (0, -0.10 - 0.012 * k, 0.375 + 0.085 * k), gold if k % 2 else cream, on) for k in range(4)]
    mane = [ball((0.17, 0.20, 0.17), (x, y, z), m, on) for x, y, z, m in ((-0.18, 0.02, 0.36, pink), (-0.32, 0.03, 0.30, violet), (-0.42, 0.04, 0.18, sky), (0.18, 0.02, 0.36, sky), (0.32, 0.03, 0.30, pink), (0.42, 0.04, 0.18, violet))]
    worn["unicorn"] = horn + mane

    shell = ball((0.72, 0.58, 0.46), (0, 0, 0.29), red, on)
    stripes = [ball((0.30, 0.595, 0.475), (0, 0, 0.29), yellow, on)]
    blades = [turned(ball((0.34, 0.09, 0.03), (side * 0.17, 0, 0.60), m, on), x=side * 14) for side, m in ((-1, sky), (1, green))]
    worn["propeller"] = [shell, *stripes, cone(0.016, 0.016, 0.10, (0, 0, 0.555), steel, on), *blades, ball((0.075, 0.075, 0.06), (0, 0, 0.605), red, on)]

    worn["hardhat"] = [ball((0.78, 0.62, 0.54), (0, 0.01, 0.29), yellow, on), ball((0.90, 0.80, 0.07), (0, -0.05, 0.335), yellow, on), box((0.10, 0.58, 0.08), (0, 0.01, 0.525), 0.035, yellow, on), box((0.16, 0.04, 0.10), (0, -0.30, 0.42), 0.02, white, on)]

    crown = [ring(0.36, 0.035, (1.12, 0.74, 1), (0, 0, 0.345), green, on)]
    for k, mat in enumerate((pink, yellow, white, sky, pink, violet, white, yellow)):
        a = -math.pi / 2 + TAU * k / 8
        crown += petals((0.40 * math.cos(a), 0.27 * math.sin(a), 0.375), 0.062, 0.088, 5, mat, yellow if mat is not yellow else orange, on, "up" if math.sin(a) > -0.3 else "front")
    worn["flowers"] = crown

    worn["beret"] = [turned(ball((0.86, 0.72, 0.24), (0.06, 0, 0.40), red, on), y=-9), ring(0.30, 0.03, (1, 0.9, 1), (0, 0, 0.345), black, on), cone(0.022, 0.014, 0.08, (0.075, 0, 0.545), red, on)]

    worn["mohawk"] = []
    for k, mat in ((-2, pink), (-1, pink), (0, violet), (1, violet), (2, sky)):
        spike = turned(cone(0.115, 0.012, 0.36 - 0.045 * abs(k), (0, 0.115 * k, 0.45 - 0.02 * abs(k)), mat, on), x=-9 * k)
        spike.scale = (0.85, 1, 1)
        worn["mohawk"].append(spike)

    worn["horns"] = []
    for side in (-1, 1):
        worn["horns"] += [arc([(side * 0.27, 0, 0.30), (side * 0.35, 0, 0.39), (side * 0.38, 0, 0.47), (side * 0.32, 0, 0.55)], 0.055, red, on), turned(cone(0.050, 0.006, 0.11, (side * 0.30, 0, 0.585), red, on), y=-side * 34)]

    worn["sombrero"] = [ball((1.24, 0.92, 0.07), (0, 0, 0.355), straw, on), ring(0.57, 0.035, (1.04, 0.78, 1), (0, 0, 0.375), red, on), cone(0.25, 0.13, 0.28, (0, 0, 0.50), straw, on), ball((0.27, 0.27, 0.12), (0, 0, 0.635), straw, on), cone(0.258, 0.228, 0.07, (0, 0, 0.415), green, on), *[ball((0.05, 0.05, 0.05), (0.60 * math.cos(a), 0.45 * math.sin(a), 0.36), white, on) for a in (TAU * k / 14 for k in range(14))]]

    band = arc([(-0.54, 0, 0.02), (-0.58, 0, 0.46), (0, 0, 0.62), (0.58, 0, 0.46), (0.54, 0, 0.02)], 0.045, black, on)
    worn["gamer"] = [band]
    for side in (-1, 1):
        worn["gamer"] += [ball((0.20, 0.38, 0.40), (side * 0.55, -0.02, 0.06), black, on), turned(ring(0.13, 0.024, (1, 1, 1), (side * 0.63, -0.02, 0.06), cyan, on), y=90)]
    worn["gamer"] += [arc([(0.56, -0.12, -0.04), (0.55, -0.36, -0.16), (0.38, -0.43, -0.20), (0.24, -0.43, -0.20)], 0.016, black, on), ball((0.09, 0.07, 0.07), (0.22, -0.43, -0.20), cyan, on)]

    worn["sunnies"] = [box((0.94, 0.05, 0.07), (0, -0.345, 0.155), 0.02, black, on)]
    for x in (-0.23, 0.23):
        worn["sunnies"] += [box((0.37, 0.06, 0.21), (x, -0.35, 0.075), 0.05, black, on), turned(box((0.035, 0.02, 0.13), (x - 0.07, -0.385, 0.085), 0.008, white, on), y=28)]

    worn["hearts"] = [box((0.16, 0.035, 0.035), (0, -0.35, 0.09), 0.012, red, on)]
    for x in (-0.23, 0.23):
        for side in (-1, 1):
            worn["hearts"].append(turned(ball((0.19, 0.075, 0.30), (x + side * 0.055, -0.35, 0.065), pink, on), y=side * 38))
            worn["hearts"].append(turned(ball((0.125, 0.05, 0.22), (x + side * 0.045, -0.378, 0.068), red, on), y=side * 38))
        worn["hearts"].append(ball((0.035, 0.02, 0.05), (x - 0.075, -0.41, 0.12), white, on))

    worn["stereo"] = [box((0.96, 0.05, 0.07), (0, -0.345, 0.19), 0.018, white, on), box((0.13, 0.05, 0.22), (0, -0.345, 0.08), 0.018, white, on)]
    for x, mat in ((-0.24, red), (0.24, sky)):
        worn["stereo"] += [box((0.40, 0.05, 0.27), (x, -0.342, 0.075), 0.02, white, on), box((0.31, 0.04, 0.18), (x, -0.36, 0.07), 0.015, mat, on)]

    lens = turned(ring(0.155, 0.022, (1, 1, 1), (0.22, -0.355, 0.06), gold, on), x=90)
    worn["monocle"] = [lens, arc([(0.375, -0.355, 0.04), (0.46, -0.36, -0.10), (0.40, -0.35, -0.24), (0.47, -0.31, -0.32)], 0.010, gold, on), arc([(0.11, -0.335, 0.235), (0.18, -0.34, 0.28), (0.27, -0.34, 0.28), (0.34, -0.335, 0.235)], 0.022, brown, on)]

    fluff = [(0, -0.15, 0.30), (-0.16, -0.13, 0.26), (0.16, -0.13, 0.26), (-0.30, -0.08, 0.22), (0.30, -0.08, 0.22), (-0.40, 0.02, 0.17), (0.40, 0.02, 0.17), (-0.12, -0.27, 0.27), (0.12, -0.27, 0.27), (0, -0.36, 0.24), (-0.25, -0.20, 0.22), (0.25, -0.20, 0.22)]
    worn["beard"] = [ball((r, 0.15, r), (x, -0.315, z), brown, on) for x, z, r in fluff] + [ball((0.15, 0.05, 0.05), (0, -0.40, -0.13), pink, on)]

    worn["ninja"] = [box((1.045, 0.665, 0.20), (0, 0, 0.245), 0.09, black, on), box((1.045, 0.665, 0.30), (0, 0, -0.195), 0.12, black, on), box((1.05, 0.67, 0.055), (0, 0, 0.225), 0.02, red, on)]
    for lean in (18, -14):
        worn["ninja"].append(turned(box((0.30, 0.03, 0.075), (0.64, 0.10, 0.20 + lean * 0.004), 0.012, red, on), y=lean))

    worn["vr"] = [box((0.80, 0.20, 0.36), (0, -0.375, 0.075), 0.08, white, on), box((0.70, 0.04, 0.26), (0, -0.47, 0.075), 0.06, black, on), box((0.42, 0.02, 0.022), (0, -0.492, 0.12), 0.008, cyan, on), box((1.05, 0.67, 0.10), (0, 0, 0.08), 0.03, black, on)]

    knot = cone(0.075, 0.055, 0.10, (0, -0.345, -0.10), blue, on)
    tail = box((0.15, 0.05, 0.27), (0, -0.345, -0.275), 0.02, blue, on)
    worn["tie"] = [knot, tail, turned(box((0.106, 0.045, 0.106), (0, -0.345, -0.405), 0.015, blue, on), y=45)] + [turned(box((0.17, 0.055, 0.028), (0, -0.346, z), 0.008, yellow, on), y=24) for z in (-0.20, -0.30)]

    links = [(0.46 * math.cos(a), -0.36, -0.02 + 0.24 * math.sin(a)) for a in (math.pi + math.pi * k / 16 for k in range(17))]
    worn["chain"] = [turned(ring(0.034, 0.014, (1.25, 1, 1), p, gold, on), x=90 if k % 2 else 40) for k, p in enumerate(links)] + [turned(cone(0.095, 0.095, 0.035, (0, -0.385, -0.325), gold, on), x=90), ball((0.07, 0.03, 0.07), (0, -0.41, -0.325), red, on)]

    worn["medal"] = [turned(box((0.075, 0.03, 0.34), (side * 0.095, -0.335, -0.10), 0.008, m, on), y=side * 30) for side, m in ((-1, blue), (1, red))] + [turned(cone(0.125, 0.125, 0.04, (0, -0.365, -0.29), gold, on), x=90), turned(ring(0.115, 0.018, (1, 1, 1), (0, -0.385, -0.29), gold, on), x=90)] + [turned(box((0.028, 0.02, 0.13), (0, -0.392, -0.29), 0.006, yellow, on), y=a) for a in (0, 60, 120)]

    lei = []
    for k in range(20):
        a = TAU * k / 20
        mat = (pink, yellow, white, orange)[k % 4]
        lei += petals((0.54 * math.cos(a), 0.36 * math.sin(a), -0.17 - 0.09 * max(0, -math.sin(a))), 0.05, 0.075, 5, mat, yellow if mat is not yellow else red, on)
    worn["lei"] = lei

    tube = ring(0.60, 0.125, (1.02, 0.74, 1), (0, 0, -0.20), yellow, on)
    worn["buoy"] = [tube, ball((0.13, 0.12, 0.22), (-0.46, -0.44, -0.05), yellow, on), ball((0.25, 0.23, 0.23), (-0.46, -0.47, 0.09), yellow, on), ball((0.13, 0.14, 0.055), (-0.48, -0.60, 0.075), orange, on), ball((0.035, 0.03, 0.045), (-0.52, -0.575, 0.13), black, on), ball((0.035, 0.03, 0.045), (-0.42, -0.58, 0.13), black, on)]

    worn["tutu"] = [ring(0.50, 0.03, (1.03, 0.68, 1), (0, 0, -0.17), pink, on)]
    for layer, (radius, height) in enumerate(((0.62, -0.21), (0.57, -0.255))):
        for k in range(22):
            a = TAU * (k + 0.5 * layer) / 22
            frill = ball((0.23, 0.20, 0.045), (radius * math.cos(a), 0.72 * radius * math.sin(a), height), pink if layer else white, on)
            frill.rotation_euler = (0, 0, a)
            worn["tutu"].append(frill)

    worn["belt"] = [box((1.05, 0.67, 0.13), (0, 0, -0.215), 0.03, black, on), turned(cone(0.155, 0.155, 0.05, (0, -0.35, -0.215), gold, on), x=90), turned(ring(0.135, 0.022, (1, 1, 1), (0, -0.378, -0.215), gold, on), x=90), ball((0.10, 0.05, 0.10), (0, -0.385, -0.215), red, on)] + [box((0.13, 0.04, 0.105), (x, -0.345, -0.215), 0.02, gold, on) for x in (-0.27, 0.27)]

    worn["angel"], worn["bat"], worn["butterfly"] = [], [], []
    for side in (-1, 1):
        wing = empty("wing", (side * 0.37, 0.33, 0.06), on)
        for k, (length, lean) in enumerate(((0.54, 50), (0.48, 74), (0.39, 98), (0.30, 122))):
            feather = ball((0.17, 0.07, length), (side * 0.5 * length * math.sin(math.radians(lean)), 0.02 * k, 0.5 * length * math.cos(math.radians(lean)) + 0.12), white, wing)
            feather.rotation_euler = (0, math.radians(side * lean), 0)
            worn["angel"].append(feather)
        worn["angel"].append(ball((0.20, 0.09, 0.20), (side * 0.03, 0, 0.14), white, wing))

        bones = empty("bones", (side * 0.34, 0.34, 0.06), on)
        outline = [(0, -0.06), (0.03, 0.16), (0.22, 0.40), (0.30, 0.42), (0.44, 0.24), (0.52, -0.06), (0.42, -0.02), (0.34, -0.17), (0.23, -0.07), (0.12, -0.20)]
        worn["bat"].append(plate([(side * x, z) for x, z in outline], 0.012, violet, bones))
        for x, z in ((0.52, -0.06), (0.34, -0.17), (0.12, -0.20)):
            worn["bat"].append(arc([(side * 0.27, -0.02, 0.41), (side * (0.27 + (x - 0.27) * 0.35), -0.03, 0.34), (side * (0.27 + (x - 0.27) * 0.75), -0.03, z + 0.24), (side * x, -0.02, z)], 0.015, black, bones))
        worn["bat"].append(arc([(0, -0.02, -0.02), (side * 0.03, -0.03, 0.17), (side * 0.16, -0.03, 0.33), (side * 0.27, -0.02, 0.41)], 0.026, black, bones))

        for size, x, z, mat, dot in (((0.52, 0.04, 0.46), 0.26, 0.24, orange, yellow), ((0.38, 0.04, 0.34), 0.20, -0.14, pink, white)):
            worn["butterfly"] += [turned(ball((size[0] + 0.05, 0.03, size[2] + 0.05), (side * (0.33 + x), 0.36, z), black, on), y=-side * 24), turned(ball(size, (side * (0.33 + x), 0.352, z), mat, on), y=-side * 24), ball((0.11, 0.03, 0.11), (side * (0.38 + x), 0.335, z + 0.04), dot, on)]

    straps = [arc([(side * 0.34, 0.28, 0.33), (side * 0.36, 0.0, 0.355), (side * 0.36, -0.33, 0.33), (side * 0.38, -0.345, -0.05), (side * 0.44, -0.30, -0.24)], 0.034, None, on) for side in (-1, 1)]

    def strapped(mat):
        copies = []
        for strap in straps:
            o = strap.copy()
            o.data = strap.data.copy()
            o.data.materials.clear()
            o.data.materials.append(mat)
            strap.users_collection[0].objects.link(o)
            copies.append(o)
        return copies

    worn["backpack"] = strapped(green) + [box((0.98, 0.34, 0.74), (0, 0.50, 0.12), 0.14, green, on), box((0.62, 0.12, 0.30), (0, 0.70, 0.0), 0.05, orange, on), arc([(-0.12, 0.48, 0.48), (-0.10, 0.48, 0.60), (0.10, 0.48, 0.60), (0.12, 0.48, 0.48)], 0.028, orange, on)] + [cone(0.10, 0.10, 0.26, (side * 0.58, 0.42, 0.0), sky, on) for side in (-1, 1)]
    worn["jetpack"] = strapped(black)
    for side in (-1, 1):
        x = side * 0.40
        worn["jetpack"] += [cone(0.19, 0.19, 0.62, (x, 0.50, 0.10), steel, on), ball((0.38, 0.38, 0.36), (x, 0.50, 0.41), red, on), cone(0.20, 0.12, 0.12, (x, 0.50, -0.26), black, on), cone(0.02, 0.12, 0.30, (x, 0.50, -0.45), glow("thrust", (1.0, 0.42, 0.03), 2.0), on), cone(0.01, 0.065, 0.20, (x, 0.47, -0.41), glow("core", (1.0, 0.85, 0.30), 2.4), on)]
    for strap in straps:
        strap.hide_render = True
        strap.hide_viewport = True

    def held(name, tilt=0):
        grip = empty(name, (0.31, -0.13, 0), hero.arms[1])
        grip.rotation_euler = (0, math.radians(tilt), 0)
        return grip

    hand = held("sword", -8)
    worn["sword"] = [cone(0.032, 0.032, 0.20, (0, 0, 0), brown, hand), ball((0.085,) * 3, (0, 0, -0.12), gold, hand), box((0.28, 0.075, 0.06), (0, 0, 0.11), 0.02, gold, hand), box((0.105, 0.035, 0.36), (0, 0, 0.31), 0.012, steel, hand), turned(box((0.075, 0.034, 0.075), (0, 0, 0.49), 0.010, steel, hand), y=45)]
    hand = held("wand", -8)
    worn["wand"] = [cone(0.026, 0.020, 0.40, (0, 0, 0.07), violet, hand)] + [turned(cone(0.075, 0.004, 0.13, (0.085 * math.sin(a), 0, 0.34 + 0.085 * math.cos(a)), yellow, hand), y=math.degrees(a)) for a in (TAU * k / 5 for k in range(5))] + [ball((0.17, 0.09, 0.17), (0, 0, 0.34), yellow, hand)]
    hand = held("saber", -8)
    worn["saber"] = [cone(0.040, 0.040, 0.24, (0, 0, 0), steel, hand), cone(0.046, 0.046, 0.045, (0, 0, 0.05), black, hand), cone(0.046, 0.046, 0.045, (0, 0, -0.07), black, hand), cone(0.034, 0.034, 0.42, (0, 0, 0.33), lime, hand), ball((0.068, 0.068, 0.068), (0, 0, 0.54), lime, hand)]
    hand = held("pickaxe", -10)
    worn["pickaxe"] = [cone(0.030, 0.030, 0.54, (0, 0, 0.11), brown, hand), box((0.13, 0.10, 0.10), (0, 0, 0.34), 0.02, sky, hand)]
    for side in (-1, 1):
        worn["pickaxe"] += [turned(box((0.17, 0.08, 0.085), (side * 0.11, 0, 0.325), 0.02, sky, hand), y=side * 18), turned(box((0.12, 0.06, 0.065), (side * 0.205, 0, 0.27), 0.015, sky, hand), y=side * 46)]
    hand = held("pad")
    hand.location.x = 0.25
    worn["pad"] = [box((0.36, 0.09, 0.19), (0, -0.07, 0.05), 0.044, black, hand)] + [turned(ball((0.13, 0.10, 0.22), (side * 0.155, -0.07, -0.02), black, hand), y=-side * 16) for side in (-1, 1)] + [box((0.085, 0.03, 0.026), (-0.10, -0.122, 0.075), 0.006, white, hand), box((0.026, 0.03, 0.085), (-0.10, -0.122, 0.075), 0.006, white, hand)] + [ball((0.034, 0.03, 0.034), (0.10 + dx, -0.122, 0.075 + dz), m, hand) for dx, dz, m in ((0.032, 0, red), (-0.032, 0, sky), (0, 0.032, yellow), (0, -0.032, green))]
    hand = held("balloon", -14)
    worn["balloon"] = [arc([(0, 0, -0.04), (0.03, 0, 0.09), (-0.04, 0, 0.18), (-0.03, 0, 0.27)], 0.007, white, hand), ball((0.31, 0.31, 0.36), (-0.03, 0, 0.455), red, hand), cone(0.035, 0.012, 0.05, (-0.03, 0, 0.27), red, hand), turned(ball((0.04, 0.03, 0.10), (-0.095, -0.135, 0.52), white, hand), y=24)]
    hand = held("cone", -10)
    worn["cone"] = [cone(0.018, 0.105, 0.28, (0, 0, 0.05), straw, hand), ball((0.24, 0.24, 0.22), (0, 0, 0.24), pink, hand), ball((0.20, 0.20, 0.19), (0, 0, 0.38), cream, hand), ball((0.075,) * 3, (0, -0.01, 0.49), red, hand)]
    hand = held("mug", -6)
    handle = turned(ring(0.062, 0.018, (1, 1, 1), (0.125, 0, 0.06), white, hand), x=90)
    worn["mug"] = [cone(0.105, 0.115, 0.22, (0, 0, 0.06), white, hand), cone(0.10, 0.10, 0.012, (0, 0, 0.168), brown, hand), handle, ball((0.075, 0.03, 0.075), (-0.02, -0.108, 0.06), red, hand)]

    locks = material("locks", (0.13, 0.045, 0.016), 0.55, 0, 0.35)
    worn["jungle"] = [ball((1.07, 0.72, 0.36), (0, 0.04, 0.235), locks, on)]
    for side in (-1, 1):
        for y, low, out in ((-0.22, 0.06, 0.545), (-0.09, 0.09, 0.56), (0.06, 0.08, 0.56), (0.20, -0.20, 0.555), (0.31, -0.28, 0.50)):
            worn["jungle"].append(arc([(side * 0.05, y * 0.6, 0.39), (side * 0.42, y, 0.42), (side * 0.54, y * 1.1, 0.26), (side * out, y * 1.1, low + 0.12), (side * (out + 0.015), y * 1.1, low)], 0.072, locks, on))
        for x, drop in ((0.13, 0.25), (0.27, 0.215), (0.40, 0.15)):
            worn["jungle"].append(arc([(side * 0.02, -0.08, 0.40), (side * x * 0.7, -0.29, 0.39), (side * x, -0.345, 0.30), (side * (x + 0.05), -0.33, drop)], 0.050, locks, on))
    worn["jungle"] += [arc([(x, 0.10, 0.39), (x * 1.1, 0.37, 0.31), (x * 1.15, 0.40, 0.0), (x * 1.1, 0.37, -0.29)], 0.085, locks, on) for x in (-0.36, -0.18, 0, 0.18, 0.36)]

    fur, spot = material("fur", (0.86, 0.42, 0.075), 0.8), material("spot", (0.09, 0.03, 0.012), 0.8)
    worn["loincloth"] = [box((1.06, 0.68, 0.14), (0, 0, -0.225), 0.06, fur, on)]
    for x, lean, long in ((-0.25, 12, 0.15), (-0.13, 6, 0.24), (0, -2, 0.20), (0.13, -5, 0.27), (0.25, -12, 0.16)):
        worn["loincloth"].append(turned(box((0.145, 0.055, long), (x, -0.35, -0.21 - long / 2), 0.027, fur, on), y=lean))
    worn["loincloth"] += [ball((size, 0.02, size * 0.8), (x, y, z), spot, on) for x, y, z, size in ((-0.43, -0.341, -0.20, 0.065), (-0.34, -0.341, -0.25, 0.05), (-0.255, -0.379, -0.245, 0.06), (-0.14, -0.379, -0.29, 0.065), (-0.135, -0.379, -0.40, 0.05), (0.0, -0.379, -0.24, 0.06), (0.01, -0.379, -0.35, 0.055), (0.13, -0.379, -0.30, 0.065), (0.145, -0.379, -0.42, 0.055), (0.25, -0.379, -0.25, 0.055), (0.36, -0.341, -0.20, 0.065), (0.45, -0.341, -0.255, 0.045))]
    worn["loincloth"] += [ball((0.02, size, size * 0.8), (side * 0.531, y, z), spot, on) for side in (-1, 1) for y, z, size in ((-0.20, -0.25, 0.065), (-0.06, -0.20, 0.075), (0.09, -0.25, 0.06), (0.21, -0.205, 0.07))]

    hand = held("vine", -6)
    stem, foliage = material("stem", (0.10, 0.20, 0.035), 0.65), material("foliage", (0.09, 0.50, 0.07), 0.5, 0, 0.3)
    worn["vine"] = [arc([(0.05, 0, -0.30), (-0.04, 0, -0.14), (0.02, 0, 0.0), (0.05, 0, 0.20), (-0.05, 0, 0.36), (0.03, 0, 0.56)], 0.030, stem, hand), arc([(0.05, 0, -0.30), (0.10, 0, -0.38), (0.17, 0, -0.33), (0.13, 0, -0.27)], 0.020, stem, hand)]
    worn["vine"] += [turned(ball((0.17, 0.035, 0.085), (x + 0.075 * side, -0.02, z), foliage, hand), y=-side * 28) for side, x, z in ((1, 0.02, 0.17), (-1, 0.0, 0.29), (1, -0.02, 0.41), (-1, 0.01, 0.52), (-1, 0.0, -0.20))]

    wool, fleece = material("wool", (0.060, 0.046, 0.040), 0.75, 0, 0.1), material("fleece", (0.88, 0.84, 0.76), 0.9)
    dice = random.Random(3)

    def curl(place, normal, size, mat):
        o = ring(size, size * 0.52, (1, dice.uniform(0.7, 1), 1), place, mat, on)
        o.rotation_euler = (Vector(normal).to_track_quat("Z", "Y") @ Euler((dice.uniform(-0.5, 0.5), dice.uniform(-0.5, 0.5), dice.uniform(0, TAU))).to_quaternion()).to_euler()
        return o

    worn["lambskin"] = [cone(0.29, 0.25, 0.22, (0, 0, 0.435), wool, on), ball((0.50, 0.50, 0.15), (0, 0, 0.545), wool, on)]
    for k in range(210):
        a, rise = k * 2.39996 + dice.uniform(-0.12, 0.12), (k + 0.5) / 210
        if rise < 0.72:
            z, r, up = 0.345 + 0.21 * rise / 0.72, 0.29 - 0.04 * rise / 0.72, 0.15
        else:
            r = 0.25 * math.sqrt((1 - rise) / 0.28)
            z, up = 0.545 + 0.075 * math.sqrt(max(1 - (r / 0.25) ** 2, 0)), 2.5 - 7 * r
        worn["lambskin"].append(curl((r * math.cos(a), r * math.sin(a), z), (math.cos(a), math.sin(a), up), dice.uniform(0.022, 0.034), wool))

    linen, thread, hide = material("flax", (0.90, 0.88, 0.82), 0.8), material("thread", (0.62, 0.012, 0.025), 0.6), material("hide", (0.16, 0.055, 0.022), 0.6, 0, 0.2)

    def stitch(size, place, mat, parent=on):
        return turned(box((size, 0.02, size), place, 0.004, mat, parent), y=45)

    def tuft(x, y, z):
        return [ball((dice.uniform(0.042, 0.070),) * 3, (x + dice.uniform(-0.012, 0.012), y + dice.uniform(-0.010, 0.010), z + dice.uniform(-0.014, 0.014)), fleece, on) for _ in range(2)]

    worn["folkshirt"] = [box((1.035, 0.655, 0.235), (0, 0, -0.245), 0.09, linen, on), box((1.045, 0.665, 0.070), (0, 0, -0.262), 0.025, thread, on), box((0.62, 0.02, 0.016), (0, -0.327, -0.327), 0.006, thread, on)]
    worn["folkshirt"] += [stitch(0.036, (0.11 * k, -0.334, -0.262), yellow) for k in range(-2, 3)] + [stitch(0.032, (0.055 + 0.11 * k, -0.334, -0.262), linen) for k in range(-3, 3)]
    for side in (-1, 1):
        worn["folkshirt"] += [box((0.022, 0.02, 0.10), (side * 0.035, -0.327, -0.180), 0.006, thread, on), stitch(0.040, (side * 0.105, -0.327, -0.180), thread), stitch(0.028, (side * 0.175, -0.327, -0.180), blue)]
        worn["folkshirt"].append(box((0.25, 0.70, 0.245), (side * 0.415, 0, -0.240), 0.07, hide, on))
        for k in range(9):
            worn["folkshirt"] += tuft(side * 0.285, -0.338, -0.135 - 0.026 * k)
        for k in range(15):
            worn["folkshirt"] += tuft(side * (0.30 + 0.0165 * min(k, 13)), -0.338, -0.350)
        for k in range(16):
            worn["folkshirt"] += tuft(side * 0.525, -0.32 + 0.042 * k, -0.350)
        worn["folkshirt"] += petals((side * 0.415, -0.350, -0.235), 0.030, 0.040, 5, thread, yellow, on)

        arm = hero.arms[0 if side < 0 else 1]
        worn["folkshirt"] += [ball((0.34, 0.29, 0.29), (side * 0.10, 0, 0), linen, arm), box((0.050, 0.225, 0.225), (side * 0.235, 0, 0), 0.02, thread, arm)]
        worn["folkshirt"] += [stitch(0.030, (side * 0.235, -0.113, z), yellow, arm) for z in (-0.055, 0, 0.055)]
        worn["folkshirt"] += [stitch(size, (side * 0.10, -0.142, z), mat, arm) for size, z, mat in ((0.050, 0, thread), (0.030, 0.060, blue), (0.030, -0.060, blue))]
    worn["folkshirt"].append(box((0.98, 0.10, 0.245), (0, 0.302, -0.240), 0.045, hide, on))
    for k in range(25):
        worn["folkshirt"] += tuft(-0.50 + 0.042 * k, 0.345, -0.350)

    hand = held("moldova", -22)
    hand.location.x = 0.27
    worn["moldova"] = [cone(0.018, 0.018, 0.76, (0, 0, 0.17), brown, hand), ball((0.055,) * 3, (0, 0, 0.56), gold, hand)]

    stripe, tall, top = 0.084, 0.185, 0.525

    def ripple(x):
        return -0.024 * math.sin(TAU * x / 0.24) * min(x / 0.08, 1)

    for k, mat in enumerate((blue, yellow, red)):
        mesh = bpy.data.meshes.new("stripe")
        xs = [0.012 + stripe * (k + j / 10) for j in range(11)]
        mesh.from_pydata([(x, ripple(x), z) for x in xs for z in (top - tall, top)], [], [(2 * j, 2 * j + 2, 2 * j + 3, 2 * j + 1) for j in range(10)])
        o = bpy.data.objects.new("stripe", mesh)
        bpy.context.collection.objects.link(o)
        solid = o.modifiers.new("solid", "SOLIDIFY")
        solid.thickness = 0.012
        worn["moldova"].append(finish(o, mat, hand))
    x, z = 0.012 + 1.5 * stripe, top - tall / 2
    front = ripple(x) - 0.012
    worn["moldova"] += [ball((0.034, 0.016, 0.085), (x, front, z), brown, hand), ball((0.026, 0.018, 0.026), (x - 0.004, front, z + 0.052), brown, hand)]
    worn["moldova"] += [turned(ball((0.024, 0.014, 0.080), (x + side * 0.029, front, z + 0.004), brown, hand), y=-side * 24) for side in (-1, 1)]
    worn["moldova"] += [box((0.036, 0.012, 0.022), (x, front - 0.010, z + 0.009), 0.003, red, hand), box((0.036, 0.012, 0.022), (x, front - 0.010, z - 0.013), 0.003, blue, hand), ball((0.014, 0.012, 0.016), (x, front - 0.018, z), gold, hand)]
    return worn
