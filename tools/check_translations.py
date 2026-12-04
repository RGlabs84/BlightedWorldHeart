#!/usr/bin/env python3
"""Check Translations/<Language>/blightedheart.json against the English compiled into BlightedLocalization.cs (9L schema).

Every check ends PASS or FAIL with a denominator. A missing key is not an error (English shows), only reported.
  python -I tools/check_translations.py
"""
import json
import pathlib
import re
import sys

ROOT = pathlib.Path(__file__).resolve().parent.parent
LANGS = ["English", "German", "French", "Spanish", "Portuguese_Brazilian", "Russian", "Polish", "Chinese", "Korean", "Japanese"]
FORBIDDEN = set(" (){}[]+-!?/\\&%,.:-=<>\n")      # Jotunn's LocalizationManager.ForbiddenChars, for token names
src = (ROOT / "BlightedLocalization.cs").read_text(encoding="utf-8")
block = src[src.index("Dictionary<string, string> English"):]
block = block[:block.index("};")]
english = dict(re.findall(r'\{\s*"(bwh_\w+)",\s*"((?:[^"\\]|\\.)*)"\s*\}', block))

checks, fails, notes = 0, [], []


def need(ok, msg):
    global checks
    checks += 1
    if not ok:
        fails.append(msg)


need(len(english) > 0, "no English dictionary found in BlightedLocalization.cs")
for key in english:
    need(not (set(key) & FORBIDDEN), f"token {key} holds a character Jotunn rejects")

# every $bwh_ token the code uses has an English line
used = {k for k in re.findall(r'"\$(bwh_[a-z_]+)"', "".join(p.read_text(encoding="utf-8") for p in ROOT.glob("*.cs")))
        if not k.endswith("_")}      # "$bwh_subboss_" + Id is a prefix, checked through the Sub-Boss ids below
used |= {"bwh_subboss_" + m.lower() for m in re.findall(r'Id = "BlightedSB_(\w+)"', (ROOT / "BlightedSubBosses.cs").read_text(encoding="utf-8"))}
for key in sorted(used):
    need(key in english, f"code uses ${key} but it has no English text")

for lang in LANGS:
    path = ROOT / "Translations" / lang / "blightedheart.json"
    need(path.is_file(), f"{lang}: {path.relative_to(ROOT)} missing")
    if not path.is_file():
        continue
    raw = path.read_bytes()
    need(not raw.startswith(b"\xef\xbb\xbf"), f"{lang}: file has a UTF-8 BOM")
    try:
        data = json.loads(raw.decode("utf-8"))
    except Exception as e:      # noqa: BLE001
        need(False, f"{lang}: not valid UTF-8 JSON ({e})")
        continue
    for key, text in data.items():
        need(key in english, f"{lang}: unknown key {key}")
        need(isinstance(text, str), f"{lang}: {key} is not a string")
        if key not in english or not isinstance(text, str):
            continue
        want = sorted(set(re.findall(r"\$\d", english[key])))
        need(sorted(set(re.findall(r"\$\d", text))) == want, f"{lang}: {key} must keep the placeholders {want}")
        need(re.search(r"\$(?!\d)", text) is None, f"{lang}: {key} holds a '$' that is not $1/$2 (Valheim would read it as a token)")
    if lang == "English":
        need(data == english, "English JSON differs from the English compiled into BlightedLocalization.cs")
    missing = [k for k in english if not data.get(k)]
    notes.append(f"{lang}: {len(english) - len(missing)} of {len(english)} keys" + (f" (English shows for: {', '.join(missing)})" if missing else ""))

for n in notes:
    print("  " + n)
print(f"check_translations: {len(fails)} failed of {checks} checks -> {'PASS' if not fails else 'FAIL'}")
for f in fails:
    print("  FAIL", f)
sys.exit(1 if fails else 0)
