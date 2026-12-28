import math
import os
import random
import sys

import bpy
from mathutils import Vector

sys.path.append(os.path.dirname(os.path.abspath(__file__)))

TAU = 2 * math.pi
FLOOR = -0.52
ROPE = (0.53, -0.10, 2.25)
LENGTHS = {"enter": 22, "raise": 9, "wave": 32, "happy": 30, "work": 48, "talk": 40, "sleep": 48, "wake": 48, "sigma": 108, "swing": 96, "hora": 96, "flip": 48, "confetti": 60, "trophy": 60, "lift": 72, "groove": 48, "disco": 48, "rave": 48, "robot": 48, "party": 48}


def material(name, color, roughness, subsurface=0.0, coat=0.0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    shader = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    shader.inputs["Base Color"].default_value = (*color, 1)
    shader.inputs["Roughness"].default_value = roughness
    shader.inputs["Subsurface Weight"].default_value = subsurface
    shader.inputs["Subsurface Radius"].default_value = (0.12, 0.05, 0.03)
    shader.inputs["Coat Weight"].default_value = coat
    return m


def glow(name, color, strength):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    shader = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    shader.inputs["Base Color"].default_value = (*color, 1)
    shader.inputs["Emission Color"].default_value = (*color, 1)
    shader.inputs["Emission Strength"].default_value = strength
    return m


def cone(bottom, top, height, location, mat, parent):
    bpy.ops.mesh.primitive_cone_add(vertices=64, radius1=bottom, radius2=top, depth=height)
    o = bpy.context.object
    o.location = location
    return finish(o, mat, parent)


def ring(major, minor, scale, location, mat, parent):
    bpy.ops.mesh.primitive_torus_add(major_radius=major, minor_radius=minor, major_segments=72, minor_segments=20)
    o = bpy.context.object
    o.scale = scale
    o.location = location
    return finish(o, mat, parent)


def empty(name, location, parent=None):
    o = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(o)
    o.location = location
    o.parent = parent
    return o


def finish(o, mat, parent):
    o.data.materials.append(mat)
    for p in o.data.polygons:
        p.use_smooth = True
    o.parent = parent
    return o


def box(size, location, bevel, mat, parent):
    bpy.ops.mesh.primitive_cube_add(size=1)
    o = bpy.context.object
    o.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    o.location = location
    mod = o.modifiers.new("bevel", "BEVEL")
    mod.width = bevel
    mod.segments = 10
    return finish(o, mat, parent)


def ball(size, location, mat, parent):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=48, ring_count=24, radius=0.5)
    o = bpy.context.object
    o.scale = size
    o.location = location
    return finish(o, mat, parent)


def arc(points, thickness, mat, parent):
    curve = bpy.data.curves.new("arc", "CURVE")
    curve.dimensions = "3D"
    curve.bevel_depth = thickness
    curve.bevel_resolution = 8
    curve.use_fill_caps = True
    spline = curve.splines.new("NURBS")
    spline.points.add(len(points) - 1)
    for p, co in zip(spline.points, points):
        p.co = (*co, 1)
    spline.use_endpoint_u = True
    spline.order_u = 4
    o = bpy.data.objects.new("arc", curve)
    bpy.context.collection.objects.link(o)
    curve.materials.append(mat)
    o.parent = parent
    return o


