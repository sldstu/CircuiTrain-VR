from pathlib import Path
from docx import Document
from docx.shared import Inches, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT, WD_CELL_VERTICAL_ALIGNMENT
from docx.oxml import OxmlElement
from docx.oxml.ns import qn

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "Docs" / "Checking_Progress_and_Assessment_Rules.docx"

NAVY = "17365D"
LIGHT_BLUE = "EAF2F8"
PALE = "F7F9FB"
GRID = "D9D9D9"

def shade(cell, color):
    tc_pr = cell._tc.get_or_add_tcPr()
    shd = OxmlElement("w:shd")
    shd.set(qn("w:fill"), color)
    tc_pr.append(shd)

def borders(cell):
    tc_pr = cell._tc.get_or_add_tcPr()
    tc_borders = tc_pr.first_child_found_in("w:tcBorders")
    if tc_borders is None:
        tc_borders = OxmlElement("w:tcBorders")
        tc_pr.append(tc_borders)
    for edge in ("top", "left", "bottom", "right", "insideH", "insideV"):
        tag = "w:" + edge
        node = tc_borders.find(qn(tag))
        if node is None:
            node = OxmlElement(tag)
            tc_borders.append(node)
        node.set(qn("w:val"), "single")
        node.set(qn("w:sz"), "6")
        node.set(qn("w:color"), GRID)

def set_cell_margins(cell, top=90, start=110, bottom=90, end=110):
    tc = cell._tc
    tc_pr = tc.get_or_add_tcPr()
    tc_mar = tc_pr.first_child_found_in("w:tcMar")
    if tc_mar is None:
        tc_mar = OxmlElement("w:tcMar")
        tc_pr.append(tc_mar)
    for name, value in (("top", top), ("start", start), ("bottom", bottom), ("end", end)):
        node = tc_mar.find(qn("w:" + name))
        if node is None:
            node = OxmlElement("w:" + name)
            tc_mar.append(node)
        node.set(qn("w:w"), str(value))
        node.set(qn("w:type"), "dxa")

def set_repeat_table_header(row):
    tr_pr = row._tr.get_or_add_trPr()
    node = OxmlElement("w:tblHeader")
    node.set(qn("w:val"), "true")
    tr_pr.append(node)

def set_width(cell, inches):
    cell.width = Inches(inches)
    tc_pr = cell._tc.get_or_add_tcPr()
    tc_w = tc_pr.find(qn("w:tcW"))
    if tc_w is None:
        tc_w = OxmlElement("w:tcW")
        tc_pr.append(tc_w)
    tc_w.set(qn("w:w"), str(int(inches * 1440)))
    tc_w.set(qn("w:type"), "dxa")

def add_text(paragraph, text, bold=False, color=None, size=None):
    run = paragraph.add_run(text)
    run.bold = bold
    run.font.name = "Aptos"
    run._element.rPr.rFonts.set(qn("w:ascii"), "Aptos")
    run._element.rPr.rFonts.set(qn("w:hAnsi"), "Aptos")
    if color:
        run.font.color.rgb = RGBColor.from_string(color)
    if size:
        run.font.size = Pt(size)
    return run

def table(doc, headers, rows, widths):
    tbl = doc.add_table(rows=1, cols=len(headers))
    tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
    tbl.style = "Table Grid"
    header = tbl.rows[0]
    set_repeat_table_header(header)
    for i, text in enumerate(headers):
        cell = header.cells[i]
        set_width(cell, widths[i]); shade(cell, NAVY); borders(cell); set_cell_margins(cell)
        cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER
        p = cell.paragraphs[0]; p.alignment = WD_ALIGN_PARAGRAPH.CENTER
        add_text(p, text, bold=True, color="FFFFFF", size=9)
    for row_index, row in enumerate(rows):
        cells = tbl.add_row().cells
        for i, text in enumerate(row):
            cell = cells[i]
            set_width(cell, widths[i]); borders(cell); set_cell_margins(cell)
            if row_index % 2 == 1:
                shade(cell, PALE)
            cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER
            p = cell.paragraphs[0]
            p.alignment = WD_ALIGN_PARAGRAPH.CENTER if i == 1 else WD_ALIGN_PARAGRAPH.LEFT
            add_text(p, str(text), size=9)
    doc.add_paragraph().paragraph_format.space_after = Pt(2)
    return tbl

