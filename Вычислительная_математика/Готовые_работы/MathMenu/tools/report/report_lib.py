# -*- coding: utf-8 -*-
"""Сборка отчёта по лабораторной работе № 4 (MathMenu): численное интегрирование и ДУ."""

import json
import os
import re
import sys

from docx import Document
from docx.enum.section import WD_SECTION
from docx.enum.table import WD_TABLE_ALIGNMENT, WD_ALIGN_VERTICAL
from docx.enum.text import (WD_ALIGN_PARAGRAPH, WD_TAB_ALIGNMENT, WD_TAB_LEADER,
                            WD_LINE_SPACING)
from docx.oxml import OxmlElement, parse_xml
from docx.oxml.ns import nsdecls, qn
from docx.shared import Cm, Pt, RGBColor

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import omml

ROOT = r"C:\Users\DEN\source\repos\MathMenu — копия"
SHOTS = os.path.join(ROOT, "docs", "screenshots")
OUT = os.path.join(ROOT, "docs", "Королев Д.А. ИВТ-1 ЛР-4.docx")
PAGES_JSON = os.path.join(ROOT, "tools", "report", "pages.json")

TEXT_WIDTH = 16.5  # см


# --------------------------------------------------------------------------
# низкоуровневые помощники
# --------------------------------------------------------------------------

def _set_run_font(run, name="Times New Roman", size=None):
    run.font.name = name
    rpr = run._element.get_or_add_rPr()
    rfonts = rpr.find(qn("w:rFonts"))
    if rfonts is None:
        rfonts = OxmlElement("w:rFonts")
        rpr.insert(0, rfonts)
    rfonts.set(qn("w:ascii"), name)
    rfonts.set(qn("w:hAnsi"), name)
    rfonts.set(qn("w:cs"), name)
    if size is not None:
        run.font.size = Pt(size)


def _no_indent(p):
    p.paragraph_format.first_line_indent = Cm(0)
    p.paragraph_format.left_indent = Cm(0)


def _para(doc, align=WD_ALIGN_PARAGRAPH.JUSTIFY, indent=1.25, size=None,
          space_before=0, space_after=0, line=1.5, keep_next=False):
    p = doc.add_paragraph()
    pf = p.paragraph_format
    pf.alignment = align
    pf.first_line_indent = Cm(indent)
    pf.left_indent = Cm(0)
    pf.line_spacing = line
    pf.space_before = Pt(space_before)
    pf.space_after = Pt(space_after)
    pf.keep_with_next = keep_next
    return p


def _add_text(p, text, bold=False, italic=False, size=None, underline=False):
    """Добавляет текст, разбивая его по $...$ на обычный текст и формулы."""
    for i, chunk in enumerate(text.split("$")):
        if not chunk:
            continue
        if i % 2 == 1:
            p._p.append(parse_xml(omml.omath_xml(chunk)))
        else:
            run = p.add_run(chunk)
            _set_run_font(run, size=size)
            run.bold = bold
            run.italic = italic
            run.underline = underline


def P(doc, text, indent=1.25, align=WD_ALIGN_PARAGRAPH.JUSTIFY, bold=False,
      size=None, space_before=0, space_after=0, keep_next=False):
    p = _para(doc, align=align, indent=indent, size=size,
              space_before=space_before, space_after=space_after, keep_next=keep_next)
    _add_text(p, text, bold=bold, size=size)
    return p


def LEAD(doc, head, text, indent=1.25, space_after=0):
    """Абзац с полужирным началом: «Цель: ...»."""
    p = _para(doc, indent=indent, space_after=space_after)
    run = p.add_run(head)
    _set_run_font(run)
    run.bold = True
    _add_text(p, text)
    return p


def BULLET(doc, text):
    p = _para(doc, indent=0)
    pf = p.paragraph_format
    pf.left_indent = Cm(2.5)
    pf.first_line_indent = Cm(-1.25)
    pf.space_after = Pt(0)
    _add_text(p, "\u2022  " + text)
    return p


def H1(doc, text, page_break=False):
    if page_break:
        doc.add_page_break()
    p = _para(doc, align=WD_ALIGN_PARAGRAPH.LEFT, indent=1.25,
              space_before=12, space_after=6, keep_next=True)
    run = p.add_run(text)
    _set_run_font(run)
    run.bold = True
    return p