class Character:
    def __init__(self):
        clay = material("clay", (0.72, 0.20, 0.095), 0.42, 0.18, 0.25)
        ink = material("ink", (0.012, 0.010, 0.010), 0.12, 0, 1)
        shine = material("shine", (1, 1, 1), 0.3)
        cheek = material("cheek", (0.80, 0.13, 0.10), 0.6, 0.2)
        shell = material("shell", (0.86, 0.84, 0.78), 0.3, 0, 0.5)

        self.root = empty("root", (0, 0, FLOOR))
        self.body = empty("body", (0, 0, 0.52), self.root)
        box((1.0, 0.62, 0.66), (0, 0, 0), 0.17, clay, self.body)

        self.legs = []
        for x in (-0.36, -0.15, 0.15, 0.36):
            hip = empty("hip", (x, 0, 0.26), self.root)
            box((0.13, 0.17, 0.30), (0, 0, -0.11), 0.055, clay, hip)
            self.legs.append(hip)

        self.arms = []
        for side in (-1, 1):
            shoulder = empty("shoulder", (side * 0.49, -0.04, -0.01), self.body)
            box((0.42, 0.20, 0.20), (side * 0.13, 0, 0), 0.09, clay, shoulder)
            self.arms.append(shoulder)

        self.eyes, self.smiles = [], []
        for x in (-0.22, 0.22):
            eye = empty("eye", (x, -0.315, 0.06), self.body)
            ball((0.125, 0.07, 0.215), (0, 0, 0), ink, eye)
            ball((0.042, 0.03, 0.055), (-0.022, -0.033, 0.05), shine, eye)
            self.eyes.append(eye)
            smile = arc([(x - 0.085, -0.325, 0.03), (x - 0.05, -0.33, 0.11), (x + 0.05, -0.33, 0.11), (x + 0.085, -0.325, 0.03)], 0.024, ink, self.body)
            self.smiles.append(smile)
            ball((0.13, 0.03, 0.07), (x * 1.65, -0.305, -0.10), cheek, self.body)

        self.headset = [
            arc([(-0.52, 0, 0.02), (-0.56, 0, 0.44), (0, 0, 0.60), (0.56, 0, 0.44), (0.52, 0, 0.02)], 0.032, shell, self.body),
            ball((0.13, 0.30, 0.30), (-0.52, -0.02, 0.06), shell, self.body),
            ball((0.13, 0.30, 0.30), (0.52, -0.02, 0.06), shell, self.body),
            arc([(-0.54, -0.10, -0.02), (-0.54, -0.36, -0.16), (-0.36, -0.42, -0.19), (-0.20, -0.42, -0.19)], 0.016, shell, self.body),
            ball((0.09, 0.07, 0.07), (-0.18, -0.42, -0.19), ink, self.body),
        ]
        self.props = {"headset": self.headset, "headphones": self.headphones(), "shades": self.shades(), "sticks": self.sticks(), "visor": self.visor(), "hat": self.hat()}
        self.boss()
        self.prizes()
        self.liana()
        self.wardrobe()
        self.bed = empty("bed", (0, 0, FLOOR + 0.09))
        self.furniture()

    def wardrobe(self):
        from wardrobe import more
        gold = material("crown", (1.0, 0.56, 0.06), 0.22, 0, 1)
        gold.node_tree.nodes["Principled BSDF"].inputs["Metallic"].default_value = 0.5
        ruby = material("ruby", (0.80, 0.01, 0.06), 0.15, 0, 1)
        denim = material("denim", (0.03, 0.10, 0.42), 0.6)
        peak = material("peak", (0.85, 0.86, 0.90), 0.5)
        satin = material("satin", (0.62, 0.01, 0.05), 0.3, 0, 0.6)
        rim = material("rim", (0.03, 0.02, 0.02), 0.2, 0, 1)
        hair = material("hair", (0.055, 0.022, 0.010), 0.5, 0, 0.3)

        crown = [cone(0.245, 0.27, 0.13, (0, 0, 0.385), gold, self.body)]
        for k in range(6):
            a = TAU * k / 6 - math.pi / 2
            x, y = 0.225 * math.cos(a), 0.225 * math.sin(a)
            crown.append(cone(0.085, 0.012, 0.13, (x, y, 0.505), gold, self.body))
            crown.append(ball((0.065, 0.065, 0.065), (1.04 * x, 1.04 * y, 0.575), ruby, self.body))
            crown.append(ball((0.06, 0.06, 0.06), (1.13 * x, 1.13 * y, 0.385), ruby, self.body))

        dome = ball((0.78, 0.60, 0.50), (0, 0.02, 0.31), denim, self.body)
        brim = ball((0.62, 0.52, 0.075), (0, -0.36, 0.335), peak, self.body)
        brim.rotation_euler = (math.radians(12), 0, 0)
        cap = [dome, brim, ball((0.075, 0.075, 0.05), (0, 0.02, 0.56), peak, self.body)]

        bow = [box((0.085, 0.09, 0.10), (0, -0.345, -0.215), 0.03, satin, self.body)]
        for side in (-1, 1):
            wing = cone(0.115, 0.035, 0.18, (side * 0.115, -0.345, -0.215), satin, self.body)
            wing.rotation_euler = (0, math.radians(-90 * side), 0)
            wing.scale = (1, 0.45, 1)
            bow.append(wing)

        glasses = [arc([(-0.075, -0.36, 0.09), (-0.03, -0.375, 0.12), (0.03, -0.375, 0.12), (0.075, -0.36, 0.09)], 0.018, rim, self.body)]
        for side in (-1, 1):
            bpy.ops.mesh.primitive_torus_add(major_radius=0.15, minor_radius=0.021, major_segments=64, minor_segments=16)
            ring = bpy.context.object
            ring.location = (side * 0.22, -0.36, 0.06)
            ring.rotation_euler = (math.pi / 2, 0, 0)
            glasses.append(finish(ring, rim, self.body))
            glasses.append(arc([(side * 0.36, -0.355, 0.08), (side * 0.46, -0.34, 0.09), (side * 0.52, -0.22, 0.09), (side * 0.52, -0.08, 0.09)], 0.018, rim, self.body))

        moustache = []
        for side in (-1, 1):
            moustache.append(ball((0.20, 0.09, 0.105), (side * 0.075, -0.33, -0.10), hair, self.body))
            moustache.append(arc([(side * 0.10, -0.335, -0.115), (side * 0.20, -0.34, -0.13), (side * 0.27, -0.34, -0.075), (side * 0.26, -0.34, -0.015)], 0.026, hair, self.body))

        self.worn = {"crown": crown, "cap": cap, "bow": bow, "glasses": glasses, "moustache": moustache, **self.extras(), **more(self)}
        for parts in self.worn.values():
            for part in parts:
                part.hide_render = True

    def extras(self):
        on = self.body
        black = material("felt", (0.02, 0.02, 0.025), 0.55, 0, 0.2)
        crimson = material("crimson", (0.70, 0.015, 0.03), 0.6)
        snow = material("snow", (0.92, 0.92, 0.94), 0.9)
        teal = material("teal", (0.02, 0.36, 0.38), 0.85)
        leather = material("leather", (0.26, 0.10, 0.035), 0.55, 0, 0.2)
        dark = material("dark", (0.10, 0.035, 0.012), 0.5)
        violet = material("violet", (0.16, 0.05, 0.50), 0.6)
        star = glow("star", (1.0, 0.72, 0.10), 0.7)
        iron = material("iron", (0.42, 0.45, 0.50), 0.25, 0, 0.6)
        brass = material("brass", (0.85, 0.48, 0.08), 0.25, 0, 0.8)
        ivory = material("ivory", (0.86, 0.78, 0.60), 0.4, 0, 0.4)
        blush = material("blush", (0.95, 0.35, 0.42), 0.6)
        nose = material("nose", (0.85, 0.01, 0.02), 0.12, 0, 1)

        tophat = [cone(0.37, 0.37, 0.035, (0, 0, 0.345), black, on), cone(0.225, 0.25, 0.27, (0, 0, 0.495), black, on), cone(0.236, 0.241, 0.06, (0, 0, 0.40), crimson, on)]

        santa = [ring(0.27, 0.062, (1, 0.92, 1), (0, 0, 0.36), snow, on)]
        tip = [((0, 0, 0.45), 0.255, 0.17, 0.20, 6), ((0.05, 0, 0.58), 0.175, 0.09, 0.14, 28), ((0.135, 0, 0.635), 0.095, 0.05, 0.12, 72)]
        for location, low, high, height, lean in tip:
            piece = cone(low, high, height, location, crimson, on)
            piece.rotation_euler = (0, math.radians(lean), 0)
            santa.append(piece)
        santa.append(ball((0.14, 0.14, 0.14), (0.225, 0, 0.62), snow, on))

        beanie = [ball((0.84, 0.64, 0.50), (0, 0, 0.30), teal, on), ring(0.40, 0.045, (1, 0.78, 1.25), (0, 0, 0.355), snow, on), ball((0.16, 0.16, 0.16), (0, 0, 0.58), snow, on)]

        cowboy = [ball((0.96, 0.70, 0.07), (0, 0, 0.35), leather, on), box((0.44, 0.38, 0.27), (0, 0, 0.47), 0.10, leather, on), box((0.46, 0.40, 0.055), (0, 0, 0.385), 0.024, dark, on)]

        wizard = [cone(0.39, 0.37, 0.03, (0, 0, 0.345), violet, on), cone(0.25, 0.10, 0.22, (0, 0, 0.465), violet, on), cone(0.255, 0.235, 0.045, (0, 0, 0.38), brass, on)]
        point = cone(0.103, 0.012, 0.14, (0.03, 0, 0.625), violet, on)
        point.rotation_euler = (0, math.radians(26), 0)
        wizard.append(point)
        for x, z in ((-0.10, 0.47), (0.08, 0.50), (0.0, 0.57)):
            wizard.append(ball((0.045, 0.045, 0.045), (x, -0.245 + (z - 0.36) * 0.62, z), star, on))

        viking = [ball((0.74, 0.60, 0.50), (0, 0, 0.29), iron, on), ring(0.345, 0.030, (1, 0.82, 1.1), (0, 0, 0.35), brass, on), box((0.06, 0.60, 0.05), (0, 0, 0.535), 0.02, brass, on)]
        for side in (-1, 1):
            viking.append(arc([(side * 0.32, 0, 0.40), (side * 0.47, 0, 0.40), (side * 0.53, 0, 0.50), (side * 0.50, 0, 0.58)], 0.05, ivory, on))
            viking.append(ball((0.10, 0.10, 0.13), (side * 0.50, 0, 0.585), ivory, on))

        catears = []
        for side in (-1, 1):
            for size, forward, mat in ((0.15, 0, black), (0.095, -0.075, blush)):
                ear = cone(size, 0.012, size * 1.75, (side * 0.31, forward, 0.315 + size * 0.80), mat, on)
                ear.scale = (1, 0.62, 1)
                ear.rotation_euler = (0, math.radians(side * 10), 0)
                catears.append(ear)

        halo = [ring(0.21, 0.027, (1, 1, 1), (0, 0, 0.57), glow("holy", (1.0, 0.78, 0.22), 1.1), on)]

        eyepatch = [ball((0.23, 0.07, 0.24), (0.22, -0.325, 0.07), black, on), arc([(-0.50, -0.20, 0.30), (-0.30, -0.33, 0.24), (0.15, -0.335, 0.13), (0.34, -0.33, 0.04), (0.51, -0.20, -0.02)], 0.017, black, on)]

        clown = [ball((0.17, 0.17, 0.17), (0, -0.36, -0.03), nose, on)]

        scarf = [ring(0.50, 0.075, (1.06, 0.70, 0.9), (0, 0, -0.21), crimson, on), box((0.15, 0.07, 0.27), (0.27, -0.40, -0.335), 0.03, crimson, on), box((0.155, 0.075, 0.045), (0.27, -0.40, -0.39), 0.015, snow, on), ball((0.17, 0.12, 0.15), (0.27, -0.385, -0.215), crimson, on)]

        cloak = box((1.22, 0.05, 0.72), (0, 0.36, -0.16), 0.024, crimson, on)
        cloak.rotation_euler = (math.radians(-9), 0, 0)
        cape = [cloak]
        for side in (-1, 1):
            cape.append(arc([(side * 0.50, 0.30, 0.22), (side * 0.53, 0.0, 0.24), (side * 0.46, -0.30, 0.20), (side * 0.10, -0.335, -0.20)], 0.032, crimson, on))
        cape.append(ball((0.12, 0.06, 0.12), (0, -0.34, -0.225), brass, on))

        return {"tophat": tophat, "santa": santa, "beanie": beanie, "cowboy": cowboy, "wizard": wizard, "viking": viking, "catears": catears, "halo": halo, "eyepatch": eyepatch, "clown": clown, "scarf": scarf, "cape": cape}

    def isolate(self, layer):
        for name in [n for n in self.worn if n != layer]:
            if all(part.hide_render for part in self.worn[name]):
                for part in self.worn.pop(name):
                    bpy.data.objects.remove(part)
        if layer == "clay":
            mask = glow("mask", (1, 1, 1), 1)
            kept = [o for o in bpy.data.objects if o.type == "MESH" and o.active_material and o.active_material.name == "clay"]
            for o in kept:
                o.data.materials[0] = mask
        else:
            kept = self.worn[layer]
            for o in kept:
                o.hide_render = False
        for o in bpy.data.objects:
            if o.type in ("MESH", "CURVE", "FONT") and o not in kept:
                o.is_holdout = True

    def prizes(self):
        gold = material("gold", (1.0, 0.56, 0.06), 0.22, 0, 1)
        gold.node_tree.nodes["Principled BSDF"].inputs["Metallic"].default_value = 0.55
        base = material("base", (0.05, 0.03, 0.03), 0.3, 0, 0.6)
        self.trophy = empty("trophy", (0, -0.05, 0), self.body)
        self.trophy_parts = [
            box((0.34, 0.26, 0.10), (0, 0, 0.05), 0.02, base, self.trophy),
            cone(0.10, 0.045, 0.12, (0, 0, 0.15), gold, self.trophy),
            cone(0.07, 0.24, 0.28, (0, 0, 0.33), gold, self.trophy),
            cone(0.255, 0.255, 0.04, (0, 0, 0.48), gold, self.trophy),
        ]
        for side in (-1, 1):
            self.trophy_parts.append(arc([(side * 0.19, 0, 0.45), (side * 0.40, 0, 0.47), (side * 0.38, 0, 0.27), (side * 0.12, 0, 0.26)], 0.026, gold, self.trophy))

        steel = material("bar", (0.55, 0.57, 0.62), 0.25, 0, 0.6)
        self.barbell = empty("barbell", (0, 0, 0))
        self.barbell_parts = [cone(0.032, 0.032, 1.72, (0, 0, 0), steel, self.barbell)]
        for x, radius, color in ((0.70, 0.25, (0.62, 0.02, 0.03)), (0.80, 0.19, (0.03, 0.12, 0.62))):
            plate = material("plate", color, 0.4, 0, 0.5)
            for side in (-1, 1):
                self.barbell_parts.append(cone(radius, radius, 0.085, (side * x, 0, 0), plate, self.barbell))
        for part in self.barbell_parts:
            part.rotation_euler = (0, math.pi / 2, 0)

        dice = random.Random(7)
        colors = [(1.0, 0.60, 0.03), (0.05, 0.42, 1.0), (0.95, 0.08, 0.35), (0.10, 0.75, 0.30), (0.55, 0.20, 0.95)]
        inks = [material("paper", c, 0.5) for c in colors]
        self.confetti = []
        for k in range(84):
            bit = box((0.075, 0.012, 0.05), (0, 0, 0), 0.004, inks[k % 5], None)
            side = -1 if k % 2 else 1
            self.confetti.append((bit, side, dice.uniform(0.6, 3.6), dice.uniform(2.3, 4.1), dice.uniform(-0.5, 0.35), [dice.uniform(-14, 14) for _ in range(3)], dice.uniform(0, 5)))

    def liana(self):
        stem = material("liana", (0.10, 0.20, 0.035), 0.65)
        leaf = material("leaf", (0.09, 0.50, 0.07), 0.5, 0, 0.3)
        self.rope = empty("rope", ROPE)
        self.rope_parts = [arc([(0.02 * math.sin(2.1 * k), 0, -0.32 * k) for k in range(8)] + [(0.05, 0, -2.42), (0.0, 0, -2.50)], 0.038, stem, self.rope)]
        for k in range(8):
            side = -1 if k % 2 else 1
            blade = ball((0.20, 0.04, 0.10), (0.095 * side, -0.02, -0.72 - 0.23 * k), leaf, self.rope)
            blade.rotation_euler = (0, math.radians(-side * 28), 0)
            self.rope_parts.append(blade)

    def hang(self, rope=None, sway=0.0):
        for part in self.rope_parts:
            part.hide_render = rope is None
        if rope is None:
            return
        angle = math.radians(sway)
        self.rope.location = (ROPE[0], ROPE[1], ROPE[2] + rope)
        self.rope.rotation_euler = (0, angle, 0)
        across, down = self.root.location.x - ROPE[0], self.root.location.z - ROPE[2]
        self.root.location.x = ROPE[0] + across * math.cos(angle) + down * math.sin(angle)
        self.root.location.z = ROPE[2] - across * math.sin(angle) + down * math.cos(angle)
        self.root.rotation_euler.y = angle

    def celebrate(self, trophy=0.0, barbell=None, burst=None):
        self.trophy.scale = (max(trophy, 0.001),) * 3
        self.trophy.location.z = 0.36
        for part in self.trophy_parts:
            part.hide_render = trophy < 0.02
        for part in self.barbell_parts:
            part.hide_render = barbell is None
        if barbell is not None:
            self.barbell.location = barbell[:3]
            self.barbell.rotation_euler = (0, math.radians(barbell[3]), 0)
        for bit, side, across, upward, depth, turns, phase in self.confetti:
            age = -1 if burst is None else burst - 0.02 * phase
            bit.hide_render = age <= 0
            if age <= 0:
                continue
            drag = (1 - math.exp(-2.2 * age)) / 2.2
            z = -0.45 + upward * drag * 1.15 - 0.62 * age * age
            bit.location = (side * (1.02 - across * drag) + 0.05 * math.sin(6 * age + phase), depth, z)
            bit.rotation_euler = [turn * age + phase for turn in turns]
            bit.hide_render = z < -0.62

    def boss(self):
        cloth = material("cloth", (0.012, 0.013, 0.02), 0.55, 0, 0.1)
        shirt = material("shirt", (0.9, 0.9, 0.92), 0.6)
        tie = material("tie", (0.55, 0.01, 0.02), 0.35, 0, 0.4)
        black = material("black", (0.004, 0.004, 0.006), 0.05, 0, 1)
        glint = glow("glint", (1, 1, 1), 2.5)

        self.suit = empty("suit", (0, 0, -0.33), self.body)
        self.suit_parts = [box((1.05, 0.67, 0.30), (0, 0, 0.13), 0.13, cloth, self.suit)]
        for size, location, mat in (((0.26, 0.03, 0.22), (0, -0.33, 0.165), shirt), ((0.085, 0.03, 0.20), (0, -0.345, 0.15), tie)):
            self.suit_parts.append(box(size, location, 0.012, mat, self.suit))
        for side in (-1, 1):
            lapel = box((0.10, 0.04, 0.27), (side * 0.12, -0.345, 0.155), 0.015, cloth, self.suit)
            lapel.rotation_euler = (0, math.radians(side * 24), 0)
            self.suit_parts.append(lapel)

        self.specs = empty("specs", (0, 0, 0), self.body)
        self.specs_parts = [box((0.94, 0.05, 0.06), (0, -0.35, 0.16), 0.02, black, self.specs)]
        for x in (-0.23, 0.23):
            self.specs_parts.append(box((0.38, 0.06, 0.20), (x, -0.355, 0.08), 0.028, black, self.specs))
        self.flash = box((0.05, 0.02, 0.17), (0, -0.39, 0.08), 0.008, glint, self.specs)
        self.flash.rotation_euler = (0, math.radians(22), 0)
        self.brow = arc([(0.10, -0.33, 0.24), (0.18, -0.335, 0.285), (0.28, -0.335, 0.285), (0.36, -0.33, 0.23)], 0.026, black, self.body)

    def swagger(self, suit=0.0, specs=None, flash=None, brow=False):
        self.suit.scale = (1, 1, max(suit, 0.001))
        for part in self.suit_parts:
            part.hide_render = suit < 0.02
        self.specs.location = (0, 0, specs or 0)
        for part in self.specs_parts:
            part.hide_render = specs is None
        self.flash.hide_render = flash is None
        self.flash.location.x = -0.38 + 0.76 * (flash or 0)
        self.brow.hide_render = not brow

    def furniture(self):
        wood = material("wood", (0.33, 0.13, 0.045), 0.45, 0, 0.3)
        linen = material("linen", (0.88, 0.86, 0.80), 0.8)
        quilt = material("quilt", (0.10, 0.20, 0.62), 0.75)
        fold = material("fold", (0.62, 0.74, 0.95), 0.8)
        self.bed_parts = [
            box((1.62, 0.12, 0.98), (0, 0.62, 0.47), 0.055, wood, self.bed),
            box((1.62, 0.12, 0.40), (0, -0.70, 0.20), 0.055, wood, self.bed),
            box((1.50, 1.26, 0.26), (0, -0.04, 0.17), 0.08, linen, self.bed),
            box((1.12, 0.34, 0.46), (0, 0.42, 0.52), 0.15, linen, self.bed),
        ]
        self.quilt = empty("quilt", (0, -0.62, 0.20), self.bed)
        self.bed_parts.append(box((1.54, 0.84, 0.36), (0, 0.42, 0.13), 0.13, quilt, self.quilt))
        self.bed_parts.append(box((1.55, 0.20, 0.38), (0, 0.76, 0.135), 0.09, fold, self.quilt))
        white = glow("white", (0.75, 0.86, 1.0), 1.0)
        self.letters = []
        for _ in range(3):
            data = bpy.data.curves.new("z", "FONT")
            data.body = "Z"
            data.size = 1
            data.extrude = 0.10
            data.bevel_depth = 0.035
            data.align_x = data.align_y = "CENTER"
            data.materials.append(white)
            o = bpy.data.objects.new("z", data)
            bpy.context.collection.objects.link(o)
            self.letters.append(o)

    def rest(self, bed=0.0, open_quilt=0.0, snore=None):
        self.bed.scale = (max(0.92 * bed, 0.001),) * 3
        self.quilt.scale = (1, 1 - 0.45 * open_quilt, 1 - 0.25 * open_quilt)
        for part in self.bed_parts:
            part.hide_render = bed <= 0.01
        for k, letter in enumerate(self.letters):
            letter.hide_render = snore is None
            if snore is None:
                continue
            life = (snore + k / 3) % 1
            letter.location = (0.50 + 0.30 * life + 0.05 * math.sin(TAU * life), 0.1, 0.34 + 0.26 * life)
            size = 0.40 * math.sin(math.pi * life) ** 0.6 * (0.6 + 0.6 * life)
            letter.scale = (max(size, 0.001),) * 3
            letter.rotation_euler = (math.radians(80), math.radians(12 * math.sin(TAU * life)), math.radians(-16))

    def headphones(self):
        teal = material("teal", (0.02, 0.35, 0.75), 0.3, 0, 0.6)
        return [
            arc([(-0.54, 0, 0.02), (-0.58, 0, 0.46), (0, 0, 0.64), (0.58, 0, 0.46), (0.54, 0, 0.02)], 0.05, teal, self.body),
            ball((0.20, 0.40, 0.42), (-0.54, -0.02, 0.08), teal, self.body),
            ball((0.20, 0.40, 0.42), (0.54, -0.02, 0.08), teal, self.body),
        ]

    def shades(self):
        frame = material("frame", (1.0, 0.62, 0.05), 0.25, 0, 1)
        lens = material("lens", (0.10, 0.01, 0.16), 0.08, 0, 1)
        parts = [box((0.20, 0.05, 0.05), (0, -0.35, 0.12), 0.02, frame, self.body)]
        for x in (-0.23, 0.23):
            parts.append(box((0.41, 0.06, 0.29), (x, -0.345, 0.07), 0.028, frame, self.body))
            parts.append(box((0.32, 0.04, 0.20), (x, -0.375, 0.07), 0.018, lens, self.body))
        return parts

    def sticks(self):
        parts = []
        for arm, side, color in zip(self.arms, (-1, 1), ((0.05, 1.0, 0.25), (1.0, 0.08, 0.65))):
            parts.append(box((0.09, 0.09, 0.62), (side * 0.32, -0.08, 0.16), 0.043, glow("stick", color, 1.6), arm))
        return parts

    def visor(self):
        cyan = glow("cyan", (0.04, 0.75, 1.0), 1.4)
        steel = material("steel", (0.30, 0.33, 0.38), 0.25, 0, 0.6)
        return [
            box((0.92, 0.10, 0.30), (0, -0.31, 0.07), 0.045, steel, self.body),
            box((0.78, 0.06, 0.13), (0, -0.355, 0.07), 0.028, cyan, self.body),
            box((0.045, 0.045, 0.24), (0, 0, 0.42), 0.02, steel, self.body),
            ball((0.13, 0.13, 0.13), (0, 0, 0.57), cyan, self.body),
        ]

    def hat(self):
        blue = material("blue", (0.05, 0.22, 0.85), 0.4, 0, 0.4)
        yellow = material("yellow", (1.0, 0.68, 0.04), 0.4, 0, 0.4)
        base, parts = 0.31, []
        radii = [0.27, 0.205, 0.14, 0.075, 0.01]
        for k in range(4):
            parts.append(cone(radii[k], radii[k + 1], 0.085, (0, 0, base + 0.0425 + 0.085 * k), blue if k % 2 == 0 else yellow, self.body))
        parts.append(ball((0.15, 0.15, 0.15), (0, 0, base + 0.36), yellow, self.body))
        return parts

    def pose(self, lift=0.0, squash=1.0, scale=1.0, tilt=0.0, turn=0.0, left=0.0, right=0.0, eyes=1.0, smile=False, prop=None, blind=False, tuck=0.0, bob=0.0, reach=1.0, slide=0.0, spin=0.0, depth=0.0, recline=0.0, bed=0.0, open_quilt=0.0, snore=None, suit=0.0, specs=None, flash=None, brow=False, flip=0.0, trophy=0.0, barbell=None, burst=None, rope=None, sway=0.0, kick=0.0):
        self.celebrate(trophy, barbell, burst)
        self.rest(bed, open_quilt, snore)
        self.swagger(suit, specs, flash, brow)
        wide = scale / math.sqrt(squash)
        self.root.location = (slide, depth, FLOOR + lift)
        self.root.rotation_euler = (math.radians(flip), 0, math.radians(spin))
        if flip:
            middle = 0.48 * scale
            self.root.location.y += middle * math.sin(math.radians(flip))
            self.root.location.z += middle * (1 - math.cos(math.radians(flip)))
        self.root.scale = (wide, wide, scale * squash)
        self.hang(rope, sway)
        self.body.location = (0, 0, 0.52 + bob)
        self.body.rotation_euler = (-math.radians(recline), math.radians(tilt), math.radians(turn))
        self.arms[0].rotation_euler = (0, math.radians(left), 0)
        self.arms[0].scale = (reach, 1, 1)
        self.arms[1].rotation_euler = (0, -math.radians(right), 0)
        for hip, side in zip(self.legs, (-1, -0.5, 0.5, 1)):
            hip.rotation_euler = (math.radians(-max(kick * side, 0)), math.radians(-side * tuck), 0)
        for eye in self.eyes:
            eye.scale = (1, 1, max(eyes, 0.10))
            for part in eye.children:
                part.hide_render = blind or smile or (eyes < 0.5 and part.active_material.name == "shine")
        for arch in self.smiles:
            arch.hide_render = blind or not smile
        for name, parts in self.props.items():
            for part in parts:
                part.hide_render = name != prop


