#!/usr/bin/env python3
"""Собирает syllabus/rp.docx из syllabus/rp.yml по бланку колледжа.

Бланк `templates/rp-pm.docx` не содержит placeholders `{{ }}`, поэтому документ
строится заново: повторяются те же титульные реквизиты и тот же порядок
разделов, что в бланке. Отклонение от точного бланка зафиксировано в
`docs/rp-review.md`.

Запуск из корня репозитория предмета:
    python3 scripts/build_rp_docx.py
    python3 scripts/build_rp_docx.py --check   # только проверить, что вход читается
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
TEMPLATE = ROOT / "templates" / "rp-pm.docx"
OUT = ROOT / "syllabus" / "rp.docx"

INSTITUTION = (
    "Государственное бюджетное профессиональное образовательное учреждение "
    "«Ставропольский колледж связи имени Героя Советского Союза В.А. Петрова»"
)
MINISTRY = (
    "МИНИСТЕРСТВО ЭНЕРГЕТИКИ, ПРОМЫШЛЕННОСТИ И СВЯЗИ СТАВРОПОЛЬСКОГО КРАЯ"
)


def load(rel: str) -> dict:
    return yaml.safe_load((ROOT / rel).read_text(encoding="utf-8")) or {}


def set_base_style(doc: Document) -> None:
    style = doc.styles["Normal"]
    style.font.name = "Times New Roman"
    style.font.size = Pt(12)
    style.paragraph_format.space_after = Pt(0)
    style.paragraph_format.line_spacing = 1.15


def para(doc: Document, text: str = "", *, bold: bool = False,
         align: str = "justify", size: int = 12, space_before: int = 0,
         space_after: int = 0, italic: bool = False):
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
        run.italic = italic
        run.font.size = Pt(size)
        run.font.name = "Times New Roman"
    return p


def heading(doc: Document, text: str, level: int = 1) -> None:
    size = 14 if level == 1 else 12
    para(doc, text, bold=True, align="left", size=size,
         space_before=10 if level == 1 else 8, space_after=6)


def bullets(doc: Document, items: list[str]) -> None:
    for item in items:
        text = str(item).strip()
        p = para(doc, f"– {text}")
        p.paragraph_format.first_line_indent = Cm(0.75)


def row_cells(table, values: list[str]) -> None:
    row = table.add_row()
    for cell, value in zip(row.cells, values):
        cell.text = ""
        p = cell.paragraphs[0]
        p.alignment = WD_ALIGN_PARAGRAPH.LEFT
        run = p.add_run(str(value))
        run.font.size = Pt(10)
        run.font.name = "Times New Roman"


def table(doc: Document, header: list[str], rows: list[list[str]],
          widths: list[float] | None = None):
    out = doc.add_table(rows=1, cols=len(header))
    out.style = "Table Grid"
    out.alignment = WD_TABLE_ALIGNMENT.CENTER
    for cell, text in zip(out.rows[0].cells, header):
        cell.text = ""
        p = cell.paragraphs[0]
        p.alignment = WD_ALIGN_PARAGRAPH.CENTER
        run = p.add_run(str(text))
        run.bold = True
        run.font.size = Pt(10)
        run.font.name = "Times New Roman"
    for values in rows:
        row_cells(out, values)
    if widths:
        fixed_layout(out, widths)
    return out


def fixed_layout(out, widths: list[float]) -> None:
    """Жёсткая сетка столбцов: иначе Word и LibreOffice пересчитывают ширину."""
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


CONTENTS = [
    ("1. Паспорт рабочей программы профессионального модуля", "1. ПАСПОРТ"),
    ("1.1. Область применения программы", "1.1. Область применения"),
    ("1.2. Цели и задачи модуля — требования к результатам освоения",
     "1.2. Цели и задачи"),
    ("1.3. Рекомендуемое количество часов", "1.3. Рекомендуемое количество"),
    ("2. Результаты освоения профессионального модуля",
     "2. РЕЗУЛЬТАТЫ ОСВОЕНИЯ"),
    ("3. Структура и содержание профессионального модуля",
     "3. СТРУКТУРА И СОДЕРЖАНИЕ"),
    ("3.1. Тематический план профессионального модуля",
     "3.1. Тематический план"),
    ("3.2. Содержание обучения по профессиональному модулю",
     "3.2. Содержание обучения"),
    ("4. Условия реализации программы профессионального модуля",
     "4. УСЛОВИЯ РЕАЛИЗАЦИИ"),
    ("5. Контроль и оценка результатов освоения модуля",
     "5. КОНТРОЛЬ И ОЦЕНКА"),
]


def title_page(doc: Document, data: dict, pages: dict[str, str]) -> None:
    course = data.get("course") or {}
    hours = data.get("module_hours") or {}
    para(doc, MINISTRY, bold=True, align="center", size=11)
    para(doc, INSTITUTION, bold=True, align="center", size=11, space_after=18)
    para(doc, "УТВЕРЖДАЮ", align="right")
    para(doc, "Заместитель директора по учебно-воспитательной работе",
         align="right")
    para(doc, "________________ Е.В. Саклакова", align="right")
    para(doc, "«_____» _____________ 2026 года", align="right", space_after=24)

    para(doc, "РАБОЧАЯ ПРОГРАММА ПРОФЕССИОНАЛЬНОГО МОДУЛЯ",
         bold=True, align="center", space_before=24)
    para(doc, f"{course.get('code', '')} {course.get('title', '')}",
         bold=True, align="center", space_after=18)

    para(doc, f"специальности {course.get('specialty', '')} "
              "Информационные системы и программирование",
         align="center", space_after=24)

    para(doc, "Рабочая программа профессионального модуля разработана на основе "
              "федерального государственного образовательного стандарта среднего "
              "профессионального образования по специальности 09.02.07 "
              "«Информационные системы и программирование», утверждённого приказом "
              "Минобрнауки России от 09.12.2016 № 1547 (в редакции приказа "
              "Минпросвещения России от 17.12.2020 № 747), с учётом приказа "
              "Минпросвещения России от 01.09.2022 № 796 и учебного плана "
              "колледжа по группе ИБ-243 (год начала подготовки 2024, изменения "
              "2025 года).", space_after=12)

    para(doc, "Разработчик(и):", align="left", bold=True)
    para(doc, "С.В. Артёмов, преподаватель", align="left", space_after=12)

    para(doc, "Рабочая программа профессионального модуля рассмотрена "
              "на заседании цикловой комиссии ВТиЭМ", align="left")
    para(doc, "Протокол № 1 от «31» августа 2026 г.", align="left")
    para(doc, "Председатель _______________ / С.П. Лукьянова", align="left")
    para(doc, "Методист _______________ / Л.П. Антюфеева", align="left")
    para(doc, "Рассмотрено на заседании методического Совета", align="left")
    para(doc, "Протокол № 1 от «31» августа 2026 г.", align="left",
         space_after=12)
    doc.add_page_break()

    heading(doc, "СОДЕРЖАНИЕ")
    table(doc, ["Наименование разделов", "Стр."],
          [[title, pages.get(key, "")] for title, key in CONTENTS],
          widths=[15.0, 2.0])
    doc.add_page_break()


def section_passport(doc: Document, data: dict) -> None:
    course = data.get("course") or {}
    passport = data.get("passport") or {}
    hours = data.get("module_hours") or {}

    heading(doc, "1. ПАСПОРТ РАБОЧЕЙ ПРОГРАММЫ ПРОФЕССИОНАЛЬНОГО МОДУЛЯ")
    heading(doc, "1.1. Область применения программы", level=2)
    para(doc, str(passport.get("scope", "")).strip())
    para(doc, "Рабочая программа описывает модуль целиком. Междисциплинарный "
              "курс МДК 01.04 «Системное программирование» — раздел 4 программы "
              "объёмом 36 часов.", space_before=6)

    heading(doc, "1.2. Цели и задачи модуля — требования к результатам "
                 "освоения модуля", level=2)
    para(doc, "С целью овладения указанным видом профессиональной деятельности "
              "и соответствующими профессиональными компетенциями обучающийся "
              "в ходе освоения профессионального модуля должен:")
    for title, key in (("иметь практический опыт:", "experience"),
                       ("уметь:", "can"),
                       ("знать:", "know")):
        para(doc, title, bold=True, align="left", space_before=6)
        bullets(doc, list((passport.get("tasks") or {}).get(key) or []))

    heading(doc, "1.3. Рекомендуемое количество часов", level=2)
    rows = [
        ["Максимальная учебная нагрузка обучающегося", str(hours.get("auditorium", 0) + hours.get("selfstudy", 0) + hours.get("practice_up01", 0) + hours.get("practice_pp01", 0) + hours.get("consultation", 0) + hours.get("exam", 0))],
        ["Обязательная аудиторная нагрузка во взаимодействии с преподавателем", str(hours.get("auditorium", 0))],
        ["— теоретическое обучение", str(hours.get("auditorium_theory", 0))],
        ["— лабораторные и практические занятия", str(hours.get("auditorium_practice", 0))],
        ["Самостоятельная работа обучающегося", str(hours.get("selfstudy", 0))],
        ["Учебная практика (УП.01)", str(hours.get("practice_up01", 0))],
        ["Производственная практика по профилю специальности (ПП.01)", str(hours.get("practice_pp01", 0))],
        ["Консультации и промежуточная аттестация", str(hours.get("consultation", 0) + hours.get("exam", 0))],
    ]
    table(doc, ["Показатель", "Часов"], rows, widths=[14.4, 3.0])
    para(doc, "Арифметика часов: 214 + 14 + 36 + 72 + 28 = 364. "
              "Междисциплинарный курс МДК 01.04 — 36 часов: 34 часа аудиторных "
              "занятий (10 теории и 24 практики) и 2 часа самостоятельной работы.",
         space_before=6)
    para(doc, f"В том числе на итоговую аттестацию в форме экзамена "
              f"квалификационного — {hours.get('qualifying_exam', 0)} часов.",
         space_before=6)


def section_outcomes(doc: Document, data: dict) -> None:
    heading(doc, "2. РЕЗУЛЬТАТЫ ОСВОЕНИЯ ПРОФЕССИОНАЛЬНОГО МОДУЛЯ")
    para(doc, "Результатом освоения программы профессионального модуля является "
              "овладение обучающимися видом профессиональной деятельности "
              "«Разработка модулей программного обеспечения для компьютерных "
              "систем», в том числе профессиональными (ПК) и общими (ОК) "
              "компетенциями.")
    sections_per = {}
    for section in data.get("sections") or []:
        for code in section.get("outcomes") or []:
            sections_per.setdefault(str(code), []).append(str(section.get("number")))
    rows = []
    for item in data.get("outcomes") or []:
        code = str(item.get("code"))
        rows.append([code, str(item.get("text")), ", ".join(sorted(set(sections_per.get(code, []))))])
    table(doc, ["Код", "Наименование результата обучения", "Разделы"], rows,
          widths=[2.2, 12.4, 2.4])


def section_curriculum(doc: Document, data: dict) -> None:
    heading(doc, "3. СТРУКТУРА И СОДЕРЖАНИЕ ПРОФЕССИОНАЛЬНОГО МОДУЛЯ")
    heading(doc, "3.1. Тематический план профессионального модуля", level=2)
    para(doc, "Часы указаны в академических часах. СР — самостоятельная работа, "
              "УП/ПП — учебная и производственная практика, конс. — консультации "
              "и промежуточная аттестация.", space_after=4)
    rows = []
    total = [0, 0, 0, 0, 0, 0]
    for section in data.get("sections") or []:
        hours = section.get("hours") or {}
        kind = str(section.get("kind") or "mdk")
        theory = int(hours.get("theory", 0)) if kind == "mdk" else 0
        practice = int(hours.get("practice", 0)) if kind == "mdk" else 0
        selfstudy = int(hours.get("selfstudy", 0)) if kind == "mdk" else 0
        practice_ext = int(hours.get("total", 0)) if kind == "practice" else 0
        attest = (int(hours.get("consultation", 0)) + int(hours.get("exam", 0))
                  if kind == "attestation" else 0)
        values = [str(hours.get("total", 0)), str(theory), str(practice),
                  str(selfstudy), str(practice_ext), str(attest)]
        for index, value in enumerate(values):
            total[index] += int(value)
        rows.append([
            ", ".join(str(code) for code in section.get("outcomes") or []),
            f"{section.get('mdk', '')} {section.get('title', '')}",
            *values,
        ])
    rows.append(["", "Всего", *[str(value) for value in total]])
    table(doc, ["Коды", "Раздел", "Всего", "Теория", "Практика", "СР",
                "УП/ПП", "Конс. и экз."], rows,
          widths=[3.5, 4.6, 1.3, 1.5, 1.6, 1.2, 1.4, 2.4])

    heading(doc, "3.2. Содержание обучения по профессиональному модулю", level=2)
    para(doc, "Уровни освоения: 1 — ознакомительный (узнавание ранее изученных "
              "объектов, свойств); 2 — репродуктивный (выполнение деятельности по "
              "образцу, инструкции или под руководством); 3 — продуктивный "
              "(планирование и самостоятельное выполнение деятельности, решение "
              "проблемных задач).")
    for section in data.get("sections") or []:
        name = f"Раздел {section.get('number')}. {section.get('mdk', '')} " \
               f"{section.get('title', '')}"
        para(doc, f"{name} — {section.get('hours', {}).get('total', 0)} ч",
             bold=True, align="left", space_before=8)
        rows = []
        for index, topic in enumerate(section.get("topics") or [], start=1):
            hours = topic.get("hours") or {}
            rows.append([
                f"{section.get('number')}.{index}. {topic.get('title', '')}",
                str(topic.get("content", "")).strip(),
                str(hours.get("theory", 0)) if hours.get("theory") else "—",
                str(hours.get("practice", 0)) if hours.get("practice") else "—",
            ])
        table(doc, ["Тема", "Содержание учебного материала", "Теория, ч",
                    "Практика, ч"], rows,
              widths=[4.4, 9.3, 1.7, 1.8])


def section_conditions(doc: Document, data: dict) -> None:
    conditions = data.get("conditions") or {}
    heading(doc, "4. УСЛОВИЯ РЕАЛИЗАЦИИ ПРОГРАММЫ ПРОФЕССИОНАЛЬНОГО МОДУЛЯ")
    heading(doc, "4.1. Материально-техническое обеспечение", level=2)
    bullets(doc, conditions.get("material") or [])
    information = conditions.get("information") or {}
    heading(doc, "4.2. Информационное обеспечение обучения", level=2)
    for title, key in (("Основные источники:", "main"),
                       ("Дополнительные источники:", "additional"),
                       ("Интернет-ресурсы:", "internet")):
        para(doc, title, bold=True, align="left", space_before=6)
        for index, item in enumerate(information.get(key) or [], start=1):
            para(doc, f"{index}. {item}", align="justify")
    heading(doc, "4.3. Организация образовательного процесса", level=2)
    bullets(doc, conditions.get("organization") or [])
    heading(doc, "4.4. Кадровое обеспечение образовательного процесса", level=2)
    bullets(doc, conditions.get("personnel") or [])


def section_control(doc: Document, data: dict) -> None:
    heading(doc, "5. КОНТРОЛЬ И ОЦЕНКА РЕЗУЛЬТАТОВ ОСВОЕНИЯ "
                 "ПРОФЕССИОНАЛЬНОГО МОДУЛЯ")
    rows = [[str(item.get("outcome")), str(item.get("indicator")),
             str(item.get("method"))] for item in data.get("control") or []]
    table(doc, ["Результаты обучения (освоенные умения, усвоенные знания)",
                "Основные показатели оценки результата",
                "Формы и методы контроля и оценки"], rows,
          widths=[3.8, 7.6, 5.6])


def build(data: dict, pages: dict[str, str]) -> Document:
    doc = Document()
    set_base_style(doc)
    section = doc.sections[0]
    section.orientation = WD_ORIENT.PORTRAIT
    section.page_width, section.page_height = Cm(21.0), Cm(29.7)
    section.left_margin, section.right_margin = Cm(2.0), Cm(1.5)
    section.top_margin, section.bottom_margin = Cm(2.0), Cm(2.0)

    title_page(doc, data, pages)
    section_passport(doc, data)
    section_outcomes(doc, data)
    section_curriculum(doc, data)
    section_conditions(doc, data)
    section_control(doc, data)
    return doc


def norm(text: str) -> str:
    return " ".join(text.replace("\u00ad", "").split())


def resolve_pages() -> dict[str, str]:
    """Номера страниц для содержания: сборка → PDF → поиск заголовков."""
    import shutil
    import subprocess
    import tempfile

    if not shutil.which("soffice") or not shutil.which("pdftotext"):
        return {}
    pages: dict[str, str] = {}
    with tempfile.TemporaryDirectory() as tmp:
        source = Path(tmp) / "rp.docx"
        build(load("syllabus/rp.yml"), {}).save(source)
        try:
            subprocess.run(["soffice", "--headless", "--convert-to", "pdf",
                            "--outdir", tmp, str(source)],
                           check=True, capture_output=True, timeout=180)
        except (subprocess.SubprocessError, OSError):
            return {}
        pdf = Path(tmp) / "rp.pdf"
        if not pdf.exists():
            return {}
        total = 0
        out = subprocess.run(["pdfinfo", str(pdf)], capture_output=True,
                             text=True).stdout
        for line in out.splitlines():
            if line.startswith("Pages:"):
                total = int(line.split()[1])
        page_texts = {}
        skip: set[int] = set()
        for number in range(1, total + 1):
            text = subprocess.run(
                ["pdftotext", "-f", str(number), "-l", str(number), str(pdf), "-"],
                capture_output=True, text=True).stdout
            page_texts[number] = norm(text)
            if page_texts[number].startswith("СОДЕРЖАНИЕ"):
                skip.add(number)
        for _title, key in CONTENTS:
            needle = norm(key)
            for number in range(1, total + 1):
                if number in skip:
                    continue
                if needle in page_texts[number]:
                    pages[key] = str(number)
                    break
    return pages


def main() -> int:
    parser = argparse.ArgumentParser(description="Сборка syllabus/rp.docx из rp.yml")
    parser.add_argument("--check", action="store_true", help="только проверить вход")
    args = parser.parse_args()

    if not TEMPLATE.exists():
        print(f"ERROR: нет бланка {TEMPLATE.relative_to(ROOT)}", file=sys.stderr)
        return 1
    data = load("syllabus/rp.yml")
    if not (data.get("sections") and data.get("outcomes")):
        print("ERROR: syllabus/rp.yml не заполнен", file=sys.stderr)
        return 1
    if args.check:
        print("РП: вход читается, разделов "
              f"{len(data.get('sections') or [])}, результатов "
              f"{len(data.get('outcomes') or [])}")
        return 0

    pages = resolve_pages()
    build(data, pages).save(OUT)
    filled = len([value for value in pages.values() if value])
    print(f"РП: собран {OUT.relative_to(ROOT)}; номеров страниц в содержании: "
          f"{filled} из {len(CONTENTS)}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