def H2(doc, text):
    p = _para(doc, align=WD_ALIGN_PARAGRAPH.LEFT, indent=1.25,
              space_before=10, space_after=4, keep_next=True)
    run = p.add_run(text)
    _set_run_font(run)
    run.bold = True
    return p


def PAGE_BREAK(doc):
    doc.add_page_break()


def FORMULA(doc, number, latex=None, lines=None, brace=False, space=6):
    p = doc.add_paragraph()
    pf = p.paragraph_format
    pf.first_line_indent = Cm(0)
    pf.left_indent = Cm(0)
    pf.alignment = WD_ALIGN_PARAGRAPH.LEFT
    pf.line_spacing = 1.0
    pf.space_before = Pt(space)
    pf.space_after = Pt(space)
    pf.tab_stops.add_tab_stop(Cm(TEXT_WIDTH / 2), WD_TAB_ALIGNMENT.CENTER)
    pf.tab_stops.add_tab_stop(Cm(TEXT_WIDTH), WD_TAB_ALIGNMENT.RIGHT)
    p.add_run("\t")
    if latex is not None:
        p._p.append(parse_xml(omml.omath_xml(latex)))
    else:
        p._p.append(parse_xml(omml.omath_block_xml(lines, brace=brace)))
    run = p.add_run("\t(" + str(number) + ")")
    _set_run_font(run)
    return p


def FIGURE(doc, filename, caption, width=15.2):
    p = doc.add_paragraph()
    pf = p.paragraph_format
    pf.alignment = WD_ALIGN_PARAGRAPH.CENTER
    pf.first_line_indent = Cm(0)
    pf.left_indent = Cm(0)
    pf.space_before = Pt(6)
    pf.space_after = Pt(3)
    pf.line_spacing = 1.0
    pf.keep_with_next = True
    p.add_run().add_picture(os.path.join(SHOTS, filename), width=Cm(width))
    cap = _para(doc, align=WD_ALIGN_PARAGRAPH.CENTER, indent=0, space_after=10, line=1.0)
    run = cap.add_run(caption)
    _set_run_font(run)
    return p


def _cell_text(cell, text, bold=False, align=WD_ALIGN_PARAGRAPH.LEFT, size=12,
               keep_next=False):
    cell.vertical_alignment = WD_ALIGN_VERTICAL.CENTER
    p = cell.paragraphs[0]
    pf = p.paragraph_format
    pf.alignment = align
    pf.first_line_indent = Cm(0)
    pf.left_indent = Cm(0)
    pf.line_spacing = 1.0
    pf.space_before = Pt(2)
    pf.space_after = Pt(2)
    pf.keep_with_next = keep_next
    run = p.add_run(text)
    _set_run_font(run, size=size)
    run.bold = bold