def smooth(t):
    t = min(max(t, 0), 1)
    return t * t * (3 - 2 * t)


def spring(t, bounce=5.0, speed=11.0):
    return 1 - math.exp(-bounce * t) * math.cos(speed * t)


def blink(frame, at):
    away = abs(frame - at - 1)
    return 0.1 + 0.35 * away if away <= 1 else min(0.45 + 0.55 * (away - 1), 1.0)


ROBOT = [
    dict(left=0, right=0, tilt=0, turn=0), dict(left=70, right=-60, tilt=0, turn=18),
    dict(left=70, right=0, tilt=-9, turn=18), dict(left=0, right=0, tilt=-9, turn=0),
    dict(left=-60, right=70, tilt=0, turn=-18), dict(left=0, right=70, tilt=9, turn=-18),
    dict(left=45, right=45, tilt=9, turn=0), dict(left=45, right=-45, tilt=0, turn=0),
]


def dance(name, t):
    beat = 4 * t
    up = abs(math.sin(math.pi * beat))
    sway = math.sin(TAU * 2 * t)
    if name == "groove":
        return dict(prop="headphones", smile=True, slide=0.09 * sway, tilt=11 * sway, turn=8 * sway, squash=0.88 + 0.14 * up, left=12 + 34 * sway, right=12 - 34 * sway)
    if name == "disco":
        side = math.tanh(4 * math.sin(TAU * t)) / math.tanh(4)
        pump = 9 * math.sin(TAU * 4 * t)
        return dict(prop="shades", blind=True, reach=1.15, slide=-0.07 * side, tilt=-9 * side, turn=10 * side, squash=0.90 + 0.12 * up, left=17 - 48 * side + pump, right=17 + 48 * side + pump)
    if name == "rave":
        return dict(prop="sticks", smile=True, lift=0.17 * up, squash=0.88 + 0.16 * up, left=42 + 24 * sway, right=42 - 24 * sway, tilt=5 * sway, tuck=12 * up)
    if name == "robot":
        step = int(t * 8)
        k = smooth((t * 8 - step) * 2.2)
        a, b = ROBOT[step], ROBOT[(step + 1) % 8]
        return dict({key: a[key] + (b[key] - a[key]) * k for key in a}, prop="visor", blind=True, bob=0.03 * math.sin(math.pi * k))
    k = smooth((t - 0.5) / 0.42)
    calm = 1 - math.sin(math.pi * min(max((t - 0.5) / 0.42, 0), 1))
    return dict(prop="hat", smile=True, spin=360 * k, lift=0.13 * (1 - calm), squash=0.90 + 0.12 * up, tilt=8 * sway * calm, slide=0.06 * sway * calm, left=10 + 25 * sway * calm + 25 * (1 - calm), right=10 - 25 * sway * calm + 25 * (1 - calm), tuck=8 * (1 - calm))


