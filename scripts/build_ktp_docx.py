#!/usr/bin/env python3
"""Собирает syllabus/ktp.docx из syllabus/ktp.yml по форме колледжа.

Форма — из `templates/ktp.docx`: титульный блок с утверждением, объём часов,
таблица занятий по разделам, источники. Бланк не содержит placeholders, поэтому
документ строится заново с теми же реквизитами; отклонение зафиксировано в
`docs/ktp-review.md`.

Запуск из корня репозитория предмета:
    python3 scripts/build_ktp_docx.py
    python3 scripts/build_ktp_docx.py --check
"""

from __future__ import annotations

import argparse
import sys
from pathlib import Path

import yaml
from docx import Document
from docx.enum.section import WD_ORIENT
from docx.enum.table import WD_TABLE_ALIGNMENT
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.shared import Cm, Pt

ROOT = Path(__file__).resolve().parent.parent
TEMPLATE = ROOT / "templates" / "ktp.docx"
OUT = ROOT / "syllabus" / "ktp.docx"

MINISTRY = (
    "МИНИСТЕРСТВО ЭНЕРГЕТИКИ, ПРОМЫШЛЕННОСТИ И СВЯЗИ СТАВРОПОЛЬСКОГО КРАЯ"
)
INSTITUTION = (
    "Государственное бюджетное профессиональное образовательное учреждение "
    "«Ставропольский колледж связи имени Героя Советского Союза В.А. Петрова»"
)
KIND_LABELS = {
    "lecture": "Лекция",
    "practice": "Практическая работа",
    "selfstudy": "Самостоятельная работа",
    "lab": "Лабораторная работа",
}


def load(rel: str) -> dict:
    return yaml.safe_load((ROOT / rel).read_text(encoding="utf-8")) or {}


def para(doc: Document, text: str = "", *, bold: bool = False,
         align: str = "left", size: int = 11, space_before: int = 0,
         space_after: int = 0):
    p = doc.add_paragraph()
    p.alignment = {
        "justify": WD_ALIGN_PARAGRAPH.JUSTIFY,
        "center": WD_ALIGN_PARAGRAPH.CENTER,
        "left": WD_ALIGN_PARAGRAPH.LEFT,
        "right": WD_ALIGN_PARAGRAPH.RIGHT,
    }[align]
    p.paragraph_format.space_before = Pt(space_before)
    p.paragraph_format.space_after = Pt(space_after)
    if text:
        run = p.add_run(text)
        run.bold = bold
        run.font.size = Pt(size)
        run.font.name = "Times New Roman"
    return p


def fixed_layout(out, widths: list[float]) -> None:
    from docx.oxml import OxmlElement
    from docx.oxml.ns import qn

    out.autofit = False
    table_pr = out._tbl.tblPr
    layout = table_pr.find(qn("w:tblLayout"))
    if layout is None:
        layout = OxmlElement("w:tblLayout")
        table_pr.append(layout)
    layout.set(qn("w:type"), "fixed")
    for index, width in enumerate(widths):
        if index >= len(out.columns):
            break
        out.columns[index].width = Cm(width)
        for cell in out.columns[index].cells:
            cell.width = Cm(width)


def make_table(doc: Document, header: list[str], widths: list[float]):
    out = doc.add_table(rows=1, cols=len(header))
    out.style = "Table Grid"
    out.alignment = WD_TABLE_ALIGNMENT.CENTER
    for cell, text in zip(out.rows[0].cells, header):
        cell.text = ""
        p = cell.paragraphs[0]
        p.alignment = WD_ALIGN_PARAGRAPH.CENTER
        run = p.add_run(str(text))
        run.bold = True
        run.font.size = Pt(9)
        run.font.name = "Times New Roman"
    fixed_layout(out, widths)
    return out


def add_row(out, values: list[str], *, bold: bool = False,
            center: list[int] | None = None, size: int = 9) -> None:
    row = out.add_row()
    center = center or []
    for index, (cell, value) in enumerate(zip(row.cells, values)):
        cell.text = ""
        p = cell.paragraphs[0]
        p.alignment = (WD_ALIGN_PARAGRAPH.CENTER if index in center
                       else WD_ALIGN_PARAGRAPH.LEFT)
        run = p.add_run(str(value))
        run.bold = bold
        run.font.size = Pt(size)
        run.font.name = "Times New Roman"