def TABLE(doc, caption, headers, rows, widths, align_body=None, size=12):
    cap = _para(doc, align=WD_ALIGN_PARAGRAPH.LEFT, indent=0,
                space_before=8, space_after=4, line=1.0, keep_next=True)
    run = cap.add_run(caption)
    _set_run_font(run)

    table = doc.add_table(rows=len(rows) + 1, cols=len(headers))
    table.style = "Table Grid"
    table.alignment = WD_TABLE_ALIGNMENT.CENTER
    table.autofit = False

    tbl = table._tbl
    tblPr = tbl.tblPr

    tblW = OxmlElement("w:tblW")
    tblW.set(qn("w:w"), str(int(sum(widths) * 567)))
    tblW.set(qn("w:type"), "dxa")
    tblPr.append(tblW)

    layout = OxmlElement("w:tblLayout")
    layout.set(qn("w:type"), "fixed")
    tblPr.append(layout)

    mar = OxmlElement("w:tblCellMar")
    for side, value in (("top", "0"), ("left", "60"), ("bottom", "0"), ("right", "60")):
        el = OxmlElement("w:" + side)
        el.set(qn("w:w"), value)
        el.set(qn("w:type"), "dxa")
        mar.append(el)
    tblPr.append(mar)

    grid = tbl.find(qn("w:tblGrid"))
    if grid is not None:
        for grid_col, width in zip(grid.findall(qn("w:gridCol")), widths):
            grid_col.set(qn("w:w"), str(int(width * 567)))

    for j, head in enumerate(headers):
        _cell_text(table.rows[0].cells[j], head, bold=True,
                   align=WD_ALIGN_PARAGRAPH.CENTER, size=size, keep_next=True)

    for i, row in enumerate(rows, start=1):
        for j, value in enumerate(row):
            align = WD_ALIGN_PARAGRAPH.LEFT
            if align_body and j < len(align_body):
                align = align_body[j]
            _cell_text(table.rows[i].cells[j], str(value), align=align, size=size,
                       keep_next=(i < len(rows)))

    for row in table.rows:
        trPr = row._tr.get_or_add_trPr()
        cant = OxmlElement("w:cantSplit")
        trPr.append(cant)
        for j, cell in enumerate(row.cells):
            cell.width = Cm(widths[j])

    trPr = table.rows[0]._tr.get_or_add_trPr()
    header = OxmlElement("w:tblHeader")
    header.set(qn("w:val"), "true")
    trPr.append(header)

    spacer = doc.add_paragraph()
    _no_indent(spacer)
    spacer.paragraph_format.space_after = Pt(6)
    spacer.paragraph_format.line_spacing = 1.0
    pPr = spacer._p.get_or_add_pPr()
    rPr = OxmlElement("w:rPr")
    sz = OxmlElement("w:sz")
    sz.set(qn("w:val"), "12")
    rPr.append(sz)
    pPr.append(rPr)
    return table


def LISTING(doc, lines, size=9):
    for i, line in enumerate(lines):
        p = doc.add_paragraph()
        pf = p.paragraph_format
        pf.first_line_indent = Cm(0)
        pf.left_indent = Cm(0)
        pf.alignment = WD_ALIGN_PARAGRAPH.LEFT
        pf.line_spacing = 1.0
        pf.space_before = Pt(0)
        pf.space_after = Pt(0)
        pf.keep_with_next = i < len(lines) - 1
        run = p.add_run(line if line else " ")
        _set_run_font(run, name="Consolas", size=size)


def add_page_field(paragraph):
    run = paragraph.add_run()
    fld_begin = OxmlElement("w:fldChar")
    fld_begin.set(qn("w:fldCharType"), "begin")
    instr = OxmlElement("w:instrText")
    instr.set(qn("xml:space"), "preserve")
    instr.text = " PAGE "
    fld_sep = OxmlElement("w:fldChar")
    fld_sep.set(qn("w:fldCharType"), "separate")
    txt = OxmlElement("w:t")
    txt.text = "1"
    fld_end = OxmlElement("w:fldChar")
    fld_end.set(qn("w:fldCharType"), "end")
    run._r.append(fld_begin)
    run._r.append(instr)
    run._r.append(fld_sep)
    run._r.append(txt)
    run._r.append(fld_end)
    _set_run_font(run, size=12)


# --------------------------------------------------------------------------
# оглавление
# --------------------------------------------------------------------------

TOC = [
    (1, "1 Постановка задачи"),
    (1, "2 Средства разработки и обоснование выбора"),
    (1, "3 Математические модели"),
    (2, "3.1 Численное интегрирование"),
    (2, "3.2 Переменный шаг: метод Рунге и адаптивный алгоритм"),
    (2, "3.3 ОДУ первого порядка"),
    (2, "3.4 ОДУ второго порядка"),
    (2, "3.5 Система трёх дифференциальных уравнений"),
    (1, "4 Функционал приложения"),
    (2, "4.1 Структура приложения"),
    (2, "4.2 Главное меню"),
    (2, "4.3 Численное интегрирование"),
    (2, "4.4 Переменный шаг"),
    (2, "4.5 Дифференциальные уравнения"),
    (2, "4.6 Сравнение методов и подбор шага"),
    (2, "4.7 Построение графиков"),
    (1, "5 Результаты и проверка точности"),
    (1, "6 Заключение"),
    (1, "Список использованных источников"),
    (1, "Приложение А"),
]