IN_BED = dict(scale=0.86, lift=0.25, depth=0.16, recline=16, left=-32, right=-32, eyes=0.1, bed=1.0)


def mix(a, b, k):
    return a + (b - a) * k


def wake(i):
    if i < 12:
        k = smooth((i - 5) / 7)
        eyes = {3: 0.4, 4: 0.6, 5: 0.3, 6: 0.1, 7: 0.4}.get(i, 0.1 if i < 3 else 1.0)
        return dict(IN_BED, eyes=eyes, recline=mix(16, 0, k), lift=mix(0.25, 0.30, k), open_quilt=0.6 * k)
    if i < 24:
        k = math.sin(math.pi * (i - 12) / 12)
        return dict(IN_BED, recline=-4 * k, lift=0.30 + 0.03 * k, squash=1 + 0.13 * k, left=mix(-32, 62, k), right=mix(-32, 62, k), smile=2 < i - 12 < 10, eyes=1, open_quilt=0.6 + 0.4 * smooth((i - 12) / 12))
    if i < 27:
        k = (i - 23) / 3
        return dict(IN_BED, recline=0, lift=0.30, squash=1 - 0.18 * k, left=-32, right=-32, eyes=1, open_quilt=1)
    if i < 39:
        k = (i - 26) / 12
        return dict(scale=mix(0.86, 1, k), depth=mix(0.16, 0, k), lift=0.30 * (1 - k) + 1.5 * k * (1 - k), squash=mix(0.88, 1.08, smooth(k * 3)), left=mix(-20, 45, math.sin(math.pi * k)), right=mix(-20, 45, math.sin(math.pi * k)), tuck=14 * math.sin(math.pi * k), smile=True, bed=1 - smooth((k - 0.25) / 0.65), open_quilt=1)
    k = (i - 38) / 9
    dip = math.exp(-3.2 * k) * (1 - smooth((k - 0.7) / 0.3))
    return dict(squash=1 - 0.24 * dip * math.cos(7 * k), left=-8 + 10 * dip, right=-8 + 10 * dip)


