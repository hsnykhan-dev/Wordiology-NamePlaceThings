"""Build the reviewed named-entity subset from English Wikipedia's Wikidata links.

Wikipedia is used only to find item IDs. Names and identifier metadata come
from the selected Wikidata records and the reviewed selection file.
"""

import argparse
import json
import time
from pathlib import Path
from urllib.parse import urlencode
from urllib.request import Request, urlopen


USER_AGENT = "WordiologyCatalog/1.0 (offline game data; https://github.com/hsnykhan-dev/Wordiology-NamePlaceThings)"


def query(site, params):
    url = f"https://{site}/w/api.php?" + urlencode({"format": "json", **params})
    for attempt in range(3):
        try:
            with urlopen(Request(url, headers={"User-Agent": USER_AGENT}), timeout=25) as response:
                result = json.load(response)
            if "error" in result:
                raise RuntimeError(result["error"])
            return result
        except (OSError, RuntimeError):
            if attempt == 2:
                raise
            time.sleep(2 * (attempt + 1))


def batches(values, size=25):
    values = list(values)
    return (values[start:start + size] for start in range(0, len(values), size))


def article_ids(titles):
    found = {}
    for batch in batches(dict.fromkeys(titles)):
        response = query("en.wikipedia.org", {
            "action": "query", "prop": "pageprops", "ppprop": "wikibase_item",
            "titles": "|".join(batch), "redirects": 1, "formatversion": 2,
        })["query"]
        names = {item["from"]: item["to"] for key in ("normalized", "redirects")
                 for item in response.get(key, [])}
        pages = {page["title"]: page.get("pageprops", {}).get("wikibase_item")
                 for page in response["pages"]}
        for title in batch:
            resolved = title
            while resolved in names:
                resolved = names[resolved]
            found[title] = pages.get(resolved)
    return found


def build(selection):
    rows = [line.split("|", 3) for line in selection.read_text(encoding="utf-8-sig").splitlines()
            if line.strip() and not line.lstrip().startswith("#")]
    by_title = article_ids(row[1] for row in rows)
    unresolved = [title for title, item in by_title.items() if item is None]
    if unresolved:
        raise ValueError(f"Review unresolved Wikipedia titles: {unresolved}")

    entities = {}
    for batch in batches(dict.fromkeys(by_title.values())):
        entities.update(query("www.wikidata.org", {
            "action": "wbgetentities", "ids": "|".join(batch), "props": "labels",
            "languages": "en|mul", "redirects": "yes",
        })["entities"])

    entries = []
    for row in rows:
        category, title = row[:2]
        entity_id = by_title[title]
        entity = entities[entity_id]
        labels = entity.get("labels", {})
        label = labels.get("en") or labels.get("mul")
        name = row[2] if len(row) >= 3 and row[2] else (label or {}).get("value", title)
        aliases = row[3].split(";") if len(row) >= 4 and row[3] else []
        entries.append({
            "id": f"wikidata:{entity['id']}", "category": category, "name": name, "aliases": aliases,
        })
    return sorted(entries, key=lambda row: (row["category"], row["name"].casefold(), row["id"]))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("selection", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--version", type=int, required=True)
    args = parser.parse_args()
    if args.version < 1:
        parser.error("--version must be positive")

    catalog = {
        "version": args.version,
        "source": "Reviewed selection of Wikidata items",
        "sourceUrl": "https://www.wikidata.org/wiki/Wikidata:Data_access",
        "license": "https://creativecommons.org/publicdomain/zero/1.0/",
        "entries": build(args.selection),
    }
    args.output.write_text(json.dumps(catalog, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f"Wrote {len(catalog['entries'])} Wikidata category entries")


if __name__ == "__main__":
    main()
