"""Build the offline vocabulary from reviewed WordNet senses and SSA name frequencies."""

import argparse
import csv
import json
import re
import tarfile
from collections import Counter
from pathlib import Path


def wordnet_entries(archive, selection):
    with tarfile.open(archive, "r:gz") as source:
        lines = source.extractfile("dict/data.noun").read().decode("ascii").splitlines()
    notice = "\n".join(re.sub(r"^\s*\d+ ", "", line) for line in lines if line.startswith("  "))
    if "permission" not in notice.lower() or "PRINCETON" not in notice:
        raise ValueError("Expected the full WordNet license notice in dict/data.noun")

    nouns = {}
    for line in lines:
        if line.startswith("  "):
            continue
        data = line.split("|", 1)[0].split()
        lemma_count = int(data[3], 16)
        nouns[data[0]] = {lemma.replace("_", " ").casefold() for lemma in data[4:4 + lemma_count * 2:2]}

    entries = []
    for line in selection.read_text(encoding="utf-8-sig").splitlines():
        if not line or line.startswith("#"):
            continue
        category, offset, *spellings = line.split("|")
        if any(spelling.casefold() not in nouns[offset] for spelling in spellings):
            raise ValueError(f"Check the spellings for WordNet sense {offset}: {spellings}")
        entries.append({"id": f"wordnet3:{offset}", "category": category,
                        "name": spellings[0], "aliases": spellings[1:]})
    return entries, notice


def given_names(snapshot):
    counts = Counter()
    excluded = {"Baby", "Boy", "Girl", "Infant", "Unknown"}
    with snapshot.open(encoding="utf-8-sig", newline="") as source:
        for row in csv.DictReader(source):
            name = row["name"]
            if (int(row["year"]) >= 1970 and len(name) > 1 and name.isascii()
                    and name.isalpha() and name not in excluded):
                counts[name] += float(row["percent"])

    per_letter = Counter()
    entries = []
    for name in sorted(counts, key=lambda value: (-counts[value], value)):
        initial = name[0]
        if per_letter[initial] == 20:
            continue
        per_letter[initial] += 1
        entries.append({"id": f"ssa-name:{name.casefold()}", "category": "CommonName",
                        "name": name, "aliases": []})
    return entries


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("wordnet", type=Path)
    parser.add_argument("selection", type=Path)
    parser.add_argument("ssa", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--version", type=int, required=True)
    args = parser.parse_args()
    if args.version < 1:
        parser.error("--version must be positive")

    entries, notice = wordnet_entries(args.wordnet, args.selection)
    entries.extend(given_names(args.ssa))
    catalog = {
        "version": args.version,
        "wordNetSource": "https://wordnetcode.princeton.edu/3.0/WNdb-3.0.tar.gz",
        "wordNetNotice": notice,
        "givenNameSource": "US Social Security Administration aggregated data via https://github.com/hadley/data-baby-names",
        "entries": sorted(entries, key=lambda row: (row["category"], row["name"].casefold(), row["id"])),
    }
    args.output.write_text(json.dumps(catalog, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f"Wrote {len(entries)} WordNet and SSA category entries")


if __name__ == "__main__":
    main()