def sigma(i):
    enter = smooth((i - 6) / 12)
    leave = smooth((i - 88) / 12)
    cool = enter * (1 - leave)
    pose = dict(left=mix(-8, -52, cool), right=mix(-8, -52, cool), scale=1 + 0.16 * cool, eyes=mix(1, 0.55, smooth(i / 5)) if i < 96 else 1.0)
    pose["suit"] = min(spring(max(i - 10, 0) / 14, 5, 9), 1.15) if i > 10 else 0
    if i > 90:
        pose["suit"] = 1 - smooth((i - 90) / 7)
    if 20 <= i < 98:
        fall = min((i - 20) / 8, 1)
        pose["specs"] = 0.95 * (1 - fall * fall) + (0.07 * abs(math.sin((i - 28) * 0.8)) * math.exp(-(i - 28) / 3) if i > 28 else 0) + 1.0 * smooth((i - 90) / 8)
    if 28 <= i < 34:
        pose["squash"] = 1 - 0.09 * math.sin(math.pi * (i - 28) / 6)
    if 38 <= i < 50:
        pose["flash"] = (i - 38) / 11
    look = math.sin(math.pi * smooth((i - 34) / 54) * 2)
    pose.update(turn=24 * look * cool, tilt=-3 * look * cool, bob=-0.05 * math.sin(math.pi * smooth((i - 70) / 14)), brow=52 <= i < 88)
    return pose