def bullet(doc, text):
    p = doc.add_paragraph(style="List Bullet")
    p.paragraph_format.space_after = Pt(3)
    add_text(p, text, size=10.5)

def heading(doc, text, level=1):
    p = doc.add_paragraph(style=f"Heading {level}")
    p.paragraph_format.space_before = Pt(12 if level == 1 else 8)
    p.paragraph_format.space_after = Pt(5)
    run = p.add_run(text)
    run.font.name = "Aptos Display"
    run._element.rPr.rFonts.set(qn("w:ascii"), "Aptos Display")
    run._element.rPr.rFonts.set(qn("w:hAnsi"), "Aptos Display")
    run.font.color.rgb = RGBColor(0, 0, 0)
    return p

doc = Document()
section = doc.sections[0]
section.top_margin = Inches(0.72)
section.bottom_margin = Inches(0.72)
section.left_margin = Inches(0.78)
section.right_margin = Inches(0.78)

styles = doc.styles
styles["Normal"].font.name = "Aptos"
styles["Normal"]._element.rPr.rFonts.set(qn("w:ascii"), "Aptos")
styles["Normal"]._element.rPr.rFonts.set(qn("w:hAnsi"), "Aptos")
styles["Normal"].font.size = Pt(10.5)
styles["Normal"].paragraph_format.space_after = Pt(5)
styles["Heading 1"].font.size = Pt(15)
styles["Heading 1"].font.bold = True
styles["Heading 2"].font.size = Pt(12)
styles["Heading 2"].font.bold = True

footer_p = section.footer.paragraphs[0]
footer_p.alignment = WD_ALIGN_PARAGRAPH.CENTER
add_text(footer_p, "CircuiTrain Project Checking Progress Documentation", color="666666", size=8)

title = doc.add_paragraph(style="Title")
title.alignment = WD_ALIGN_PARAGRAPH.CENTER
title.paragraph_format.space_after = Pt(4)
add_text(title, "CircuiTrain Progress and Assessment Rules", bold=True, size=21)
subtitle = doc.add_paragraph()
subtitle.alignment = WD_ALIGN_PARAGRAPH.CENTER
subtitle.paragraph_format.space_after = Pt(13)
add_text(subtitle, "Project checking summary", color="555555", size=11)

p = doc.add_paragraph()
p.paragraph_format.space_after = Pt(8)
add_text(p, "Purpose. ", bold=True)
add_text(p, "This document summarizes CircuiTrain's completed planning and asset progress, with emphasis on how a learner is determined as passing or not yet competent. The design authority is the CircuiTrain Game Design Document version 0.8.")

heading(doc, "What has been completed", 1)
for text in [
    "Complete Game Design Document covering mission route, locations, tutors, tools, assessment, learner history, instructor review, and offline transfer.",
    "Curriculum and rule traceability document based on TESDA Electrical Installation and Maintenance materials and PEC planning references. Exact participant-facing electrical rules remain subject to qualified-adviser approval.",
    "Adaptive feedback design that gives a short result first, asks the learner to reflect, then offers optional hints, evidence, refresher practice, and learner-chosen full correction.",
    "Prepared 3D character and boss assets with mobile-oriented versions, basic rigs, animation controllers, colliders, Unity prefabs, and an art-review scene.",
    "Twenty-one owner-supplied environment props organized across the Hub Workshop, Residential House, School Building, Industrial Factory, and Power Plant.",
    "A specified first vertical-slice mission: HUB-TOOLS-01 Tool Identification and Selection."
]: bullet(doc, text)

heading(doc, "Assessment score calculation", 1)
p = doc.add_paragraph()
add_text(p, "Every assessed mission is worth 100 points. ", bold=True)
add_text(p, "The total is divided equally across four categories so the game assesses more than whether the final answer looks correct.")
table(doc, ["Category", "Maximum", "What it measures"], [
    ("Task Completion", "25", "Did the learner complete the required task state?"),
    ("Procedure", "25", "Did the learner follow the required safe sequence?"),
    ("Technical Accuracy", "25", "Was the first confirmed choice correct, or was it corrected later?"),
    ("Safety", "25", "Did the learner demonstrate and maintain the required safety behavior?"),
    ("Total", "100", "Overall mission score")
], [1.6, 0.8, 4.7])
p = doc.add_paragraph()
add_text(p, "Each category has five stable rubric items worth up to 5 points each. ", bold=True)
add_text(p, "This gives 20 observable scoring items per assessed mission.")

