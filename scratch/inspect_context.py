import os
import zipfile
import xml.etree.ElementTree as ET
import openpyxl

DOCS_DIR = os.path.join(os.getcwd(), "Docs", "docs")
TC_COPY = os.path.join(DOCS_DIR, "SEP490_Report5_Test_Cases_v2 (1).xlsx")
DOCX_FILE = os.path.join(DOCS_DIR, "SEP490_Report5_Test_Documentation_v2.docx")

wb = openpyxl.load_workbook(TC_COPY, data_only=False)
ws = wb["Test Cases"]
print("=== F-07A / F-07B / F-12 / F-13 rows ===")
for r in list(range(48, 62)) + list(range(104, 118)):
    print(f"R{r:3d}: {ws.cell(r,1).value:8s} | {ws.cell(r,3).value:5s} | {ws.cell(r,6).value:11s} | {ws.cell(r,2).value}")

print("\n=== Demo Scenarios sheet ===")
ds = wb["Demo Scenarios"]
for r in range(1, ds.max_row + 1):
    vals = [ds.cell(r, c).value for c in range(1, 12)]
    if any(vals):
        print(f"R{r}: {vals}")

print("\n=== DOCX context around special paragraphs ===")
w_ns = '{http://schemas.openxmlformats.org/wordprocessingml/2006/main}'
with zipfile.ZipFile(DOCX_FILE, 'r') as z:
    root = ET.fromstring(z.read('word/document.xml'))
    ps = root.findall(f'.//{w_ns}p')
    targets = [47, 173, 177, 185, 193, 208, 220, 223, 226, 229, 241, 265, 403, 1993, 2084, 2166, 2171, 2176, 2181, 2269, 2324, 2437, 2457]
    for idx in targets:
        prev_txt = ''.join(t.text or '' for t in ps[idx-1].findall(f'.//{w_ns}t')) if idx > 0 else ''
        cur_txt = ''.join(t.text or '' for t in ps[idx].findall(f'.//{w_ns}t'))
        print(f"P#{idx}:")
        print(f"  PREV: {prev_txt[:120]}")
        print(f"  CURR: {cur_txt}")