def ride(i):
    if i < 14:
        k = smooth((i - 4) / 9)
        return dict(rope=1.9 * (1 - smooth(i / 12)), squash=1 - 0.20 * math.sin(math.pi * k), right=36 * k, left=-14 * k, slide=-0.05 * k, scale=1 - 0.20 * k)
    if i < 78:
        k = (i - 14) / 64
        held = smooth(k * 6)
        push = held * (1 - smooth((k - 0.90) / 0.10))
        wave = math.sin(TAU * 2 * k)
        return dict(rope=0, sway=9 * wave * push, lift=0.26 * held, right=36, left=mix(-14, 56 + 12 * math.sin(TAU * 4 * k), held), tuck=(10 + 14 * abs(wave)) * held, slide=-0.05, scale=0.80, smile=True)
    if i < 86:
        k = (i - 78) / 8
        return dict(rope=1.9 * k * k, lift=0.26 * (1 - k * k), right=mix(36, 40, k), left=mix(56, 40, k), tuck=10 * (1 - k), slide=-0.05 * (1 - k), scale=0.80 + 0.12 * k, smile=True)
    k = (i - 86) / 10
    dip = math.exp(-3.4 * k) * (1 - smooth((k - 0.7) / 0.3))
    return dict(rope=1.9 + k, squash=1 - 0.24 * dip * math.cos(7 * k), left=40 * dip, right=40 * dip, scale=0.92 + 0.08 * smooth(k), smile=k < 0.7)


