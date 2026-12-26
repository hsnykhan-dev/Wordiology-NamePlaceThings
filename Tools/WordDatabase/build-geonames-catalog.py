"""Build the offline GeoNames subset from countryInfo.txt and cities15000.zip."""

import argparse
import csv
import io
import json
import unicodedata
import zipfile
from pathlib import Path


def key(name):
    return unicodedata.normalize("NFC", name).strip().lower().replace("’", "'")


def record(row_id, category, name, aliases=()):
    return {
        "id": f"geonames:{row_id}",
        "category": category,
        "name": name,
        "aliases": [alias for alias in aliases if alias and key(alias) != key(name)],
    }


def countries(path):
    retired_codes = {"AN", "CS", "SU", "TP", "YU", "ZR"}
    with path.open(encoding="utf-8-sig") as source:
        rows = csv.reader((line for line in source if not line.startswith("#")), delimiter="\t")
        return [record(row[16], "Countries", row[4]) for row in rows
                if len(row) > 16 and row[16].isdigit() and row[0] not in retired_codes]


def cities(path):
    # Include world capitals, the largest cities and the places with reviewed aliases.
    reviewed_ids = {"5128581", "5368361", "4930956", "2950159", "2867714", "3448439",
                    "745044", "1275339", "1275004", "1264527", "1850147", "1816670",
                    "1796236", "498817", "703448", "2759794", "3530597"}
    with zipfile.ZipFile(path) as archive, archive.open("cities15000.txt") as zipped:
        with io.TextIOWrapper(zipped, encoding="utf-8") as source:
            rows = sorted(csv.reader(source, delimiter="\t"),
                          key=lambda row: (row[0] not in reviewed_ids, -int(row[14]), int(row[0])))
    candidates = rows[:300] + [row for row in rows if row[7] == "PPLC"]
    unique = {}
    for row in candidates:
        # Players submit a name, so identical city labels share a single game answer.
        unique.setdefault(key(row[1]), record(row[0], "Cities", row[1], (row[2],)))
    return list(unique.values())


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("country_info", type=Path)
    parser.add_argument("cities_zip", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--version", type=int, required=True)
    args = parser.parse_args()
    if args.version < 1:
        parser.error("--version must be positive")

    entries = countries(args.country_info) + cities(args.cities_zip)
    entries.sort(key=lambda entry: (entry["category"], key(entry["name"]), entry["id"]))
    catalog = {
        "version": args.version,
        "source": "GeoNames countryInfo.txt and cities15000.zip",
        "sourceUrl": "https://download.geonames.org/export/dump/",
        "attribution": "Contains modified place names from GeoNames (https://www.geonames.org/).",
        "license": "https://creativecommons.org/licenses/by/4.0/",
        "entries": entries,
    }
    args.output.write_text(json.dumps(catalog, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f"Wrote {len(entries)} GeoNames records")


if __name__ == "__main__":
    main()
