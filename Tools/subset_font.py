"""Run with fonttools installed and the upstream NotoSansSC variable TTF as argument."""
from pathlib import Path
import sys
from fontTools import subset
from fontTools.ttLib import TTFont
from fontTools.varLib.instancer import instantiateVariableFont

assets = Path(__file__).resolve().parents[1] / "Assets"
chars = set(range(32, 127))
for source in (assets / "Scripts").glob("*.cs"):
    chars.update(ord(c) for c in source.read_text(encoding="utf-8") if ord(c) >= 127)

font = TTFont(sys.argv[1])
missing = chars.difference(font.getBestCmap())
if missing:
    raise ValueError("Missing glyphs: " + "".join(map(chr, missing)))
options = subset.Options()
options.name_IDs += [13, 14]
subsetter = subset.Subsetter(options)
subsetter.populate(unicodes=chars)
subsetter.subset(font)
instantiateVariableFont(font, {"wght": 500}, inplace=True)
font.save(assets / "Resources" / "JietingSC.ttf")
print(f"Included {len(chars)} codepoints")