passing_heading = heading(doc, "Passing rule", 1)
passing_heading.paragraph_format.page_break_before = True
p = doc.add_paragraph()
add_text(p, "A learner passes only when both conditions are true: ", bold=True)
add_text(p, "the stored unrounded score is at least 60.0, and every applicable safety gate passes.")
table(doc, ["Earned score", "Safety gate", "Final result"], [
    ("59.5", "Passed", "Not Yet Competent"),
    ("60.0", "Passed", "Passed or Competent"),
    ("85.0", "Failed", "Not Yet Competent. The earned score is still retained."),
    ("100.0", "Passed", "Passed or Competent")
], [1.2, 1.1, 4.8])
p = doc.add_paragraph()
add_text(p, "Important. ", bold=True)
add_text(p, "Scores may be displayed to one decimal place, but display rounding never changes the result. A score of 59.5 is not a pass.")

heading(doc, "Safety gate override", 1)
p = doc.add_paragraph()
add_text(p, "A safety gate is a mission-specific critical requirement. ", bold=True)
add_text(p, "It can override a high numerical score, but it does not erase the learner's category scores. For example, an earned score of 85 with a failed required safety gate remains recorded as 85, but the final assessment result is Not Yet Competent. The saved record identifies the failed gate, supporting evidence, and the recommended refresher.")
p = doc.add_paragraph()
add_text(p, "HUB-TOOLS-01 note. ", bold=True)
add_text(p, "Incorrect tool selections and quiz answers are coaching and scoring mistakes, not automatic safety-gate failures. An unexpected live simulation state is a technical interruption and is recorded as Invalid rather than as a fabricated learner failure.")

heading(doc, "Partial credit rules", 1)
table(doc, ["Item type", "Points" , "Rule"], [
    ("Task", "5 or 0", "5 when the required final task state is correct. A corrected final task can earn full task credit."),
    ("Procedure", "5, 2.5, or 0", "5 for the correct sequence first time. 2.5 only for an explicitly repeatable step correctly redone after a sequence correction."),
    ("Accuracy", "5, 2.5, or 0", "5 for a correct first confirmed choice. 2.5 when corrected later in the same attempt."),
    ("Safety", "5 or 0", "5 only when the required safety behavior is observed and maintained."),
    ("Hint", "No deduction", "A hint costs no points but cannot erase a previously recorded incorrect action.")
], [1.0, 1.1, 5.0])

heading(doc, "Attempt history and refresher rules", 1)
for text in [
    "Every valid attempt saves its score, category totals, item evidence, feedback, and outcome.",
    "Learners can review mission history, mission average, pass rate, and overall average.",
    "A targeted unscored refresher is required after two consecutive valid failed attempts in one mission, or after at least three valid attempts with a mission average below 60.",
    "The refresher revisits weak skills and asks the learner to apply them in new practice before another scored attempt.",
    "Technical interruptions are Invalid. They do not lower averages, pass rates, or count as a failed scored attempt.",
    "For the offline version, learners export their record file and instructors import it only after the learner agrees to be assigned to the instructor's local roster."
]: bullet(doc, text)

heading(doc, "First mission example", 1)
p = doc.add_paragraph()
add_text(p, "HUB-TOOLS-01 Tool Identification and Selection. ", bold=True)
add_text(p, "Manong Ohmar teaches the purpose and limitation of the insulated screwdriver, voltage-testing instrument, lineman's pliers, and wire stripper. The learner completes guided unscored practice, confirms readiness, matches tools to independent job cards, completes safety and limits questions, reviews the tray, and submits the attempt. The training board remains disconnected; this first mission does not require energizing an electrical installation.")

heading(doc, "Immediate next target", 1)
p = doc.add_paragraph()
add_text(p, "Complete and verify the HUB-TOOLS-01 Unity vertical slice: ", bold=True)
add_text(p, "workshop blockout, teaching dialogue, controller and desktop input, scoring, saved records, learner export, instructor import, restart recovery, and automated tests. Full Unity Play Mode and Android verification remain pending and should not yet be presented as complete.")

doc.core_properties.title = "CircuiTrain Progress and Assessment Rules"
doc.core_properties.subject = "Project checking summary"
doc.core_properties.author = "CircuiTrain Development Team"
doc.save(OUT)
print(OUT)
