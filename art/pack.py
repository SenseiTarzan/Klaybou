import glob
import os
import sys

from PIL import Image

frames, out = sys.argv[1:]
LEVELS = ("sprout", "balance", "coffee", "jog", "desk", "blaze", "piggy", "strong", "throne", "vault", "cosmos", "rocket", "yacht", "limo", "dragon", "volcano", "monument", "pharaoh", "zen", "blackhole", "hourglass", "abyss", "lab", "colossus", "storm", "phoenix", "diamond", "portal", "worlds", "temple", "search")
os.makedirs(out, exist_ok=True)
for name in ("enter", "raise", "wave", "happy", "work", "talk", "sleep", "wake", "sigma", "swing", "hora", "groove", "disco", "rave", "robot", "party", "flip", "confetti", "trophy", "lift", *LEVELS):
    images = [Image.open(p).convert("RGBA") for p in sorted(glob.glob(os.path.join(frames, name + "_*.png")), key=lambda p: int(p[:-4].rsplit("_", 1)[1]))]
    if not images:
        continue
    if name not in ("enter", "raise", "wave", "happy", "talk", "flip", "confetti", "trophy", "lift", *LEVELS):
        images = [i.resize((160, 160), Image.LANCZOS) for i in images]
    w, h = images[0].size
    sheet = Image.new("RGBA", (w * len(images), h))
    for k, image in enumerate(images):
        sheet.paste(image, (k * w, 0))
    if name in LEVELS:
        sheet = sheet.point([255 if v > 253 else (v + 2) // 4 * 4 for v in range(256)] * 4)
    sheet.save(os.path.join(out, name + ".png"), optimize=True)
    print(name, len(images), sheet.size, os.path.getsize(os.path.join(out, name + ".png")) // 1024, "Ko")

for name in LEVELS:
    for layer, prefix in (("big", ""), ("big/clay", "clay.")):
        for path in glob.glob(os.path.join(frames, layer, name + "_*.png"))[:1]:
            image = Image.open(path).convert("RGBA")
            image = image.getchannel("A") if prefix else image.point([255 if v > 253 else (v + 2) // 4 * 4 for v in range(256)] * 4)
            image.save(os.path.join(out, f"{prefix}{name}.big.png"), optimize=True)

HEAD = {"groove", "robot", "party", "trophy", "talk", "lift"}
CLASHES = {"clay": set(), "crown": HEAD, "cap": HEAD | {"sigma", "disco"}, "bow": {"sigma", "talk"}, "glasses": {"disco", "robot", "sigma"}, "moustache": {"sigma", "disco", "robot"},
           "tophat": HEAD, "santa": HEAD, "beanie": HEAD | {"disco"}, "cowboy": HEAD, "wizard": HEAD, "viking": HEAD | {"disco"}, "catears": HEAD, "halo": HEAD,
           "eyepatch": {"disco", "robot", "sigma"}, "clown": {"disco", "robot", "sigma"}, "scarf": {"sigma", "talk"}, "cape": {"sigma", "sleep", "wake"}}
CLASHES.update({name: HEAD for name in ("chef", "grad", "bunny", "unicorn", "propeller", "hardhat", "flowers", "beret", "mohawk", "horns", "sombrero", "gamer", "jungle", "lambskin")})
CLASHES.update({name: {"disco", "robot", "sigma"} for name in ("sunnies", "hearts", "stereo", "monocle", "beard", "ninja", "vr")})
CLASHES.update({name: {"sigma"} for name in ("tie", "chain", "medal", "lei", "loincloth", "folkshirt")})
CLASHES.update({name: {"sigma", "sleep", "wake"} for name in ("buoy", "tutu", "belt", "angel", "bat", "butterfly", "backpack", "jetpack")})
CLASHES.update({name: {"disco", "rave", "trophy", "lift", "sigma", "sleep", "wake"} for name in ("sword", "wand", "saber", "pickaxe", "pad", "balloon", "cone", "mug")})
CLASHES["vine"] = CLASHES["sword"] | {"swing"}
CLASHES["moldova"] = CLASHES["sword"]
for layer, clashes in CLASHES.items():
    names = sorted({os.path.basename(p).rsplit("_", 1)[0] for p in glob.glob(os.path.join(frames, layer, "*.png"))} - clashes)
    for name in names:
        paths = sorted(glob.glob(os.path.join(frames, layer, name + "_*.png")), key=lambda p: int(p[:-4].rsplit("_", 1)[1]))
        images = [Image.open(p).convert("RGBA") for p in paths]
        w, h = images[0].size
        sheet = Image.new("RGBA", (w * len(images), h))
        for k, image in enumerate(images):
            sheet.paste(image, (k * w, 0))
        if layer == "clay":
            sheet = sheet.getchannel("A")
        else:
            sheet = sheet.quantize(256, method=Image.Quantize.FASTOCTREE, dither=Image.Dither.NONE)
        sheet.save(os.path.join(out, f"{layer}.{name}.png"), optimize=True)
    print(layer, len(names))
