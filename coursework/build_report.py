"""Сборка итоговой пояснительной записки проекта автосалона."""

from __future__ import annotations

from pathlib import Path
from textwrap import wrap
from math import hypot

from docx import Document
from docx.enum.section import WD_SECTION
from docx.enum.table import WD_CELL_VERTICAL_ALIGNMENT, WD_TABLE_ALIGNMENT
from docx.enum.text import WD_ALIGN_PARAGRAPH, WD_BREAK, WD_LINE_SPACING
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Cm, Pt, RGBColor
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent
IMAGES = ROOT / "images"
OUTPUT = ROOT / "Курсовая-Автосалон.docx"
FONT = "Times New Roman"
NAVY = "213A32"
LIME = "C8E65D"
GRAY = "E9EEEA"
TEXT = "202724"


def font(size: int, bold: bool = False) -> ImageFont.FreeTypeFont:
    filename = "arialbd.ttf" if bold else "arial.ttf"
    path = Path("C:/Windows/Fonts") / filename
    if not path.exists():
        path = Path("C:/Windows/Fonts/Arial.ttf")
    return ImageFont.truetype(str(path), size)


def draw_diagram(name: str, title: str, boxes: list[tuple[int, int, int, int, str]], arrows: list[tuple[int, int, int, int]]) -> Path:
    im = Image.new("RGB", (1800, 1000), "white")
    d = ImageDraw.Draw(im)
    d.text((70, 45), title, font=font(42, True), fill=f"#{NAVY}")
    regular, bold = font(28), font(30, True)
    for x1, y1, x2, y2, label in boxes:
        d.rounded_rectangle((x1, y1, x2, y2), radius=22, fill=f"#{GRAY}", outline=f"#{NAVY}", width=4)
        lines = label.split("\n")
        heights = sum(d.textbbox((0, 0), line, font=regular)[3] - d.textbbox((0, 0), line, font=regular)[1] + 12 for line in lines)
        y = (y1 + y2 - heights) / 2
        for line in lines:
            tw = d.textbbox((0, 0), line, font=regular)[2]
            d.text(((x1 + x2 - tw) / 2, y), line, font=regular, fill=f"#{TEXT}")
            y += 44
    for x1, y1, x2, y2 in arrows:
        d.line((x1, y1, x2, y2), fill=f"#{NAVY}", width=5)
        length = max(hypot(x2 - x1, y2 - y1), 1)
        ux, uy = (x2 - x1) / length, (y2 - y1) / length
        base_x, base_y = x2 - 22 * ux, y2 - 22 * uy
        px, py = -uy * 12, ux * 12
        d.polygon([(x2, y2), (base_x + px, base_y + py), (base_x - px, base_y - py)], fill=f"#{NAVY}")
    path = IMAGES / f"{name}.png"
    im.save(path, dpi=(160, 160))
    return path


