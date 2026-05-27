#!/usr/bin/env python3
"""Convert all .docx files in Assets/docs/Design/ to .md (UTF-8)."""

import os
import re
from docx import Document
from docx.oxml.ns import qn

DESIGN_DIR = "Assets/docs/Design"

def get_heading_level(paragraph):
    """Determine heading level from paragraph style or font size."""
    style_name = paragraph.style.name if paragraph.style else ""
    if style_name.startswith("Heading"):
        try:
            return int(style_name.split()[-1])
        except ValueError:
            return 1

    # Fallback: detect by font size in runs
    for run in paragraph.runs:
        sz = run.font.size
        if sz:
            pt = sz.pt
            if pt >= 18:
                return 1
            elif pt >= 16:
                return 2
            elif pt >= 14:
                return 3
            elif pt >= 12:
                return 4
    return None


def is_bold(run):
    """Check if a run is bold."""
    return run.bold or (run.font and run.font.bold)


def is_italic(run):
    """Check if a run is italic."""
    return run.italic or (run.font and run.font.italic)


def run_to_markdown(run):
    """Convert a single run to markdown text with formatting."""
    text = run.text
    if not text:
        return ""

    # Escape markdown special characters except for our formatting
    # We handle _, *, ` carefully

    bold = is_bold(run)
    italic = is_italic(run)

    if bold and italic:
        return f"***{text}***"
    elif bold:
        return f"**{text}**"
    elif italic:
        return f"*{text}*"
    return text


def paragraph_to_markdown(para):
    """Convert a paragraph to markdown text."""
    # Check if it's a heading
    level = get_heading_level(para)
    if level:
        text = para.text.strip()
        if text:
            return f"{'#' * level} {text}\n"
        return ""

    # Check if it's a list item
    numPr = para._element.find(qn("w:pPr") + "/" + qn("w:numPr"))
    if numPr is not None:
        # Bullet or numbered list
        text = "".join(run_to_markdown(r) for r in para.runs).strip()
        if text:
            return f"- {text}\n"
        return ""

    # Check if it's a table (handled separately)
    # Normal paragraph
    text = "".join(run_to_markdown(r) for r in para.runs).strip()
    if not text:
        return "\n"
    return text + "\n\n"


def table_to_markdown(table):
    """Convert a table to markdown format."""
    lines = []
    rows = table.rows
    if not rows:
        return ""

    # Determine column count
    ncols = len(rows[0].cells)

    # Header row
    header_cells = []
    for cell in rows[0].cells:
        header_cells.append(cell.text.strip().replace("\n", " "))
    lines.append("| " + " | ".join(header_cells) + " |")

    # Separator
    lines.append("| " + " | ".join(["---"] * ncols) + " |")

    # Data rows
    for row in rows[1:]:
        row_cells = []
        for cell in row.cells:
            row_cells.append(cell.text.strip().replace("\n", " "))
        lines.append("| " + " | ".join(row_cells) + " |")

    return "\n".join(lines) + "\n\n"


def convert_docx_to_md(docx_path, md_path):
    """Convert a .docx file to .md file."""
    print(f"Converting: {docx_path} -> {md_path}")
    doc = Document(docx_path)

    md_lines = []

    # Add title from filename
    base_name = os.path.splitext(os.path.basename(docx_path))[0]
    md_lines.append(f"# {base_name}\n\n")

    # Process body elements in order
    body = doc.element.body
    # We'll iterate through paragraphs and tables in document order
    # by walking the body children

    # Track tables we've already output
    processed_tables = set()

    for child in body:
        tag = child.tag.split("}")[-1] if "}" in child.tag else child.tag

        if tag == "p":
            # Find the paragraph object matching this element
            for para in doc.paragraphs:
                if para._element is child:
                    md = paragraph_to_markdown(para)
                    if md:
                        md_lines.append(md)
                    break

        elif tag == "tbl":
            # Find the table object matching this element
            for table in doc.tables:
                if table._element is child and id(table) not in processed_tables:
                    processed_tables.add(id(table))
                    md = table_to_markdown(table)
                    if md:
                        md_lines.append(md)
                    break

    # If we got almost nothing from the structured approach, fall back to simple text
    text_content = "".join(md_lines)
    if len(text_content.strip()) < 20:
        # Fallback: just dump paragraph text
        md_lines = [f"# {base_name}\n\n"]
        for para in doc.paragraphs:
            t = para.text.strip()
            if t:
                md_lines.append(t + "\n\n")

    with open(md_path, "w", encoding="utf-8") as f:
        f.write("".join(md_lines))

    print(f"  Done: {len(''.join(md_lines))} bytes written")


def main():
    """Main entry point."""
    if not os.path.isdir(DESIGN_DIR):
        print(f"Directory not found: {DESIGN_DIR}")
        return

    docx_files = [f for f in os.listdir(DESIGN_DIR) if f.endswith(".docx") and not f.endswith(".docx.meta")]
    docx_files.sort()

    if not docx_files:
        print("No .docx files found.")
        return

    print(f"Found {len(docx_files)} .docx files to convert.\n")

    for docx_file in docx_files:
        docx_path = os.path.join(DESIGN_DIR, docx_file)
        md_name = os.path.splitext(docx_file)[0] + ".md"
        md_path = os.path.join(DESIGN_DIR, md_name)
        convert_docx_to_md(docx_path, md_path)

    print(f"\nAll conversions complete. Output in: {DESIGN_DIR}/")


if __name__ == "__main__":
    main()
