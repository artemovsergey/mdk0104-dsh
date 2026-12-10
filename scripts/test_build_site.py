#!/usr/bin/env python3
"""Тесты сборщика сайта: печать PDF не подменяется страницей ошибки Chrome."""

from __future__ import annotations

import sys
import unittest
from pathlib import Path

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))

import build_site


class PrintPdfTest(unittest.TestCase):
    def test_missing_page_is_not_printed(self) -> None:
        """Нет HTML — нет PDF: Chrome иначе напечатает ERR_FILE_NOT_FOUND."""
        pdf = build_site.ROOT / "dist" / "pdf" / "__missing__.pdf"
        pdf.unlink(missing_ok=True)

        result = build_site.print_pdf("chapter-01/__missing__.html", "dist/pdf/__missing__.pdf")

        self.assertIsNone(result)
        self.assertFalse(pdf.exists())


if __name__ == "__main__":
    unittest.main()
