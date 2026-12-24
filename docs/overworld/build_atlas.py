"""Refresh the embedded atlas from the Markdown books and local island. Standard library only."""
import argparse
import base64
import gzip
import itertools
import json
from pathlib import Path
import re
import struct

HERE = Path(__file__).resolve().parent
WORLD = HERE.parents[1] / "assets" / "world"
HTML = HERE / "atlas.html"
STAGES = ["Start", "glider", "bow", "lake lowered", "axe", "Mill cleared", "greatsword", "spear"]
PAIR = "any two of J1–J4"
CROSSINGS = {"J1", "J2", "J3", "J4"}


def read_plans():
    books, pins = {}, {}
    for f in sorted(HERE.glob("[a-hj]-*.md")):
        s = f.read_text(encoding="utf8")
        # What is written about the finished puzzles comes last and is not part of the plan.
        name, *entries = s.split("\n## What turned out differently")[0].split("\n## ")
        k = f.stem[0].upper()
        books[k] = [name.splitlines()[0].split(" · ")[1], f.name]
        rows = [line.strip("| ").split(" | ") for line in name.splitlines() if line.startswith("| [")]
        assert len(entries) == len(rows) == (5 if k == "J" else 6), f
        minutes = 0
        for i, (fields, entry) in enumerate(zip(rows, entries), 1):
            link, title, place, xy, needs, duration = fields
            key = k + str(i)
            heading, hook, solution, result, recovery = re.split(
                r"\n\n\*\*(?:Solution|What changes|Another try)\*\*\n\n|\n\n(?=[^\n]+\n\n\*\*Solution\*\*)",
                entry.strip()
            )
            assert key not in pins and heading == f"{key} · {title}" and link == f"[{key}](atlas.html#{key})"
            x, z = map(int, xy.split(", "))
            assert 0 <= x <= 1200 and 0 <= z <= 1000
            minutes += int(duration)
            pins[key] = dict(title=title, place=place, x=x, z=z, needs=needs, duration=int(duration),
                             hook=hook, solution=solution, result=result, recovery=recovery)
        assert f"Allow {minutes} minutes" in name, f
    return books, pins


def reachable(pins, inventory):
    solved = set()
    while True:
        added = set()
        for key, p in pins.items():
            if p["needs"] == PAIR:
                ready = len(solved & CROSSINGS) >= 2
            else:
                ready = all(set(g.split(" or ")) & (solved | inventory | {"Open"}) for g in p["needs"].split(" + "))
            if ready:
                added.add(key)
        if added == solved:
            return solved
        solved |= added


def validate(pins):
    for p in pins.values():
        if p["needs"] != PAIR:
            for code in re.split(r" \+ | or ", p["needs"]):
                assert code in pins or code in STAGES or code == "Open", code
    counts = []
    for i in range(len(STAGES)):
        unlocked = reachable(pins, set(STAGES[:i+1]))
        counts.append(len(unlocked))
        for key in unlocked:
            pins[key].setdefault("stage", i)
    assert counts == [22, 31, 35, 38, 44, 46, 50, 53] and len(pins) == counts[-1], counts
    assert sum(p["duration"] for p in pins.values()) == 213

    # Each tuple gives the seat occupied by the baker, herder, pilot and miner.
    for a, c in itertools.combinations(range(4), 2):
        answers = []
        for b, h, p, m in itertools.permutations(range(4)):
            clues = [abs(b-m) == 3, p == h+1, m == h+2, m == p+1]
            if abs(b-h) == 1 and clues[a] and clues[c]:
                answers.append((b, h, p, m))
        assert answers == [(0, 1, 2, 3)], (a, c, answers)

    # A tip toggles its pan and the neighbours sharing an edge. Tips commute.
    def pan_result(move):
        values = list(map(int, "010101010"))
        for i, flip in enumerate(move):
            for j in range(9):
                if abs(i//3 - j//3) + abs(i%3 - j%3) <= 1:
                    values[j] ^= flip
        return values

    wins = [m for m in itertools.product([0, 1], repeat=9) if pan_result(m) == list(map(int, "100001100"))]
    assert wins == [(1, 0, 1, 0, 1, 1, 1, 0, 1)]
    print("Reachable by stage", counts, " / 6 seating pairs, 512 salt patterns checked")


def terrain():
    # The same quantisation as Land.cs. The map shows relief and the original lake at 5 m intervals.
    data = gzip.decompress((WORLD / "island.bin").read_bytes())
    magic, width, height, _, low, step = struct.unpack_from("<4siiiff", data)
    assert magic == b"HQL1" and width >= 1200 and height >= 1000
    def sample(x, z):
        off = 24 + 2 * (z * width + x)
        h = low + (struct.unpack_from("<H", data, off)[0] - 1) * step
        wet = struct.unpack_from("<H", data, off + width * height * 2)[0]
        if wet and low + (wet - 1) * step > h:
            return 0 if h < 0 else 1
        return min(255, max(2, round(h) + 50))
    heights = bytes(sample(x, z) for z in range(2, 1000, 5) for x in range(2, 1200, 5))
    places = json.loads((WORLD / "island.json").read_text(encoding="utf8"))
    streams = [[[round(v[0]), round(v[2])] for v in line[::3]] for line in places["rivers"]]
    return {"grid": base64.b64encode(heights).decode("ascii"), "rivers": streams, "camps": places["camps"]}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true", help="Check the design and atlas without writing")
    args = parser.parse_args()
    books, pins = read_plans()
    validate(pins)
    payload = dict(books=books, pins=pins, stages=STAGES, **terrain())
    block = json.dumps(payload, ensure_ascii=False, indent=1).replace("</", "<\\/")
    s = HTML.read_text(encoding="utf8")
    lead, marker, rest = s.partition('<script id="survey" type="application/json">')
    _, end, tail = rest.partition("</script>")
    assert marker and end
    new = lead + marker + "\n" + block + "\n" + end + tail
    if args.check:
        if new != s:
            raise SystemExit("Atlas differs from the plans or terrain. Run build_atlas.py to refresh it.")
        print("Atlas matches the plans and terrain.")
    elif new != s:
        HTML.write_text(new, encoding="utf8")
        print("Updated", HTML)


if __name__ == "__main__":
    main()