def hora(i):
    ready = smooth(i / 10)
    calm = 1 - smooth((i - 86) / 9)
    pose = dict(scale=1 - 0.14 * ready * calm, smile=2 < i < 92)
    if i < 10:
        return dict(pose, squash=1 - 0.16 * math.sin(math.pi * ready), left=34 * ready, right=20 * ready)
    if i < 58:
        k = (i - 10) / 48
        up = abs(math.sin(math.pi * 8 * k))
        side = math.sin(TAU * 2 * k)
        return dict(pose, slide=0.10 * side, lift=0.09 * up, squash=0.90 + 0.12 * up, tilt=7 * side, turn=12 * side, left=34 + 16 * math.sin(TAU * 4 * k), right=20 - 12 * math.sin(TAU * 4 * k), kick=62 * math.sin(math.pi * 8 * k))
    if i < 66:
        k = math.sin(math.pi / 2 * (i - 58) / 8)
        return dict(pose, squash=1 - 0.24 * k - 0.10 * (1 - k), left=mix(34, -20, k), right=mix(20, -20, k))
    if i < 82:
        k = (i - 66) / 16
        up = 4 * k * (1 - k)
        return dict(pose, spin=360 * smooth(k), lift=0.30 * up, squash=mix(0.76, 1.06, smooth(k * 5)), left=mix(-20, 52, smooth(k * 3)), right=mix(-20, 30, smooth(k * 3)), tuck=20 * up)
    k = (i - 82) / 14
    settle = math.exp(-3.6 * k) * math.cos(9 * k)
    out = 1 - smooth((k - 0.45) / 0.5)
    return dict(pose, squash=1 - 0.22 * settle * out if i > 82 else 1.0, left=52 * out, right=30 * out)


def flip(i):
    if i < 8:
        k = math.sin(math.pi / 2 * i / 8)
        return dict(squash=1 - 0.26 * k, left=-30 * k, right=-30 * k)
    if i < 26:
        k = (i - 8) / 18
        up = 4 * k * (1 - k)
        return dict(lift=0.52 * up, squash=mix(0.74, 1.06, smooth(k * 5)), flip=-360 * smooth(k * 1.08 - 0.04), left=mix(-30, 40, math.sin(math.pi * k)), right=mix(-30, 40, math.sin(math.pi * k)), tuck=22 * up, smile=True)
    k = (i - 26) / 22
    settle = math.exp(-4 * k) * math.cos(12 * k)
    out = 1 - smooth((k - 0.72) / 0.28)
    return dict(squash=1 - 0.24 * settle * out, left=58 * smooth(k * 5) * out, right=58 * smooth(k * 5) * out, smile=k < 0.86)


def confetti(i):
    k = i / 60
    beat = abs(math.sin(math.pi * 4 * k))
    joy = smooth(k * 8) * (1 - smooth((k - 0.88) / 0.12))
    return dict(burst=i / 24 - 0.12, lift=0.14 * beat * joy, squash=1 - 0.10 * (1 - beat) * joy, left=(38 + 18 * math.sin(TAU * 4 * k)) * joy, right=(38 - 18 * math.sin(TAU * 4 * k)) * joy, tilt=5 * math.sin(TAU * 2 * k) * joy, tuck=8 * beat * joy, smile=True)


def trophy(i):
    if i < 8:
        k = smooth(i / 8)
        return dict(squash=1 - 0.16 * k, left=-20 * k, right=-20 * k, smile=True)
    k = (i - 8) / 44
    show = 1 - smooth((i - 51) / 7)
    hold = min(spring(min(k * 3, 3), 5, 9), 1.15) * show
    sway = math.sin(TAU * 2 * k) * show * smooth(k * 4)
    return dict(trophy=hold, reach=1 + 0.12 * min(hold, 1), left=mix(0, 66, min(hold, 1)), right=mix(0, 66, min(hold, 1)), squash=1 + 0.08 * math.exp(-5 * k) * math.cos(12 * k) * show if i > 8 else 0.84, lift=0.07 * abs(math.sin(TAU * 2 * k)) * show, tilt=6 * sway, turn=9 * sway, smile=True)


def lift(i):
    ground, chest, top = -0.30, -0.05, 0.50
    if i < 12:
        k = smooth(i / 12)
        return dict(barbell=(0, -0.42, ground, 0), squash=1 - 0.24 * k, left=-38 * k, right=-38 * k, eyes=1 - 0.3 * k)
    if i < 24:
        k = smooth((i - 12) / 12)
        shake = 1.6 * math.sin(i * 2.6)
        return dict(barbell=(0, -0.42, mix(ground, chest, k), shake), squash=mix(0.76, 0.86, k), left=mix(-38, -4, k), right=mix(-38, -4, k), tilt=shake, eyes=0.1)
    if i < 32:
        k = smooth((i - 24) / 8)
        return dict(barbell=(0, mix(-0.42, -0.10, k), mix(chest, top, k), 0), squash=mix(0.86, 1.08, k), left=mix(-4, 70, k), right=mix(-4, 70, k), reach=1 + 0.15 * k, eyes=0.1)
    if i < 54:
        shake = 1.8 * math.sin((i - 32) * 1.4) * math.exp(-(i - 32) / 14)
        return dict(barbell=(0, -0.10, top + 0.03 * math.sin((i - 32) * 0.57), shake), squash=1.04 + 0.03 * math.sin((i - 32) * 0.57), left=70, right=70, reach=1.15, tilt=shake, smile=True)
    if i < 60:
        k = (i - 54) / 6
        return dict(barbell=(0, mix(-0.10, -0.42, smooth(k * 1.6)), mix(top, ground, k * k), 0), squash=1.04, left=mix(70, 25, k), right=mix(70, 25, k), smile=True)
    k = (i - 60) / 12
    jolt = math.exp(-4 * k) * (1 - smooth((k - 0.7) / 0.3))
    return dict(barbell=(0, -0.42, ground + 0.07 * abs(math.sin(9 * k)) * jolt, 0), lift=0.10 * math.sin(math.pi * min(k * 2, 1)), squash=1 - 0.10 * jolt * math.cos(9 * k), left=25 * (1 - smooth(k)), right=25 * (1 - smooth(k)), smile=k < 0.8)


