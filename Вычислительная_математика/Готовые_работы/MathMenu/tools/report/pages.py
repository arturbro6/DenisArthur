# -*- coding: utf-8 -*-
"""Определение номеров страниц заголовков по PDF и запись в pages.json."""

import json
import os
import re
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import pdftext
from report_lib import TOC, PAGES_JSON


def norm(text):
    text = text.lower().replace("ё", "е")
    return re.sub(r"\s+", "", text)


def main(pdf_path):
    texts = pdftext.extract_pages(pdf_path)
    norm_pages = [norm(t) for t in texts]

    toc_end = 0
    for i, t in enumerate(norm_pages):
        if "содержание" in t:
            toc_end = i
            break

    pages = {"1 Постановка задачи": 1}

    for level, text in TOC:
        if text.startswith("1 "):
            continue
        needle = norm(text)
        for i in range(toc_end + 1, len(norm_pages)):
            if needle in norm_pages[i]:
                pages[text] = i + 1
                break

    with open(PAGES_JSON, "w", encoding="utf-8") as f:
        json.dump(pages, f, ensure_ascii=False, indent=1)

    print("pages:", len(texts))
    for level, text in TOC:
        print(("  " if level == 2 else "") + text, "->", pages.get(text, "?"))
    missing = [t for _, t in TOC if t not in pages]
    if missing:
        print("NOT FOUND:", missing)


if __name__ == "__main__":
    main(sys.argv[1])
