#!/usr/bin/env python3
"""Generate the published SURPS game-shop catalogue from the canonical backlog."""
from __future__ import annotations
import argparse, json
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
SOURCE=ROOT/".surps"/"rulebook-backlog.json"
OUTPUT=ROOT/"docs"/"assets"/"game-store-catalog.json"
FIELDS=("id","title","category","lod","status","ownerRepository","bookUrl","sourcePath","descriptorPath","scope")
def build_catalogue():
    source=json.loads(SOURCE.read_text(encoding="utf-8"))
    books=source.get("books")
    if not isinstance(books,list): raise ValueError("The canonical backlog must contain a books array")
    entries=[]; seen=set()
    for book in books:
        if not isinstance(book,dict): raise ValueError("Every book must be an object")
        entry={key:book.get(key) for key in FIELDS}
        if not isinstance(entry["id"],str) or not entry["id"].strip(): raise ValueError("Every book needs a stable id")
        if entry["id"] in seen: raise ValueError(f"Duplicate book id: {entry['id']}")
        seen.add(entry["id"])
        if not isinstance(entry["title"],str) or not entry["title"].strip(): raise ValueError(f"Book {entry['id']} needs a title")
        entries.append(entry)
    return {"schemaVersion":1,"source":".surps/rulebook-backlog.json","generatedFrom":"SURPS master rulebook backlog","books":entries}
def main():
    parser=argparse.ArgumentParser(); parser.add_argument("--check",action="store_true"); args=parser.parse_args()
    expected=json.dumps(build_catalogue(),indent=2,ensure_ascii=False)+"\n"
    if args.check:
        if not OUTPUT.is_file() or OUTPUT.read_text(encoding="utf-8")!=expected: raise SystemExit("Game-shop catalogue is stale; regenerate it.")
        print(f"Game-shop catalogue current: {len(build_catalogue()['books'])} books."); return 0
    OUTPUT.parent.mkdir(parents=True,exist_ok=True); OUTPUT.write_text(expected,encoding="utf-8",newline="\n")
    print(f"Generated game-shop catalogue: {len(build_catalogue()['books'])} books."); return 0
if __name__=="__main__": raise SystemExit(main())