FINALES = {"flip": flip, "confetti": confetti, "trophy": trophy, "lift": lift}


def pose_for(name, i):
    n = LENGTHS[name]
    t = i / n
    if name == "enter":
        fall = 9
        if i < fall:
            k = i / fall
            return dict(lift=0.95 * (1 - k * k), squash=1 + 0.22 * k, scale=0.25 + 0.75 * smooth(k * 1.5), left=35, right=35, tuck=10)
        k = (i - fall) / (n - fall)
        s = 1 - 0.26 * math.exp(-4.2 * k) * math.cos(10.5 * k)
        return dict(squash=s, left=-12 * math.exp(-4 * k), right=-12 * math.exp(-4 * k), eyes=blink(i, fall))
    if name == "raise":
        return dict(left=38 * spring(t, 5, 7), tilt=3 * smooth(t), reach=1 + 0.3 * smooth(t))
    if name == "wave":
        swing = math.sin(TAU * 2 * t)
        return dict(reach=1.3, left=38 + 27 * swing, tilt=3 + 2.5 * swing, bob=0.012 * math.sin(TAU * 2 * t), right=6 * math.sin(TAU * t), eyes=blink(i, 20))
    if name == "happy":
        if i < 6:
            k = math.sin(math.pi / 2 * i / 6)
            return dict(squash=1 - 0.20 * k, left=-14 * k, right=-14 * k, smile=True)
        if i < 20:
            k = (i - 6) / 14
            up = 4 * k * (1 - k)
            return dict(lift=0.30 * up, squash=0.80 + 0.32 * smooth(k * 4) - 0.12 * smooth((k - 0.7) / 0.3), left=-14 + 62 * smooth(k * 3) - 30 * smooth((k - 0.6) / 0.4), right=-14 + 62 * smooth(k * 3) - 30 * smooth((k - 0.6) / 0.4), tuck=14 * up, smile=True)
        k = (i - 20) / 10
        settle = math.exp(-3.8 * k) * (1 - smooth((k - 0.7) / 0.3))
        return dict(squash=1 - 0.20 * settle * math.cos(7 * k), left=18 * settle, right=18 * settle, smile=True)
    if name == "work":
        beat = math.sin(TAU * 2 * t)
        return dict(left=-8 + 20 * beat, right=-8 - 20 * beat, bob=0.015 * abs(beat), tilt=2 * beat, eyes=blink(i / 2, 14))
    if name == "talk":
        return dict(prop="headset", tilt=3.5 * math.sin(TAU * t), turn=5 * math.sin(TAU * t + 1), bob=0.014 * math.sin(TAU * 2 * t), left=5 * math.sin(TAU * t), right=8 + 9 * math.sin(TAU * 2 * t), eyes=blink(i, 27))
    if name in ("groove", "disco", "rave", "robot", "party"):
        return dance(name, t)
    if name == "sleep":
        breath = 0.5 - 0.5 * math.cos(TAU * t)
        return dict(IN_BED, squash=0.97 + 0.05 * breath, snore=t)
    if name in FINALES:
        return FINALES[name](i)
    if name == "sigma":
        return sigma(i)
    if name == "swing":
        return ride(i)
    if name == "hora":
        return hora(i)
    return wake(i)


def light(location, energy, size, color):
    data = bpy.data.lights.new("light", "AREA")
    data.energy = energy
    data.size = size
    data.color = color
    o = bpy.data.objects.new("light", data)
    bpy.context.collection.objects.link(o)
    o.location = location
    o.rotation_euler = (-Vector(location)).to_track_quat("-Z", "Y").to_euler()


def setup(size):
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    prefs = bpy.context.preferences.addons["cycles"].preferences
    for backend in ("OPTIX", "CUDA"):
        try:
            prefs.compute_device_type = backend
            prefs.get_devices()
            for d in prefs.devices:
                d.use = d.type == backend
            scene.cycles.device = "GPU"
            break
        except TypeError:
            continue
    scene.cycles.samples = 96
    scene.cycles.use_denoising = True
    scene.render.use_persistent_data = True
    scene.render.film_transparent = True
    scene.render.resolution_x = scene.render.resolution_y = size
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.view_settings.view_transform = "Standard"

    world = scene.world or bpy.data.worlds.new("world")
    scene.world = world
    world.use_nodes = True
    background = next(n for n in world.node_tree.nodes if n.type == "BACKGROUND")
    background.inputs[0].default_value = (0.75, 0.82, 1, 1)
    background.inputs[1].default_value = 0.35

    light((-2.2, -3.2, 3.2), 190, 2.2, (1, 0.93, 0.85))
    light((3.0, -2.4, 0.8), 45, 2.5, (0.85, 0.9, 1))
    light((1.6, 2.8, 2.4), 210, 1.6, (1, 0.86, 0.75))

    data = bpy.data.cameras.new("camera")
    data.lens = 85
    camera = bpy.data.objects.new("camera", data)
    bpy.context.collection.objects.link(camera)
    target = Vector((0.03, 0, 0.12))
    camera.location = target + Vector((-1.35, -4.6, 1.0))
    camera.rotation_euler = (target - camera.location).to_track_quat("-Z", "Y").to_euler()
    scene.camera = camera
    return scene


def main():
    out, size, *jobs = sys.argv[sys.argv.index("--") + 1:]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.preferences.addon_enable(module="cycles")
    scene = setup(int(size))
    character = Character()
    layer = jobs.pop(0)[1:] if jobs[0].startswith("+") else None
    if layer:
        character.isolate(layer)
        scene.cycles.samples = 24 if layer == "clay" else 64
    for job in jobs:
        name, _, only = job.partition(":")
        for i in [int(only)] if only else range(LENGTHS[name]):
            character.pose(**pose_for(name, i))
            scene.render.filepath = os.path.join(out, f"{name}_{i:02}.png")
            bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    main()