def draw_postgres_erd() -> Path:
    """Draw database tables in a PostgreSQL/pgAdmin-style schema view."""
    im = Image.new("RGB", (2400, 1300), "#F4F7F5")
    d = ImageDraw.Draw(im)
    d.text((70, 38), "ER-модель PostgreSQL", font=font(48, True), fill=f"#{NAVY}")
    regular, bold = font(27), font(30, True)
    small = font(22)
    header_h, row_h, table_w = 72, 58, 660
    tables = {
        "Vehicles": (70, 205, [
            ("Id", "integer", "PK"), ("Version", "integer", ""),
            ("Vin", "varchar(17)", "UQ"), ("Brand", "varchar(80)", ""),
            ("Model", "varchar(120)", ""), ("Year", "integer", ""),
            ("Mileage", "integer", ""), ("PriceKopecks", "bigint", ""),
            ("Status", "varchar(20)", ""),
        ]),
        "PurchaseRequests": (870, 205, [
            ("Id", "integer", "PK"), ("VehicleId", "integer", "FK"),
            ("Version", "integer", ""), ("CustomerName", "varchar(160)", ""),
            ("CustomerPhone", "varchar(40)", ""), ("CreatedAtUtc", "timestamptz", ""),
            ("Status", "varchar(20)", ""), ("AgreedPriceKopecks", "bigint NULL", ""),
        ]),
        "Sales": (1670, 205, [
            ("Id", "integer", "PK"), ("VehicleId", "integer", "FK UQ"),
            ("PurchaseRequestId", "integer", "FK UQ"), ("AmountKopecks", "bigint", ""),
            ("SoldAtUtc", "timestamptz", ""), ("ManagerId", "varchar(450)", ""),
        ]),
    }
    bounds = {}
    for name, (x, y, fields) in tables.items():
        h = header_h + row_h * len(fields)
        bounds[name] = (x, y, x + table_w, y + h)
        d.rounded_rectangle(bounds[name], radius=10, fill="white", outline="#9AA9A1", width=3)
        d.rounded_rectangle((x, y, x + table_w, y + header_h), radius=10, fill=f"#{NAVY}")
        d.rectangle((x, y + header_h - 12, x + table_w, y + header_h), fill=f"#{NAVY}")
        d.text((x + 22, y + 15), f"public.{name}", font=bold, fill="white")
        for i, (column, datatype, key) in enumerate(fields):
            top = y + header_h + i * row_h
            if i % 2 == 0:
                d.rectangle((x + 2, top, x + table_w - 2, top + row_h), fill="#F0F4F1")
            d.line((x, top, x + table_w, top), fill="#D6DED9", width=1)
            d.text((x + 22, top + 12), column, font=regular, fill=f"#{TEXT}")
            d.text((x + 345, top + 14), datatype, font=small, fill="#617168")
            if key:
                d.text((x + table_w - 100, top + 14), key, font=font(20, True), fill="#356B52")

    # Cardinalities follow the configured foreign keys and unique indexes:
    # Vehicle 1 -> 0..N requests; Vehicle 1 -> 0..1 sales;
    # PurchaseRequest 1 -> 0..1 sale.
    vx, vy, _, _ = bounds["Vehicles"]
    px, py, _, _ = bounds["PurchaseRequests"]
    sx, sy, _, _ = bounds["Sales"]
    id_y = vy + header_h + row_h // 2
    req_fk_y = py + header_h + row_h + row_h // 2
    sale_vehicle_y = sy + header_h + row_h + row_h // 2
    sale_request_y = sale_vehicle_y + row_h
    green = "#376B52"
    def relationship(points, source_cardinality, target_cardinality, source_label_xy, target_label_xy):
        d.line(points, fill=green, width=5, joint="curve")
        # Crow's Foot end marker: | = exactly one, O| = zero or one, O< = zero or many.
        def marker(point, toward_line, cardinality):
            ux, uy = toward_line
            length = max(hypot(ux, uy), 1)
            ux, uy = ux / length, uy / length
            px_, py_ = -uy, ux
            if cardinality == "1":
                cx, cy = point[0] + ux * 9, point[1] + uy * 9
                d.line((cx - px_*13, cy - py_*13, cx + px_*13, cy + py_*13), fill=green, width=5)
            elif cardinality == "0..1":
                cx, cy = point[0] + ux * 13, point[1] + uy * 13
                d.ellipse((cx-7, cy-7, cx+7, cy+7), outline=green, width=4)
                bx, by = point[0] + ux * 31, point[1] + uy * 31
                d.line((bx - px_*13, by - py_*13, bx + px_*13, by + py_*13), fill=green, width=5)
            else:  # 0..N
                jx, jy = point[0] + ux * 18, point[1] + uy * 18
                d.line((point[0]+ux*3, point[1]+uy*3, jx+px_*13, jy+py_*13), fill=green, width=4)
                d.line((point[0]+ux*3, point[1]+uy*3, jx-px_*13, jy-py_*13), fill=green, width=4)
                d.line((point[0]+ux*3, point[1]+uy*3, jx+ux*15, jy+uy*15), fill=green, width=4)
                cx, cy = point[0] + ux * 43, point[1] + uy * 43
                d.ellipse((cx-7, cy-7, cx+7, cy+7), outline=green, width=4)
        marker(points[0], (points[1][0]-points[0][0], points[1][1]-points[0][1]), source_cardinality)
        marker(points[-1], (points[-2][0]-points[-1][0], points[-2][1]-points[-1][1]), target_cardinality)
        for label, (lx, ly) in ((source_cardinality, source_label_xy), (target_cardinality, target_label_xy)):
            tw = d.textbbox((0, 0), label, font=font(20, True))[2]
            d.rounded_rectangle((lx-5, ly-3, lx+tw+5, ly+27), radius=6, fill="#F4F7F5")
            d.text((lx, ly), label, font=font(20, True), fill=green)

    relationship([(vx + table_w, id_y), (px, req_fk_y)], "1", "0..N", (742, 268), (808, 342))
    relationship([(px + table_w, py + header_h + row_h // 2), (sx, sale_request_y)], "1", "0..1", (1540, 268), (1590, 405))
    # Unique Sales.VehicleId gives at most one sale for each vehicle.
    bottom = max(b[3] for b in bounds.values()) + 90
    relationship([(vx + table_w // 2, bounds["Vehicles"][3]), (vx + table_w // 2, bottom),
                  (sx + table_w // 2, bottom), (sx + table_w // 2, bounds["Sales"][3])],
                 "1", "0..1", (365, bottom + 12), (1980, bottom + 12))
    d.text((70, 1135), "PK — первичный ключ     FK — внешний ключ     UQ — уникальный индекс",
           font=font(24), fill="#52645A")
    d.text((70, 1180), "Кратность: Vehicle 1 — 0..N PurchaseRequests; PurchaseRequest 1 — 0..1 Sale; Vehicle 1 — 0..1 Sale.",
           font=font(24), fill="#52645A")
    path = IMAGES / "er-model.png"
    im.save(path, dpi=(160, 160))
    return path


def create_diagrams() -> dict[str, Path]:
    IMAGES.mkdir(exist_ok=True)
    result: dict[str, Path] = {}
    result["architecture"] = draw_diagram(
        "architecture", "Слои веб-системы", [
            (100, 260, 440, 500, "Пользователь\nбраузер"),
            (570, 260, 940, 500, "Веб-интерфейс\nRazor Pages и MVC"),
            (1070, 260, 1410, 500, "Application\nсценарии"),
            (1450, 260, 1710, 500, "Domain\nправила"),
            (780, 650, 1220, 850, "Infrastructure\nEF Core, SQLite, PostgreSQL"),
        ], [(440, 380, 570, 380), (940, 380, 1070, 380), (1410, 380, 1450, 380), (1240, 500, 1120, 650)])
    result["usecases"] = draw_diagram(
        "usecases", "Основные варианты использования", [
            (90, 330, 380, 510, "Покупатель"),
            (515, 140, 1100, 275, "UC-01. Просмотреть каталог"),
            (515, 330, 1100, 465, "UC-02. Оставить заявку"),
            (515, 520, 1100, 655, "UC-03. Подтвердить бронь"),
            (515, 710, 1100, 845, "UC-04/05. Отменить, продать"),
            (1330, 400, 1690, 590, "Менеджер"),
        ], [(380, 420, 515, 210), (380, 420, 515, 395), (1330, 465, 1100, 580), (1330, 485, 1100, 765)])
    result["er"] = draw_postgres_erd()
    result["states"] = draw_diagram(
        "states", "Переходы автомобиля при работе с обращениями", [
            (100, 320, 420, 520, "Available\nВ наличии"),
            (650, 320, 970, 520, "Reserved\nВ броне"),
            (1260, 320, 1600, 520, "Sold\nПродан"),
        ], [(420, 420, 650, 420), (970, 420, 1260, 420), (650, 480, 420, 480)])
    result["sequence"] = draw_diagram(
        "sale-transaction", "Атомарное оформление продажи", [
            (70, 220, 390, 410, "Менеджер\nSell"),
            (500, 220, 850, 410, "Application\nSaleCompletion"),
            (990, 220, 1310, 410, "Domain\nCompleteSale"),
            (1450, 220, 1730, 410, "База данных\nCOMMIT/ROLLBACK"),
            (500, 650, 850, 830, "Создать Sale;\nзакрыть New-заявки"),
        ], [(390, 300, 500, 300), (850, 300, 990, 300), (1310, 300, 1450, 300), (1450, 390, 850, 690), (500, 740, 330, 410)])
    return result


def set_cell_shading(cell, fill: str) -> None:
    tc_pr = cell._tc.get_or_add_tcPr()
    shade = OxmlElement("w:shd")
    shade.set(qn("w:fill"), fill)
    tc_pr.append(shade)


def set_repeat_table_header(row) -> None:
    tr_pr = row._tr.get_or_add_trPr()
    table_header = OxmlElement("w:tblHeader")
    table_header.set(qn("w:val"), "true")
    tr_pr.append(table_header)


def set_cell_margins(cell, top=90, start=100, bottom=90, end=100) -> None:
    tc = cell._tc
    tc_pr = tc.get_or_add_tcPr()
    tc_mar = tc_pr.first_child_found_in("w:tcMar")
    if tc_mar is None:
        tc_mar = OxmlElement("w:tcMar")
        tc_pr.append(tc_mar)
    for m, v in (("top", top), ("start", start), ("bottom", bottom), ("end", end)):
        node = tc_mar.find(qn(f"w:{m}"))
        if node is None:
            node = OxmlElement(f"w:{m}")
            tc_mar.append(node)
        node.set(qn("w:w"), str(v))
        node.set(qn("w:type"), "dxa")


def add_page_field(paragraph) -> None:
    field = OxmlElement("w:fldSimple")
    field.set(qn("w:instr"), "PAGE")
    run = OxmlElement("w:r")
    text = OxmlElement("w:t")
    text.text = "2"
    run.append(text)
    field.append(run)
    paragraph._p.append(field)


def add_page(doc: Document) -> None:
    doc.add_page_break()


def format_run(run, size=14, bold=False, italic=False, color=TEXT) -> None:
    run.font.name = FONT
    run.font.size = Pt(size)
    run.font.bold = bold
    run.font.italic = italic
    run.font.color.rgb = RGBColor.from_string(color)
    run._element.rPr.rFonts.set(qn("w:eastAsia"), FONT)
    run._element.rPr.rFonts.set(qn("w:cs"), FONT)


def add_paragraph(doc: Document, text: str, *, first_indent=True, align=WD_ALIGN_PARAGRAPH.JUSTIFY, size=14, bold=False) -> None:
    p = doc.add_paragraph()
    p.alignment = align
    p.paragraph_format.line_spacing = 1.5
    p.paragraph_format.space_after = Pt(0)
    if first_indent:
        p.paragraph_format.first_line_indent = Cm(0.125)
    r = p.add_run(text)
    format_run(r, size=size, bold=bold)


def add_heading(doc: Document, text: str, level=1) -> None:
    p = doc.add_paragraph(style=f"Heading {level}")
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER if level == 1 else WD_ALIGN_PARAGRAPH.LEFT
    p.paragraph_format.keep_with_next = True
    p.paragraph_format.space_before = Pt(0 if level == 1 else 6)
    p.paragraph_format.space_after = Pt(6)
    p.paragraph_format.line_spacing = 1.5
    run = p.add_run(text)
    format_run(run, size=14 if level == 1 else 14, bold=True)


def add_caption(doc: Document, text: str) -> None:
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.keep_with_next = True
    p.paragraph_format.first_line_indent = Cm(0)
    p.paragraph_format.space_before = Pt(3)
    p.paragraph_format.space_after = Pt(3)
    format_run(p.add_run(text), size=12)


def add_figure(doc: Document, path: Path, caption: str, width_cm=16.5) -> None:
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.first_line_indent = Cm(0)
    p.paragraph_format.keep_with_next = True
    p.add_run().add_picture(str(path), width=Cm(width_cm))
    add_caption(doc, caption)


def add_table(doc: Document, headers: list[str], rows: list[list[str]], widths: list[float] | None = None, size=10) -> None:
    table = doc.add_table(rows=1, cols=len(headers))
    table.alignment = WD_TABLE_ALIGNMENT.CENTER
    table.style = "Table Grid"
    set_repeat_table_header(table.rows[0])
    for index, value in enumerate(headers):
        cell = table.rows[0].cells[index]
        cell.text = value
        set_cell_shading(cell, NAVY)
        cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER
        set_cell_margins(cell)
        for p in cell.paragraphs:
            p.alignment = WD_ALIGN_PARAGRAPH.CENTER
            p.paragraph_format.space_after = Pt(0)
            p.paragraph_format.line_spacing = 1.0
            for run in p.runs:
                format_run(run, size=size, bold=True, color="FFFFFF")
    for row_index, values in enumerate(rows):
        cells = table.add_row().cells
        for index, value in enumerate(values):
            cells[index].text = value
            cells[index].vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.TOP
            set_cell_margins(cells[index])
            if row_index % 2 == 1:
                set_cell_shading(cells[index], "F4F7F4")
            for p in cells[index].paragraphs:
                p.alignment = WD_ALIGN_PARAGRAPH.LEFT
                p.paragraph_format.space_after = Pt(0)
                p.paragraph_format.line_spacing = 1.0
                for run in p.runs:
                    format_run(run, size=size)
    if widths:
        for row in table.rows:
            for i, width in enumerate(widths):
                row.cells[i].width = Cm(width)
    doc.add_paragraph().paragraph_format.space_after = Pt(0)


def add_section_page(doc: Document, section: str, paragraphs: list[str], figure: tuple[Path, str] | None = None) -> None:
    add_page(doc)
    add_heading(doc, section, level=2)
    for text in paragraphs:
        add_paragraph(doc, text)
    if figure:
        add_figure(doc, figure[0], figure[1], width_cm=16.0)


def build() -> None:
    diagrams = create_diagrams()
    doc = Document()
    section = doc.sections[0]
    section.page_width = Cm(21)
    section.page_height = Cm(29.7)
    section.left_margin = Cm(3)
    section.right_margin = Cm(1)
    section.top_margin = Cm(2)
    section.bottom_margin = Cm(2)
    section.footer_distance = Cm(1.0)
    section.different_first_page_header_footer = True
    for style_name in ["Normal", "Title", "Heading 1", "Heading 2", "Heading 3"]:
        style = doc.styles[style_name]
        style.font.name = FONT
        style.font.size = Pt(14)
        style.font.color.rgb = RGBColor.from_string(TEXT)
        style._element.rPr.rFonts.set(qn("w:eastAsia"), FONT)
        style._element.rPr.rFonts.set(qn("w:cs"), FONT)
        style.paragraph_format.line_spacing = 1.5
        style.paragraph_format.space_after = Pt(0)
    for h in ["Heading 1", "Heading 2", "Heading 3"]:
        doc.styles[h].font.bold = True
    doc.styles["Title"].font.size = Pt(18)
    doc.styles["Title"].paragraph_format.alignment = WD_ALIGN_PARAGRAPH.CENTER
    for border in doc.styles["Title"].element.xpath("./w:pPr/w:pBdr/w:bottom"):
        border.set(qn("w:val"), "nil")
    footer = section.footer.paragraphs[0]
    footer.alignment = WD_ALIGN_PARAGRAPH.RIGHT
    footer.paragraph_format.first_line_indent = Cm(0)
    add_page_field(footer)
    for run in footer.runs:
        format_run(run, size=12)

    doc.core_properties.title = "Разработка веб-системы автосалона"
    doc.core_properties.subject = "Курсовой проект по проектированию информационных систем"
    doc.core_properties.author = ""
    doc.core_properties.last_modified_by = ""
    doc.core_properties.keywords = "автосалон, ASP.NET Core, C#, PostgreSQL, SQLite"

    # Титульная страница без персональных реквизитов.
    for _ in range(2):
        doc.add_paragraph()
    for text in ["МОСКОВСКИЙ МЕЖДУНАРОДНЫЙ УНИВЕРСИТЕТ", "Курсовой проект", "по дисциплине «Проектирование информационных систем»"]:
        p = doc.add_paragraph()
        p.alignment = WD_ALIGN_PARAGRAPH.CENTER
        p.paragraph_format.space_after = Pt(12)
        format_run(p.add_run(text), size=14 if "УНИВЕРСИТЕТ" not in text else 14, bold="Проект" in text or "УНИВЕРСИТЕТ" in text)
    for _ in range(4):
        doc.add_paragraph()
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    format_run(p.add_run("РАЗРАБОТКА ВЕБ-СИСТЕМЫ АВТОСАЛОНА"), size=18, bold=True)
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.space_before = Pt(12)
    format_run(p.add_run("Пояснительная записка к курсовому проекту"), size=14)
    for _ in range(7):
        doc.add_paragraph()
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    format_run(p.add_run("Москва, 2026"), size=14)

    # Содержание: номера рассчитаны по явным разрывам структуры документа.
    add_page(doc)
    add_heading(doc, "Содержание", level=1)
    contents = [
        ("Введение", "3"),
        ("1 Анализ предметной области автосалона", "5"),
        ("1.1 Участники и порядок работы", "5"),
        ("1.2 Проблемы ручного учёта и цель системы", "6"),
        ("1.3 Объект, предмет и границы проекта", "7"),
        ("1.4 Функциональные требования", "8"),
        ("1.5 Требования к качеству и безопасности", "9"),
        ("1.6 Анализ вариантов использования", "10"),
        ("1.7 Сравнение архитектурных и технологических решений", "11"),
        ("1.8 Сопоставление ГОСТ 19 и ГОСТ 34 с артефактами", "12"),
        ("Выводы по главе 1", "13"),
        ("2 Проектирование и реализация веб-системы", "14"),
        ("2.1 Архитектура и структура приложения", "14"),
        ("2.2 Модель вариантов использования и классов", "15"),
        ("2.3 Информационная и реляционная модели", "16"),
        ("2.4 Правила предметной области и переходы состояний", "17"),
        ("2.5 Бронирование, продажа и конкурентные операции", "18"),
        ("2.6 Реализованный веб-интерфейс", "19"),
        ("2.7 API и ответы сервера", "20"),
        ("2.8 Защита данных и управление доступом", "21"),
        ("2.9 Проверка качества и результаты тестирования", "22"),
        ("2.10 Инструкция запуска, ограничения и развитие", "23"),
        ("Выводы по главе 2", "24"),
        ("Заключение", "25"),
        ("Список использованных источников", "26"),
        ("Приложение А. Матрица требований и результатов", "28"),
        ("Приложение Б. Маршруты API и переходы статусов", "29"),
        ("Приложение В. Протокол проверки и демонстрации", "30"),
    ]
    table = doc.add_table(rows=0, cols=2)
    table.alignment = WD_TABLE_ALIGNMENT.CENTER
    table.autofit = False
    for label, page in contents:
        cells = table.add_row().cells
        cells[0].width, cells[1].width = Cm(15.5), Cm(1.5)
        for i, text in enumerate((label, page)):
            cells[i].text = text
            set_cell_margins(cells[i], 20, 40, 20, 40)
            for p in cells[i].paragraphs:
                p.paragraph_format.line_spacing = 1.0
                p.paragraph_format.space_after = Pt(0)
                p.alignment = WD_ALIGN_PARAGRAPH.RIGHT if i == 1 else WD_ALIGN_PARAGRAPH.LEFT
                for r in p.runs:
                    format_run(r, size=11, bold=label.startswith(("1 ", "2 ", "Введение", "Заключение", "Список", "Приложение")))
    add_page(doc)
    add_heading(doc, "Введение", level=1)
    add_paragraph(doc, "Автосалон одновременно ведёт остаток автомобилей, обращения покупателей и переговоры о цене и сроке резерва. Когда сведения хранятся в таблицах и переписке, один автомобиль может быть обещан нескольким покупателям, а цена, оговорённая при бронировании, теряется при последующем изменении карточки. Продажа затрагивает сразу несколько взаимосвязанных записей, поэтому важно не допустить частично выполненной операции. Эти обстоятельства определяют актуальность автоматизации процесса от публикации автомобиля до записи о завершённой сделке [1; 2; 3].")
    add_paragraph(doc, "Объектом исследования является работа отдела продаж автосалона при обработке каталога, покупательских обращений, бронирований и сделок. Предмет исследования составляют данные и программные механизмы управления остатком автомобиля, состояниями заявок и продажей, в том числе проверка прав доступа и согласованности конкурентных изменений.")
    add_paragraph(doc, "Цель проекта — спроектировать и реализовать веб-систему автосалона, которая ведёт каталог доступных автомобилей, принимает заявки, позволяет менеджеру управлять бронью и продажей и сохраняет непротиворечивое состояние при повторных и одновременных запросах.")
    add_page(doc)
    add_heading(doc, "Введение (продолжение)", level=2)
    add_paragraph(doc, "Для достижения цели решаются задачи: изучить предметную область и роли участников; сформировать функциональные и нефункциональные требования; определить границы минимально жизнеспособной системы; сопоставить документы ГОСТ 19 и ГОСТ 34 с современными артефактами проекта; разработать модели вариантов использования, классов, данных и состояний; реализовать сайт на C# и ASP.NET Core; настроить хранение EF Core для SQLite и PostgreSQL; реализовать безопасность кабинета; проверить переходы бронирования и продажи доменными, интеграционными и сквозными тестами.")
    add_paragraph(doc, "В качестве метода анализа применяются варианты использования. Для проектирования используются декомпозиция приложения на слои, UML-модели классов, последовательностей и состояний, а также реляционное моделирование. Верификация проводится через автоматические тесты NUnit, тестовый HTTP-хост ASP.NET Core, отдельные интеграционные проверки PostgreSQL 18 и ручной осмотр веб-интерфейса.")
    add_paragraph(doc, "Практическая значимость проекта состоит в наличии работающего прототипа сайта, который демонстрирует связанный путь покупателя и менеджера. В курсовой работе рассматриваются именно реализованные сценарии и результаты проверок; автоматическая система не заменяет юридическое оформление договора и не выполняет финансовый расчёт или приём оплаты. Записка включает две главы, введение, заключение, библиографический список и приложения.")

    add_page(doc)
    add_heading(doc, "1 Анализ предметной области автосалона", level=1)
    add_heading(doc, "1.1 Участники и порядок работы", level=2)
    add_paragraph(doc, "В рассматриваемом процессе есть два внешних участника и сама система. Покупатель ищет автомобиль, сравнивает цену и характеристики и оставляет контактное обращение. Менеджер добавляет предложение, связывается с покупателем, подтверждает или отменяет бронь и оформляет продажу. Система поддерживает единый актуальный список автомобилей, проверяет состояния и сохраняет связи между автомобилем, заявкой и сделкой.")
    add_paragraph(doc, "Карточка автомобиля содержит уникальный VIN, марку, модель, год выпуска, пробег, цену, описание и статус. В MVP для обращения сохраняются имя, телефон, дата создания и статус. Если менеджер подтверждает заявку, в ней фиксируется стоимость автомобиля на тот момент. Запись о продаже содержит сумму, время, автомобиль, завершённую заявку и идентификатор менеджера. Такая структура позволяет восстановить, по какому обращению и на какую сумму завершена продажа.")
    add_paragraph(doc, "Вход в процесс начинается с публикации или выбора автомобиля. Далее покупатель отправляет обращение, менеджер разбирает его, подтверждает бронь или отменяет заявку. После подтверждения цена блокируется как согласованная. Продажа завершает обращение и скрывает автомобиль из публичного остатка. Отмена нового обращения не должна снимать уже установленный резерв, иначе система нарушит договорённость с другим покупателем.")

    add_section_page(doc, "1.2 Проблемы ручного учёта и цель системы", [
        "Раздельные таблицы, мессенджеры и телефонные заметки не обеспечивают общего порядка действий. Одновременно могут появиться два новых обращения на одну машину; это допустимо до выбора покупателя. Однако без проверки при подтверждении оба менеджера могут считать, что автомобиль закреплён за их клиентом. В системе состояние Available должно перейти в Reserved только для одного из обращений, а конкурентный проигравший должен получить понятный отказ.",
        "Второй риск связан с ценой. Если автомобиль доступен, менеджер может исправлять её в каталоге. После подтверждения брони заявка должна сохранить agreed price; изменение цены каталога не должно изменить уже согласованное значение. В противном случае итоговая сумма сделки будет зависеть от последнего редактирования карточки, а не от переговоров.",
        "Третий риск связан с незавершённой записью продажи. Продажа переводит автомобиль в Sold, исходную заявку в Completed, создаёт Sale и закрывает конкурирующие новые обращения. Эти изменения должны фиксироваться как единое действие. Поэтому цель системы включает атомарность, обнаружение повторных операций и проверяемую историю, а не только публикацию красивого каталога."
    ])

    add_section_page(doc, "1.3 Объект, предмет и границы проекта", [
        "Объект — повседневная работа отдела продаж при обработке предложения, обращения, брони и сделки. Предмет — правила проверки доступности, хранения характеристик и перехода состояния автомобиля, а также согласованное изменение нескольких связанных сущностей при подтверждении и завершении продажи. Покупатель пользуется публичной частью без учётной записи; защищённые данные покупателей доступны менеджеру после аутентификации.",
        "В MVP входят каталог с поиском и фильтрами, карточки автомобилей, форма покупательского обращения, закрытый кабинет, редактирование автомобиля, список заявок, команды подтверждения и отмены, оформление продажи и журнал завершённых сделок. Публичный JSON API каталога и защищённое API кабинета позволяют интеграционно проверить тот же сценарий.",
        "В рамки проекта не включены электронная подпись договора, онлайн-оплата, расчёт кредита, интеграция с бухгалтерией, планирование тест-драйвов, импорт поставщиков и распределённая работа нескольких филиалов. Эти функции требуют отдельных моделей данных, юридических решений и интеграционных контрактов. PostgreSQL рассматривается как основной серверный вариант хранения, SQLite — как локальная база и быстрый изолированный тестовый провайдер."
    ])

    add_section_page(doc, "1.4 Функциональные требования", [
        "Функциональные требования группируются по ролям. Покупатель должен просматривать только доступные машины, фильтровать и сортировать предложения, открывать карточку и отправлять обращение. Для неизвестного идентификатора система возвращает 404; для невалидных данных показывает ошибки, а для уже недоступной машины сообщает о конфликте. После создания обращения отображается его номер.",
        "Менеджер входит по локальной учётной записи Identity с ролью Manager. Он просматривает контакты и статусы обращений, добавляет машину, меняет её описание, а цену редактирует только пока машина доступна. Подтверждение новой заявки фиксирует цену и резервирует машину. Отмена New закрывает только это обращение; отмена своей Confirmed-брони снимает резерв. Продать можно только подтверждённую заявку на Reserved-машину.",
        "При продаже система создаёт ровно одну запись Sale, завершает подтверждённое обращение, переводит автомобиль в Sold и закрывает все остальные новые обращения к нему. Повторная продажа и конфликтующая команда возвращают HTTP 409. Журнал продаж показывает автомобиль, покупателя, исходную сумму и время завершения. Эти требования связаны с Use Cases в `docs/use-cases.md` и проверочными сценариями в приложении А."
    ])

    add_section_page(doc, "1.5 Требования к качеству и безопасности", [
        "Надёжность определяется сохранением согласованности статусов, уникальности VIN и невозможностью зарегистрировать две продажи одного автомобиля. Время операций измеряется в UTC; сумма хранится целым числом копеек, чтобы исключить двоичную ошибку округления денежных значений. Миграции базы должны быть повторяемыми, а после перезапуска приложения история продажи должна оставаться доступной.",
        "Безопасность требует аутентификации менеджера, проверки роли, ограничения доступа к контактам покупателей, защиты изменяющих MVC-форм от межсайтовой подделки запросов и безопасного хранения пароля вне репозитория. API возвращает 401 или 403 вместо браузерного перенаправления на login, чтобы клиент однозначно различал неавторизованный запрос и недостаточные права. Секреты в учебной конфигурации передаются через User Secrets или переменные среды.",
        "Удобство поддерживается коротким каталогом, понятной карточкой автомобиля, валидацией формы и сообщениями при конфликте. Сопровождаемость обеспечивается разделением Domain, Application, Infrastructure и Web, централизованными сценариями, миграциями EF Core, документацией и CI. Проверки SQLite и PostgreSQL разделены: первая быстро валидирует HTTP-поток, вторая проверяет именно ограничения и конкурентное поведение целевой реляционной СУБД."
    ])

    add_section_page(doc, "1.6 Анализ вариантов использования", [
        "Для описания требований выбраны варианты использования. Они показывают роль, предусловия, основной поток и альтернативный исход. Такой формат удобен для рассматриваемого процесса, поскольку правила зависят от начального статуса автомобиля и заявки, а отказ из-за гонки — полноценный ожидаемый исход, а не техническая ошибка.",
        "UC-01 «Просмотреть каталог» начинается с открытия главной страницы. Покупатель задаёт марку, минимальную и максимальную цену, год либо порядок сортировки и открывает подходящую карточку. Если фильтр ничего не находит, отображается пустое состояние. UC-02 «Оставить обращение» создаёт New-запись только при существующем доступном автомобиле; валидация имени и телефона проходит на сервере.",
        "UC-03 «Подтвердить бронь» допускает New-заявку при Available-машине, записывает цену и переводит обе сущности в Confirmed/Reserved. Если другой менеджер уже изменил состояние, операция конфликтует, а частичный резерв не сохраняется. UC-04 «Отменить» переводит New или Confirmed в Cancelled; только отмена Confirmed освобождает Reserved-машину. UC-05 «Оформить продажу» завершает подтверждённое обращение и создаёт одну сделку. Основные участники и связи показаны на рисунке 1."
    ], (diagrams["usecases"], "Рис. 1. Основные варианты использования системы"))

    add_section_page(doc, "1.7 Сравнение архитектурных и технологических решений", [
        "Для веб-прототипа сравнивались монолитное приложение и набор независимых сервисов. Микросервисный вариант дал бы отдельное масштабирование каталога, заявок и сделок, но потребовал бы сетевых контрактов, авторизации между сервисами, распределённой трассировки и координации транзакций. Для учебного проекта с небольшим числом сценариев эти расходы не дают измеримого преимущества. Выбран единый ASP.NET Core веб-проект с разделёнными логическими слоями и одним реляционным контуром транзакции.",
        "Рендеринг Razor Pages и MVC позволяет отдать пользователю полноценный HTML-интерфейс без отдельного SPA-клиента и дублирования серверной валидации. Публичный API оставлен для сценариев интеграции и тестирования. C# и ASP.NET Core 10 выбраны в соответствии с заданием и технологической средой проекта. .NET 10 обозначен как LTS релиз с поддержкой до ноября 2028 года; фактическая версия SDK в локальной среде — 10.0.404 [16].",
        "PostgreSQL 18 используется в CI и предназначен для развёртывания с миграциями. SQLite предоставляет самодостаточный локальный запуск и облегчает изолированные интеграционные тесты. Провайдеры не считаются полностью эквивалентными: PostgreSQL-тесты отдельно проверяют частичный индекс и одновременные операции, а SQLite-тесты подтверждают HTTP-контракт и основные связи. Общие правила вынесены в доменную модель, чтобы интерфейс и API не реализовывали бизнес-ограничения независимо друг от друга."
    ])

    add_section_page(doc, "1.8 Сопоставление ГОСТ 19 и ГОСТ 34 с артефактами", [
        "ГОСТ 19 описывает комплект программной документации, а ГОСТ 34 относится к документации автоматизированных систем. В проекте рассматриваются обе системы в учебном аналитическом ключе; наличие современных Markdown-файлов и тестов само по себе не означает нормативного соответствия всем требованиям этих стандартов [3; 4; 5]. Методические рекомендации ММУ определяют структуру и оформление курсовой работы, а рабочая программа задаёт ориентиры объёма [1; 2].",
        "Для темы технического задания ГОСТ 19.201-78 и ГОСТ 34.602-2020 полезны как источник требований к цели, исходным данным, функциям, надёжности и приёмке. Современная связь строится через артефакт: требование о единственной продаже отражено в таблице состояний, транзакционном сценарии, уникальном индексе и конкурентном интеграционном тесте. Требование о недоступности контактов гостю покрывается правилом Identity и HTTP-тестом 401.",
        "Для проекта используются Use Cases, диаграммы, ER-модель, критерии приёмки, набор тестов, миграции, README и CI. Каждый артефакт проверяет отдельную часть требования: диаграмма объясняет решение; тест выполняет конкретную проверку; CI связывает результат с коммитом. Такое сопоставление помогает выбирать практическую документацию, сохраняя различие между задачей стандартов ГОСТ 19 и ГОСТ 34 и требованиями ММУ к оформлению записки."
    ])
    add_page(doc)
    add_heading(doc, "Выводы по главе 1", level=2)
    add_paragraph(doc, "В ходе анализа определены участники и последовательность процесса автосалона: публикация машины, обращение, подтверждение резерва, отмена либо продажа. Главный риск находится не в регистрации самого обращения, а в изменении нескольких связанных записей при подтверждении и продаже. Поэтому требования к конкурентному доступу и транзакциям являются основой архитектуры.")
    add_paragraph(doc, "Сформированы функциональные границы MVP, отделены обязанности покупателя, менеджера и системы, а бизнес-сценарии записаны как пять вариантов использования. Применение монолитного веб-приложения с раздельными логическими слоями соответствует масштабу прототипа. Сопоставление нормативов ГОСТ 19 и ГОСТ 34 переведено в связь «требование — артефакт — проверка» без утверждения о полной сертификации.")

    add_page(doc)
    add_heading(doc, "2 Проектирование и реализация веб-системы", level=1)
    add_heading(doc, "2.1 Архитектура и структура приложения", level=2)
    add_paragraph(doc, "Решение включает четыре проекта. Domain содержит сущности Vehicle, PurchaseRequest, Sale и перечисления статусов, а также методы, которые допускают только корректные переходы. Application описывает сценарии и интерфейсы часов и служб. Infrastructure содержит AutoSalonDbContext, настройки EF Core, схемы и реализации прикладных сценариев. AutoSalon.Web отвечает за Razor Pages, MVC, JSON API, вход и оформление сайта.")
    add_paragraph(doc, "Поток запроса начинается в маршруте Web, где принимаются параметры, проверяются форматы и роль пользователя. Дальше контроллер вызывает прикладной сценарий либо доменную команду. Domain проверяет инварианты независимо от HTTP и базы. Infrastructure загружает сущности и фиксирует результат через EF Core. Результат возвращается как HTML-страница, redirect-after-post или документ JSON. В Development доступны OpenAPI и Swagger UI.")
    add_figure(doc, diagrams["architecture"], "Рис. 2. Слои и основные зависимости системы")

    add_section_page(doc, "2.2 Модель вариантов использования и классов", [
        "Сущность Vehicle инкапсулирует изменение описания и цены, резервирование, освобождение и отметку о продаже. Методы Reserve и MarkSold не устанавливают произвольный статус, а проверяют исходное значение. Сущность PurchaseRequest хранит отдельный статус и согласованную сумму; Confirm принимает автомобиль и выполняет атомарное с точки зрения модели согласование двух сущностей. CompleteSale допускается только при Confirmed-заявке и Reserved-машине.",
        "Sale хранит снимок суммы сделки в копейках, момент продажи в UTC, ссылку на автомобиль и заявку, а также идентификатор менеджера. В приложении зафиксированы однозначные отношения: у автомобиля может быть несколько обращений на разных стадиях, но только одна продажа; заявка может породить не более одной продажи. Identity предоставляет отдельные таблицы пользователей и ролей; профиль Manager связан с записывающим сделку пользователем.",
        "Модель классов позволяет локализовать ответственность. Веб-форма не может самостоятельно снять чужой резерв, а API не может обойти проверки доменной модели. Для создания заявки прикладной сервис одновременно меняет версию автомобиля и сохраняет обращение. Так две параллельные операции на устаревшей версии обнаруживают конкуренцию."
    ], (diagrams["er"], "Рис. 3. Сущности и ключевые связи модели данных"))

    add_section_page(doc, "2.3 Информационная и реляционная модели", [
        "Основными таблицами являются Vehicles, PurchaseRequests и Sales. В Vehicles первичный ключ — Id, а VIN нормализуется к верхнему регистру и защищён уникальным индексом. Цена хранится как bigint в копейках. Статус сериализуется строкой, Version используется как управляемый приложением токен конкурентности. PurchaseRequests ссылается на автомобиль внешним ключом и хранит дату создания, имя, телефон, статус и необязательную согласованную цену.",
        "Для активной Confirmed-брони настроен частичный уникальный индекс по VehicleId, применяемый только к строкам подтверждённого статуса. Новая заявка сама по себе не блокирует второе обращение, но после подтверждения для автомобиля остаётся только один победитель. У Sales уникальны VehicleId и PurchaseRequestId, поэтому один автомобиль не может иметь две завершённые продажи и одну заявку нельзя повторно оформить. Ограничения базы усиливают проверки домена и защищают данные от обходного запроса.",
        "Таблицы Identity создаются в SQLite для локального режима и миграциями для PostgreSQL. Связи с удалением ограничены так, чтобы нельзя было стереть автомобиль или заявку при сохранённой истории. Миграции InitialCreate, AddPositiveAmountConstraints и AddManagerIdentity фиксируют эволюцию схемы. Повторное применение миграций проверяется в CI."
    ])

    add_section_page(doc, "2.4 Правила предметной области и переходы состояний", [
        "VIN содержит ровно 17 латинских цифр и букв, без символов I, O и Q. Значение нормализуется к верхнему регистру, после чего уникальность контролируется в базе. Год выпуска допускается в диапазоне от 1886 года по текущий календарный плюс один год; пробег неотрицателен. Цена положительна и конвертируется из рублей в копейки с явным округлением. Имя и телефон обращения обязательны и обрезаются по краям.",
        "Машина проходит состояния Available → Reserved → Sold. Из Reserved можно вернуться в Available только при отмене подтверждённого обращения; из Sold обратный переход не предусмотрен. Обращение движется от New к Confirmed или Cancelled, а после завершённой продажи — к Completed. Отмена New не меняет статус автомобиля. Эти правила предотвращают ошибочное снятие резерва при закрытии соседнего обращения.",
        "Продажа сначала завершает Confirmed-заявку и маркирует Reserved-автомобиль как Sold. Затем создаётся Sale и все другие New-обращения данного автомобиля закрываются. Изменения выполняются в одной транзакции. При исключении или конфликте контекста транзакция освобождается без фиксации частичных изменений."
    ], (diagrams["states"], "Рис. 4. Состояния автомобиля и основное направление перехода"))

    add_section_page(doc, "2.5 Бронирование, продажа и конкурентные операции", [
        "Для изменения резерва загружаются заявка и автомобиль, после чего начинается транзакция, выполняется доменная команда и сохраняются оба объекта. В случае параллельного подтверждения контексты видят Available в начальном снимке, однако изменение Version и частичный уникальный индекс позволяют записать только одну подтверждённую заявку. Конфликт возвращается менеджеру как 409, а откат не оставляет заявку в Confirmed при доступном автомобиле.",
        "Оформление продажи реализовано общим IPurchaseSaleCompletionService для кабинета и API. Он проверяет исходную заявку, загружает машину и соседние New-обращения, выполняет CompleteSale, закрывает новые обращения и добавляет Sale с `AgreedPriceKopecks`. Уникальные ограничения выступают вторым барьером. При повторном запросе состояние уже Completed/Sold, поэтому новая запись не создаётся. При одновременной продаже ровно один запрос получает Completed, другой — Conflict.",
        "Идемпотентность здесь означает безопасную повторную попытку: повтор не создаёт ещё одну сделку и не меняет историю. Продажа по неподтверждённому обращению завершается отказом до фиксации, поэтому остаток сохраняет Available. Успешная сделка включает сумму, зафиксированную в момент подтверждения, отметку UTC и менеджера. Атомарность и смысл транзакций согласуются с документацией PostgreSQL и EF Core [9; 10; 11]."
    ], (diagrams["sequence"], "Рис. 5. Обобщённая последовательность атомарной продажи"))

    add_section_page(doc, "2.6 Реализованный веб-интерфейс", [
        "Публичная часть выполнена как сайт автогалереи Avenue. Главная страница содержит вводный блок, каталог доступных автомобилей, поиск по марке и модели, цену от/до, фильтр года и сортировку. Карточка показывает год, пробег, комплектацию, стоимость и текущую доступность. Для доступного предложения форма создаёт обращение, затем номер заявки отображается на странице подтверждения.",
        "Закрытый кабинет показывает обращения, сведения об автомобилях и краткий итог продаж. Менеджер может создать запись автомобиля, отредактировать описание, менять цену только у доступной машины, подтвердить или снять бронь, оформить продажу. Отдельная страница `/manager/sales` выводит завершённые сделки, сумму и время. Визуальный просмотр локального сайта подтверждён на каталоге, кабинете и отдельном журнале; синтетическая сделка отображалась в журнале на сумму 1 800 000 рублей.",
        "HTML-формы используют серверные проверки и antiforgery-токен. После успешного POST браузер получает перенаправление на страницу результата, поэтому обновление страницы не повторяет операцию. Ошибка бизнес-правила показывает сообщение, а не необработанное исключение. Публичная выдача фильтрует недоступные статусы и не включает контактные данные покупателей."
    ])

    add_section_page(doc, "2.7 API и ответы сервера", [
        "Публичный ресурс `/api/vehicles` возвращает доступный список и поддерживает параметризацию фильтра и сортировки. `/api/vehicles/{id}` возвращает карточку либо 404. POST `/api/vehicles/{id}/requests` создаёт обращение при допустимых данных; сервер возвращает 201 с номером записи, 400 при невалидном содержимом, 404 при неизвестной машине и 409, если автомобиль уже недоступен.",
        "API менеджера находится под `/api/manager` и закрыт ролью Manager. Маршруты чтения и управления остатком показывают VIN, характеристики, сумму и статус. Команды `/requests/{id}/confirm`, `/cancel` и `/sell` отражают доменные действия. Успешное подтверждение и отмена возвращают 200; продажа создаёт ресурс и возвращает 201; неизвестная заявка даёт 404; недопустимое или конкурентное состояние даёт 409. Список и карточка продаж доступны в защищённом журнале API.",
        "Семантика 201 Created, 401 Unauthorized и 409 Conflict соответствует назначению кодов HTTP: успешное создание ресурса, отсутствие аутентификации и невозможность выполнить действие из-за текущего состояния [17]. В Development открыты `/swagger` и `/openapi/v1.json`. OpenAPI предоставляет машинно-читаемое описание контрактов, но реальная проверка правил выполняется тестами и ответами работающего сервера."
    ])

    add_section_page(doc, "2.8 Защита данных и управление доступом", [
        "Менеджер аутентифицируется с помощью ASP.NET Core Identity. Роль Manager задаётся при локальном создании учётной записи в Development из переменных окружения или User Secrets. Пароль в appsettings и в репозитории отсутствует. Identity хранит локальную запись пользователя и хэш секрета, а cookie имеет имя AutoSalon.Identity и ограниченный срок действия. После ошибки входа действует блокировка по числу попыток.",
        "Контакты покупателя доступны только аутентифицированному менеджеру. MVC-операции изменения помечены ролью и ValidateAntiForgeryToken; API проверяет роль и отвечает 401/403. В форме входа применяется CSRF-токен. Публичная форма просит только имя и телефон, необходимые для ответа; система не собирает удостоверения личности и платёжные данные.",
        "Внутри учебного прототипа отдельно следует ограничить подстановку секретов в демонстрационные переменные, не публиковать дампы базы с реальными контактами и использовать локальные тестовые записи для скриншотов. Развёртывание в производстве потребовало бы HTTPS, централизованного управления секретами, резервного копирования, журналирования событий доступа и проверки требований к обработке персональных данных. Эти меры являются дальнейшей эксплуатационной работой, а не заявленной функцией локального прототипа [8; 18]."
    ])

    add_section_page(doc, "2.9 Проверка качества и результаты тестирования", [
        "Проверки разделены по уровню. 11 доменных тестов проверяют валидацию VIN, год и цену, подтверждение, отмену и продажу с зафиксированной суммой. В Integration.Tests два SQLite-теста проверяют уникальность VIN, внешние ключи и работу с одним открытым in-memory соединением. Сквозной HTTP-тест поднимает настоящий WebApplicationFactory, создаёт отдельную временную базу и выполняет каталог, проверку 401, вход с antiforgery, бронь, продажу, конфликт повторной команды, журнал и остатки.",
        "Четыре теста PostgreSQL проверяют ограничения и частичный индекс, одновременные подтверждения из независимых DbContext, атомарность/идемпотентность продажи и двух одновременных продаж. На машине разработчика PostgreSQL-сервер отсутствовал, поэтому эти четыре теста были пропущены с явным сообщением. Для PR № 24 и PR № 25 GitHub Actions запустил сервис PostgreSQL 18: каждый PR получил два успешных прогона `build-and-test`. Это подтверждает миграции и PostgreSQL сценарии на сервере CI.",
        "Итоговый локальный Release build завершился с нулём предупреждений и ошибок. По решению пройдены 11 доменных и 3 SQLite/HTTP теста; 4 проверки PostgreSQL ожидаемо пропущены локально. Чистый локальный клон восстановил зависимости и собрался. В нём после создания продажи веб-сервер перезапущен; после нового входа менеджера запись осталась в журнале с суммой 180 000 000 копеек. Это проверяет сохранность предметной записи отдельно от срока жизни cookie. Тестовые методы применяют стиль утверждений NUnit [13]."
    ])

    add_section_page(doc, "2.10 Инструкция запуска, ограничения и развитие", [
        "Для чистого запуска устанавливаются Git и .NET 10 SDK. После клонирования репозитория выполняются `dotnet restore sources/AutoSalon.slnx`, `dotnet build sources/AutoSalon.slnx -c Release --no-restore` и `dotnet run --project sources/AutoSalon.Web`. В Development локальная SQLite-база создаётся в рабочем каталоге вместе с демоданными. Локальная учётная запись Manager задаётся командами User Secrets из README. Сайт работает на `http://localhost:5128`, Swagger UI — на `/swagger`.",
        "Для PostgreSQL задаётся `ConnectionStrings__AutoSalon`, затем `dotnet tool restore` и `dotnet ef database update --project sources/Infrastructure --startup-project sources/AutoSalon.Web`. В CI PostgreSQL 18 готовится health-check командой pg_isready, миграции применяются дважды, после чего выполняются доменные и интеграционные тесты. Для ручного запуска после первого старта следует пройти путь обращения, подтверждения и продажи; после перезапуска повторно войти и открыть журнал.",
        "Ограничения MVP — локальная роль менеджера, отсутствие регистрации покупателя, интеграции с учётной системой, договора и платежа, отсутствие пагинации большого каталога и единственного распределённого аудита. В следующих версиях целесообразны пагинация и расширенные фильтры, управляемое журналирование действий, резервное копирование, миграция пользовательских секретов в инфраструктуру развёртывания, договорный контур и отдельные административные роли. Расширение следует проводить после проверки фактической нагрузки и согласования новых требований."
    ])

    add_page(doc)
    add_heading(doc, "Выводы по главе 2", level=2)
    add_paragraph(doc, "На основе требований реализована веб-система на C# и ASP.NET Core 10. Слои Domain, Application, Infrastructure и Web разделяют правила, сценарии, хранение и представление. EF Core использует SQLite в локальном режиме и PostgreSQL 18 для серверных миграций и CI. Уникальные индексы, токен версии и транзакции защищают переходы состояния.")
    add_paragraph(doc, "Покупатель может открыть каталог, отфильтровать доступные предложения и оставить обращение. Менеджер входит через Identity, просматривает обращения, ведёт автомобили, подтверждает бронь, отменяет её или оформляет продажу. Повторная продажа отклоняется, сумма берётся из подтверждённой брони, конкурентные New-заявки закрываются, а покупатель не видит проданный автомобиль в каталоге.")
    add_paragraph(doc, "Функции проверены доменными, SQLite, HTTP и PostgreSQL тестами. Release сборка и CI пройдены; свежий клон подтверждён, а продажа сохранилась после повторного запуска. В локальной среде PostgreSQL тесты не запускались, их успешное выполнение засвидетельствовано CI."
    )

    add_page(doc)
    add_heading(doc, "Заключение", level=1)
    add_paragraph(doc, "Цель проекта достигнута: разработан веб-прототип автосалона, который связывает каталог автомобилей, обращения покупателей, бронирование и журнал продаж. Работа начинается с доступного предложения и заканчивается проверяемой сделкой. В системе реализованы публичные страницы, защищённый кабинет менеджера и JSON API.")
    add_paragraph(doc, "В ходе анализа определены роли, границы MVP, функциональные и качественные требования, а также пять ключевых вариантов использования. В проектировании подготовлены модель классов, ER-связи, переходы состояний и последовательность транзакционной продажи. Требования к резерву и продаже реализованы методами доменной модели и поддержаны версиями сущностей, уникальными индексами и внешними ключами.")
    add_paragraph(doc, "Проект успешно собран в Release. Проверки включают 11 доменных тестов, два низкоуровневых SQLite теста, один сквозной HTTP тест и четыре PostgreSQL теста, выполняемые CI на PostgreSQL 18. При локальном запуске без PostgreSQL четыре серверных теста пропускаются. На свежем клоне подтверждены восстановление, сборка, вход, продажа и сохранение записи после перезапуска.")
    add_paragraph(doc, "Остаются ограничения учебного прототипа: не реализованы оплата, подпись договора и интеграция с учётными платформами. Для выхода за учебную среду нужно дополнить эксплуатационный контур, аудит, защиту секретов и резервное копирование. Тем не менее принятые архитектурные границы позволяют развивать систему без переноса правил брони в пользовательский интерфейс.")

    add_page(doc)
    add_heading(doc, "Список использованных источников", level=1)
    sources = [
        "1. Московский международный университет. Методические рекомендации по написанию курсовых работ для направления 09.03.02 «Информационные системы и технологии». Москва, 2023.",
        "2. Московский международный университет. Рабочая программа дисциплины «Проектирование информационных систем» для направления 09.03.02. Каталог программ 2024 года.",
        "3. ГОСТ 19.201–78. Единая система программной документации. Техническое задание. Требования к содержанию и оформлению.",
        "4. ГОСТ 34.602–2020. Информационные технологии. Комплекс стандартов на автоматизированные системы. Техническое задание на создание автоматизированной системы.",
        "5. ГОСТ 19.101–77. Единая система программной документации. Виды программ и программных документов.",
        "6. Fielding R. и др. RFC 9110. HTTP Semantics. IETF, 2022. URL: https://www.rfc-editor.org/rfc/rfc9110.html (дата обращения: 09.12.2026).",
        "7. Microsoft. Razor Pages architecture and concepts in ASP.NET Core. URL: https://learn.microsoft.com/aspnet/core/razor-pages/?view=aspnetcore-10.0 (дата обращения: 09.12.2026).",
        "8. Microsoft. Introduction to Identity on ASP.NET Core. URL: https://learn.microsoft.com/aspnet/core/security/authentication/identity?view=aspnetcore-10.0 (дата обращения: 09.12.2026).",
        "9. Microsoft. Using Transactions, EF Core. URL: https://learn.microsoft.com/ef/core/saving/transactions (дата обращения: 09.12.2026).",
        "10. Microsoft. Handling Concurrency Conflicts, EF Core. URL: https://learn.microsoft.com/ef/core/saving/concurrency (дата обращения: 09.12.2026).",
        "11. PostgreSQL Global Development Group. PostgreSQL 18 Documentation. 3.4 Transactions. URL: https://www.postgresql.org/docs/18/tutorial-transactions.html (дата обращения: 09.12.2026).",
        "12. SQLite Consortium. Transaction. URL: https://www.sqlite.org/lang_transaction.html (дата обращения: 09.12.2026).",
        "13. NUnit. Assertions. URL: https://docs.nunit.org/articles/nunit/writing-tests/assertions/assertions.html (дата обращения: 09.12.2026).",
        "14. Microsoft. Integration tests in ASP.NET Core. URL: https://learn.microsoft.com/aspnet/core/test/integration-tests?view=aspnetcore-10.0 (дата обращения: 09.12.2026).",
        "15. GitHub. Creating PostgreSQL service containers. GitHub Actions documentation. URL: https://docs.github.com/actions/tutorials/use-containerized-services/create-postgresql-service-containers (дата обращения: 09.12.2026).",
        "16. .NET. Official .NET support policy. URL: https://dotnet.microsoft.com/platform/support/policy (дата обращения: 09.12.2026).",
        "17. Microsoft. ASP.NET Core middleware. URL: https://learn.microsoft.com/aspnet/core/fundamentals/middleware/?view=aspnetcore-10.0 (дата обращения: 09.12.2026).",
        "18. Microsoft. Overview of authentication in ASP.NET Core. URL: https://learn.microsoft.com/aspnet/core/security/authentication (дата обращения: 09.12.2026).",
    ]
    for source_index, source in enumerate(sources, 1):
        if source_index == 10:
            add_page(doc)
        p = doc.add_paragraph()
        p.alignment = WD_ALIGN_PARAGRAPH.LEFT
        p.paragraph_format.left_indent = Cm(0.5)
        p.paragraph_format.first_line_indent = Cm(-0.5)
        p.paragraph_format.line_spacing = 1.0
        p.paragraph_format.space_after = Pt(4)
        format_run(p.add_run(source), size=10)

    add_page(doc)
    add_heading(doc, "Приложение А. Матрица требований и результатов", level=1)
    add_paragraph(doc, "Таблица А.1 связывает задачи проекта с реализованными компонентами и проверками. Матрица используется как итоговая трассировка между постановкой задачи, программным решением и свидетельством приёмки.")
    add_table(doc, ["Требование", "Реализация", "Проверка и результат"], [
        ["Показать доступный остаток", "Каталог `/`, API `/api/vehicles`, фильтры и карточка", "SQLite HTTP: список содержит две демо-машины; Sold скрывается"],
        ["Создать обращение", "Форма заявки и `POST /api/vehicles/{id}/requests`", "Сквозной HTTP тест: обращение создано и связано с авто"],
        ["Защитить данные покупателей", "Identity, Manager role, antiforgery", "Анонимный `GET /api/manager/requests` → 401"],
        ["Ограничить активную бронь", "Domain Version, частичный индекс PostgreSQL", "CI PostgreSQL: два контекста; один успех, один конфликт"],
        ["Сохранить цену резерва", "PurchaseRequest.AgreedPriceKopecks", "Доменный и HTTP тест: сумма сделки 180 000 000 коп."],
        ["Атомарно завершить продажу", "IPurchaseSaleCompletionService + транзакция", "CI PostgreSQL: продажа; повтор и гонка не создают дубль"],
        ["Закрыть соседние обращения", "Остальные New → Cancelled при продаже", "SQLite HTTP и PostgreSQL: соседняя заявка закрывается"],
        ["Сохранить журнал после рестарта", "Таблица Sales и `/manager/sales`", "Свежий клон: после нового входа в журнале одна сделка"],
    ], [4.1, 5.9, 6.4], size=9)

    add_page(doc)
    add_heading(doc, "Приложение Б. API и таблица переходов статусов", level=1)
    add_paragraph(doc, "Таблица Б.1 фиксирует главные маршруты API, роль пользователя и ожидаемые ответы. Полный интерфейс маршрутов опубликован в OpenAPI в режиме Development.")
    add_table(doc, ["Метод и маршрут", "Доступ", "Успех и ошибки"], [
        ["GET `/api/vehicles`", "Публичный", "200; каталог доступных авто"],
        ["GET `/api/vehicles/{id}`", "Публичный", "200 или 404"],
        ["POST `/api/vehicles/{id}/requests`", "Публичный", "201, 400, 404, 409"],
        ["GET `/api/manager/requests`", "Manager", "200, анонимный 401, роль 403"],
        ["POST `/api/manager/requests/{id}/confirm`", "Manager", "200, 404, конфликт 409"],
        ["POST `/api/manager/requests/{id}/cancel`", "Manager", "200, 404, конфликт 409"],
        ["POST `/api/manager/requests/{id}/sell`", "Manager", "201, 404, повтор/гонка 409"],
        ["GET `/api/manager/sales`", "Manager", "200; только завершённые сделки"],
    ], [6.8, 2.2, 7.4], size=9)
    add_paragraph(doc, "Таблица Б.2 описывает разрешённые переходы. Обозначение «только при…» является обязательным условием доменной команды, а не подсказкой пользовательскому интерфейсу.")
    add_table(doc, ["Сущность", "Исходное", "Команда и условие", "Новое"], [
        ["Vehicle", "Available", "Confirm новой заявки", "Reserved"],
        ["PurchaseRequest", "New", "Confirm при Available", "Confirmed"],
        ["Vehicle", "Reserved", "Cancel Confirmed", "Available"],
        ["PurchaseRequest", "New/Confirmed", "Cancel", "Cancelled"],
        ["Vehicle", "Reserved", "CompleteSale по Confirmed", "Sold"],
        ["PurchaseRequest", "Confirmed", "CompleteSale", "Completed"],
        ["PurchaseRequest", "New рядом с продажей", "Закрытие конкурентных обращений", "Cancelled"],
    ], [3.0, 2.7, 7.0, 3.7], size=9)

    add_page(doc)
    add_heading(doc, "Приложение В. Протокол проверки и демонстрации", level=1)
    add_paragraph(doc, "Команды воспроизведения проверки из корня репозитория:")
    for command in [
        "dotnet restore sources/AutoSalon.slnx",
        "dotnet build sources/AutoSalon.slnx -c Release --no-restore",
        'dotnet test sources/AutoSalon.slnx -c Release --no-build --logger "console;verbosity=normal"',
    ]:
        p = doc.add_paragraph()
        p.paragraph_format.left_indent = Cm(1)
        p.paragraph_format.line_spacing = 1.0
        format_run(p.add_run(command), size=10)
    add_paragraph(doc, "Фактический локальный результат зафиксирован для исходного снимка 61240e7: Release сборка — 0 ошибок, 0 предупреждений; Domain.Tests — 11/11 прошло; Integration.Tests — 3 прошло, 4 PostgreSQL проверки пропущено из-за отсутствия локального сервера. CI PR № 25 на PostgreSQL 18 завершился двумя успешными прогонами `build-and-test` (https://github.com/mugern/my-project/actions/runs/48270321914/job/148186222280 и https://github.com/mugern/my-project/actions/runs/48270334815/job/148186264673). Свежий клон повторно собран, локальная продажа сохранилась после перезапуска приложения и повторной аутентификации менеджера.")
    add_paragraph(doc, "План демонстрации на 5–7 минут:")
    for i, text in enumerate([
        "Показать каталог, фильтр и карточку доступного автомобиля.",
        "Отправить обращение и открыть кабинет менеджера.",
        "Подтвердить обращение и объяснить фиксирование суммы.",
        "Оформить продажу; показать Sold, закрытие соседнего New и запись журнала.",
        "Кратко пояснить тест одновременных броней/продаж и разницу SQLite и PostgreSQL.",
    ], 1):
        p = doc.add_paragraph(style="List Number")
        p.paragraph_format.line_spacing = 1.0
        format_run(p.add_run(text), size=12)
    add_paragraph(doc, "Ответ на вопрос о двойной продаже: правило реализовано сразу на нескольких уровнях. Доменные методы запрещают неправильный переход, Version обнаруживает устаревшее изменение, уникальные индексы PostgreSQL не допускают повторную бронь или Sale, транзакция откатывает взаимосвязанные обновления, интеграционные тесты запускают параллельные команды в независимых контекстах.")

    doc.save(OUTPUT)
    print(OUTPUT)


if __name__ == "__main__":
    build()