def header_block(doc: Document, data: dict) -> None:
    course = data.get("course") or {}
    header = data.get("header") or {}
    hours = data.get("hours") or {}

    para(doc, MINISTRY, bold=True, align="center", size=10)
    para(doc, INSTITUTION, bold=True, align="center", size=10, space_after=10)
    para(doc, "УТВЕРЖДАЮ", align="right")
    para(doc, "Заместитель директора по учебно-воспитательной работе",
         align="right")
    para(doc, "________________ Е.В. Саклакова", align="right")
    para(doc, "«_____» _____________ 2026 года", align="right", space_after=10)

    para(doc, "Календарно-тематический план", bold=True, align="center",
         size=14)
    para(doc, "по профессиональному модулю", align="center")
    para(doc, "ПМ.01 «Разработка модулей программного обеспечения для "
              "компьютерных систем»", align="center")
    para(doc, f"{course.get('code', '')} «{course.get('title', '')}»",
         bold=True, align="center", space_after=8)
    para(doc, f"на семестр {course.get('semester', '')}    "
              f"{course.get('year', '')} учебный год    "
              f"курс {course.get('study_year', '')}    "
              f"группа {course.get('group', '')}".replace("ИБ-", "ИБ"),
         align="center")
    para(doc, f"Преподаватель: {course.get('teacher', '')}", align="center")
    para(doc, f"Курс {course.get('study_year', '')}, Специальность "
              f"{course.get('specialty', '')} «Информационные системы и "
              f"программирование»", align="center", space_after=8)

    volume = doc.add_table(rows=0, cols=2)
    volume.style = "Table Grid"
    volume.alignment = WD_TABLE_ALIGNMENT.LEFT
    rows = [
        ("Общее количество часов", str(hours.get("total", 0))),
        ("в том числе во взаимодействии с преподавателем",
         str(hours.get("teacher", 0))),
        ("из них теоретические занятия", str(hours.get("theory", 0))),
        ("практические занятия", str(hours.get("practice", 0))),
        ("без взаимодействия с преподавателем (самостоятельная работа)",
         str(hours.get("selfstudy", 0))),
    ]
    for title, value in rows:
        row = volume.add_row()
        row.cells[0].text = ""
        row.cells[1].text = ""
        p = row.cells[0].paragraphs[0]
        run = p.add_run(title)
        run.font.size = Pt(9)
        run.font.name = "Times New Roman"
        p2 = row.cells[1].paragraphs[0]
        p2.alignment = WD_ALIGN_PARAGRAPH.CENTER
        run2 = p2.add_run(value)
        run2.font.size = Pt(9)
        run2.font.name = "Times New Roman"
    fixed_layout(volume, [10.0, 3.0])

    para(doc, "Составлен в соответствии с федеральным государственным "
              "образовательным стандартом по специальности и утверждённой "
              "рабочей программой профессионального модуля.", space_before=6)
    para(doc, "", space_after=4)
    para(doc, f"Рассмотрено на заседании цикловой комиссии "
              f"{header.get('considered_at', '')}", align="left")
    para(doc, f"Протокол {header.get('protocol', '')}", align="left")
    para(doc, f"Методист _______________ {header.get('methodist', '')}",
         align="left")
    para(doc, f"Зам. председателя _______________ "
              f"{header.get('chairman', '')}", align="left", space_after=8)


def lessons_table(doc: Document, data: dict) -> None:
    widths = [1.2, 8.6, 1.2, 3.0, 5.4, 4.6]
    out = make_table(doc, ["№", "Наименование разделов и тем", "Часы",
                           "Тип, вид занятия", "Наглядные пособия и ТСО",
                           "Источник"], widths)
    number = 0
    for section in data.get("sections") or []:
        row = out.add_row()
        merged = row.cells[0].merge(row.cells[-1])
        merged.text = ""
        p = merged.paragraphs[0]
        run = p.add_run(f"Раздел {section.get('number')}. "
                        f"{section.get('title', '')}")
        run.bold = True
        run.font.size = Pt(9)
        run.font.name = "Times New Roman"
        for lesson in section.get("lessons") or []:
            number += 1
            add_row(out, [
                str(lesson.get("number", number)),
                str(lesson.get("title", "")),
                str(lesson.get("hours", 0)),
                KIND_LABELS.get(str(lesson.get("kind")), str(lesson.get("kind"))),
                str(lesson.get("visual", "")),
                str(lesson.get("source", "")),
            ], center=[0, 2, 3])


def sources_block(doc: Document, data: dict) -> None:
    sources = (load("syllabus/sources.yml") or {}).get("lists") or {}
    if not sources:
        return
    para(doc, "Источники", bold=True, align="left", space_before=10)
    for title, key in (("Основная литература:", "main"),
                       ("Дополнительная литература:", "additional"),
                       ("Интернет-ресурсы:", "internet")):
        items = sources.get(key) or []
        if not items:
            continue
        para(doc, title, bold=True, align="left", space_before=4)
        for item in items:
            para(doc, str(item), align="left", size=10)


def main() -> int:
    parser = argparse.ArgumentParser(description="Сборка syllabus/ktp.docx из ktp.yml")
    parser.add_argument("--check", action="store_true", help="только проверить вход")
    args = parser.parse_args()

    if not TEMPLATE.exists():
        print(f"ERROR: нет формы {TEMPLATE.relative_to(ROOT)}", file=sys.stderr)
        return 1
    data = load("syllabus/ktp.yml")
    lessons = [lesson for section in data.get("sections") or []
               for lesson in section.get("lessons") or []]
    if not lessons:
        print("ERROR: syllabus/ktp.yml не заполнен", file=sys.stderr)
        return 1
    if args.check:
        print(f"КТП: вход читается, занятий {len(lessons)}")
        return 0

    doc = Document()
    style = doc.styles["Normal"]
    style.font.name = "Times New Roman"
    style.font.size = Pt(11)
    style.paragraph_format.space_after = Pt(0)
    style.paragraph_format.line_spacing = 1.0

    page = doc.sections[0]
    page.orientation = WD_ORIENT.LANDSCAPE
    page.page_width, page.page_height = Cm(29.7), Cm(21.0)
    page.left_margin, page.right_margin = Cm(1.5), Cm(1.0)
    page.top_margin, page.bottom_margin = Cm(1.2), Cm(1.2)

    header_block(doc, data)
    doc.add_page_break()
    lessons_table(doc, data)
    sources_block(doc, data)
    doc.save(OUT)
    print(f"КТП: собран {OUT.relative_to(ROOT)}; занятий {len(lessons)}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
