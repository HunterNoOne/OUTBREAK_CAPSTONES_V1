import os
import re
import zipfile
import xml.etree.ElementTree as ET
import openpyxl

DOCS_DIR = os.path.join(os.getcwd(), "Docs", "docs")
TC_COPY = os.path.join(DOCS_DIR, "SEP490_Report5_Test_Cases_v2 (1).xlsx")
DOCX_FILE = os.path.join(DOCS_DIR, "SEP490_Report5_Test_Documentation_v2.docx")

wb = openpyxl.load_workbook(TC_COPY, data_only=False)
ws = wb["Test Cases"]
print("=== ALL 152 ROWS (row, old_id, covers, level) ===")
old_ids = set()
for r in range(6, 158):
    tc_id = ws.cell(r, 1).value
    covers = ws.cell(r, 3).value
    level = ws.cell(r, 6).value
    old_ids.add(tc_id)
    print(f"R{r:3d}: {str(tc_id):10s} | {str(covers):8s} | {str(level)}")

print("\n=== EXTRA TC-* IN EXCEL (TC-07.4, TC-07.6, TC-13.1, etc.) ===")
TC_RE = re.compile(r'TC-[A-Za-z0-9._-]+')
for sname in wb.sheetnames:
    s = wb[sname]
    for r in range(1, s.max_row + 1):
        for c in range(1, s.max_column + 1):
            v = s.cell(r, c).value
            if isinstance(v, str):
                for tok in TC_RE.findall(v):
                    if tok not in old_ids:
                        print(f"  [{sname}] R{r}C{c}: {tok!r} in {v!r}")

print("\n=== DOCX PARAGRAPHS WITH NON-152 TC-* OR '..' RANGES ===")
w_ns = '{http://schemas.openxmlformats.org/wordprocessingml/2006/main}'
with zipfile.ZipFile(DOCX_FILE, 'r') as z:
    root = ET.fromstring(z.read('word/document.xml'))
    for i, p in enumerate(root.findall(f'.//{w_ns}p')):
        txt = ''.join(t.text or '' for t in p.findall(f'.//{w_ns}t'))
        if 'TC-' in txt:
            toks = TC_RE.findall(txt)
            extra = [t for t in toks if t.rstrip('.,;:') not in old_ids]
            if extra or '..' in txt:
                print(f"  P#{i}: extra={extra} | {txt}")
