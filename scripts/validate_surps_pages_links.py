#!/usr/bin/env python3
"""Validate local links, assets, and HTML/Markdown routes in the published SURPS site."""
from __future__ import annotations

import sys
from html.parser import HTMLParser
from pathlib import Path
from urllib.parse import unquote, urlsplit


class PageParser(HTMLParser):
    def __init__(self) -> None:
        super().__init__(convert_charrefs=True)
        self.identifiers: set[str] = set()
        self.references: list[tuple[str, str]] = []

    def handle_starttag(self, tag: str, attrs: list[tuple[str, str | None]]) -> None:
        values = dict(attrs)
        identifier = values.get("id")
        if identifier:
            self.identifiers.add(identifier)
        if tag == "a" and values.get("name"):
            self.identifiers.add(values["name"] or "")
        for attribute in ("href", "src", "poster"):
            value = values.get(attribute)
            if value:
                self.references.append((attribute, value))


def parse_page(path: Path) -> PageParser:
    parser = PageParser()
    parser.feed(path.read_text(encoding="utf-8"))
    parser.close()
    return parser


def resolve_local_target(root: Path, source: Path, reference: str) -> tuple[Path | None, str]:
    parts = urlsplit(reference.strip())
    if parts.scheme or parts.netloc or (not parts.path and not parts.fragment):
        return None, ""
    raw_path = unquote(parts.path)
    target = (root / raw_path.lstrip("/")) if raw_path.startswith("/") else (
        source.parent / raw_path if raw_path else source
    )
    target = target.resolve()
    if not target.is_relative_to(root):
        raise ValueError(f"route escapes site root: {reference}")
    if target.is_dir():
        candidates = (target / "index.html", target / "index.md", target / "README.md")
        target = next((candidate for candidate in candidates if candidate.is_file()), target / "index.html")
    elif not target.exists():
        if not target.suffix:
            candidates = (
                target / "index.html",
                target / "index.md",
                target / "README.md",
                target.with_suffix(".html"),
                target.with_suffix(".md"),
            )
            target = next((candidate for candidate in candidates if candidate.is_file()), target)
        elif target.suffix.lower() in {".html", ".htm"}:
            # GitHub Pages/Jekyll publishes Markdown sources as HTML routes.
            # Validate the source file when a link names that rendered route.
            markdown_source = target.with_suffix(".md")
            if markdown_source.is_file():
                target = markdown_source
    return target, unquote(parts.fragment)


def validate(root: Path) -> list[str]:
    root = root.resolve()
    pages = sorted(root.rglob("*.html"))
    parsed = {page: parse_page(page) for page in pages}
    errors: list[str] = []
    for source, parser in parsed.items():
        for attribute, reference in parser.references:
            try:
                target, fragment = resolve_local_target(root, source, reference)
            except ValueError as error:
                errors.append(f"{source.relative_to(root)}: {error}")
                continue
            if target is None:
                continue
            if not target.is_file():
                errors.append(f"{source.relative_to(root)}: missing local {attribute}: {reference}")
                continue
            if fragment and target.suffix.lower() in {".html", ".htm"}:
                target_parser = parsed.get(target)
                if target_parser is None:
                    target_parser = parse_page(target)
                    parsed[target] = target_parser
                if fragment not in target_parser.identifiers:
                    errors.append(
                        f"{source.relative_to(root)}: missing anchor #{fragment} in "
                        f"{target.relative_to(root)} (from {reference})"
                    )
    return errors


def main() -> int:
    root = Path(sys.argv[1] if len(sys.argv) > 1 else "docs")
    if not root.is_dir():
        print(f"Pages root does not exist: {root}", file=sys.stderr)
        return 2
    errors = validate(root)
    if errors:
        print("SURPS Pages route validation failed:")
        for error in errors:
            print(f" - {error}")
        return 1
    count = len(list(root.rglob("*.html")))
    print(f"Validated {count} HTML pages and all local href/src/poster routes and HTML anchors.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
