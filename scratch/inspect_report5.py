import os
import re
import zipfile
import xml.etree.ElementTree as ET
from collections import Counter, defaultdict
import openpyxl

DOCS_DIR = os.path.join(os.getcwd(), "Docs", "docs")
TC_MAIN = os.path.join(DOCS_DIR, "SEP490_Report5_Test_Cases_v2.xlsx")
TC_COPY = os.path.join(DOCS_DIR, "SEP490_Report5_Test_Cases_v2 (1).xlsx")
UT_FILE = os.path.join(DOCS_DIR, "SEP490_Report5_Unit_Test_v2.xlsx")
DOCX_FILE = os.path.join(DOCS_DIR, "SEP490_Report5_Test_Documentation_v2.docx")

TC_TOKEN_RE = re.compile(r'TC-[A-Za-z0-9._-]+')
UAT_TOKEN_RE = re.compile(r'(?:TC-)?UAT[A-Za-z0-9._-]*')

def inspect_tc_sheet(path, label):
    wb = openpyxl.load_workbook(path, data_only=False)
    print(f"\n=== {label}: sheets = {wb.sheetnames} ===")
    ws = wb["Test Cases"]
    print(f"Test Cases max_row={ws.max_row}, max_col={ws.max_column}")
    headers = [ws.cell(5, c).value for c in range(1, min(ws.max_column + 1, 15))]
    print(f"Row 5 headers: {headers}")
    rows = []
    for r in range(6, ws.max_row + 1):
        vals = [ws.cell(r, c).value for c in range(1, 8)]
        if any(v is not None for v in vals):
            rows.append((r, vals[0], vals[1], vals[2], vals[3]))
    print(f"Non-empty rows from row 6: {len(rows)}")
    if rows:
        print(f"First 5 rows: {rows[:5]}")
        print(f"Last 5 rows: {rows[-5:]}")
    return wb, rows

wb_main, rows_main = inspect_tc_sheet(TC_MAIN, "Test_Cases_v2.xlsx")
wb_copy, rows_copy = inspect_tc_sheet(TC_COPY, "Test_Cases_v2 (1).xlsx")

# Compare TC_MAIN and TC_COPY across all sheets
print("\n=== Comparing Test_Cases_v2.xlsx vs Test_Cases_v2 (1).xlsx ===")
for sname in set(wb_main.sheetnames) | set(wb_copy.sheetnames):
    if sname not in wb_main.sheetnames or sname not in wb_copy.sheetnames:
        print(f"Sheet presence mismatch: {sname}")
        continue
    s1, s2 = wb_main[sname], wb_copy[sname]
    diffs = []
    max_r = max(s1.max_row, s2.max_row)
    max_c = max(s1.max_column, s2.max_column)
    for r in range(1, max_r + 1):
        for c in range(1, max_c + 1):
            v1 = s1.cell(r, c).value
            v2 = s2.cell(r, c).value
            if v1 != v2:
                diffs.append((r, c, v1, v2))
    print(f"Sheet '{sname}': {len(diffs)} cell diffs")
    for d in diffs[:15]:
        print(f"  R{d[0]}C{d[1]}: main={d[2]!r} | copy={d[3]!r}")

# Print all 152 rows (row, tc_id, covers) from TC_COPY
print("\n=== All rows in Test_Cases_v2 (1).xlsx 'Test Cases' ===")
covers_groups = []
for r, tc_id, covers, lvl, title in rows_copy:
    covers_groups.append((r, tc_id, covers))
print(f"Total rows: {len(covers_groups)}")
# Group consecutive covers
grp_summary = []
for r, tc_id, covers in covers_groups:
    if grp_summary and grp_summary[-1][0] == covers:
        grp_summary[-1][1].append((r, tc_id))
    else:
        grp_summary.append((covers, [(r, tc_id)]))
for cov, items in grp_summary:
    print(f"  Covers={cov!r:10s} count={len(items):2d} rows={items[0][0]}..{items[-1][0]} old_ids={[x[1] for x in items]}")

# Check uniqueness of old_ids
old_ids = [x[1] for x in covers_groups]
dups = [k for k, v in Counter(old_ids).items() if v > 1]
print(f"\nUnique old IDs: {len(set(old_ids))} / {len(old_ids)}, duplicates: {dups}")

# Scan all TC-* tokens in all 3 xlsx files
def scan_xlsx(path, label):
    wb = openpyxl.load_workbook(path, data_only=False)
    tokens = Counter()
    uat_tokens = Counter()
    formula_tcs = []
    for sname in wb.sheetnames:
        ws = wb[sname]
        for r in range(1, ws.max_row + 1):
            for c in range(1, ws.max_column + 1):
                v = ws.cell(r, c).value
                if isinstance(v, str):
                    found = TC_TOKEN_RE.findall(v)
                    for t in found:
                        tokens[t] += 1
                        if v.startswith("="):
                            formula_tcs.append((sname, r, c, v))
                    for u in UAT_TOKEN_RE.findall(v):
                        uat_tokens[u] += 1
    print(f"\n=== Tokens in {label} ===")
    print(f"Total distinct TC-* tokens: {len(tokens)}, total occurrences: {sum(tokens.values())}")
    extra = sorted(set(tokens.keys()) - set(old_ids))
    print(f"TC-* NOT in 152 old_ids: {extra}")
    print(f"UAT tokens: {dict(uat_tokens)}")
    print(f"Formulas containing TC-*: {len(formula_tcs)}")
    for f in formula_tcs[:10]:
        print(" ", f)
    return tokens

t_main = scan_xlsx(TC_MAIN, "Test_Cases_v2.xlsx")
t_copy = scan_xlsx(TC_COPY, "Test_Cases_v2 (1).xlsx")
t_ut = scan_xlsx(UT_FILE, "Unit_Test_v2.xlsx")

# Scan DOCX
print("\n=== Scanning DOCX XML ===")
docx_tokens = Counter()
docx_uat = Counter()
with zipfile.ZipFile(DOCX_FILE, 'r') as z:
    xml_names = [n for n in z.namelist() if n.endswith('.xml')]
    for name in xml_names:
        data = z.read(name)
        try:
            root = ET.fromstring(data)
        except ET.ParseError:
            continue
        # Extract text per paragraph <w:p> if wordprocessingml
        w_ns = '{http://schemas.openxmlformats.org/wordprocessingml/2006/main}'
        p_elems = root.findall(f'.//{w_ns}p')
        if p_elems:
            file_tc_count = 0
            for p in p_elems:
                full_text = ''.join(t.text or '' for t in p.findall(f'.//{w_ns}t'))
                for tok in TC_TOKEN_RE.findall(full_text):
                    docx_tokens[tok] += 1
                    file_tc_count += 1
                for u in UAT_TOKEN_RE.findall(full_text):
                    docx_uat[u] += 1
            if file_tc_count > 0:
                print(f"  {name}: {file_tc_count} TC-* occurrences")
        else:
            raw_text = ''.join(root.itertext())
            found = TC_TOKEN_RE.findall(raw_text)
            if found:
                print(f"  {name} (non-w:p): {len(found)} TC-* occurrences")
                for tok in found:
                    docx_tokens[tok] += 1

print(f"DOCX total distinct TC-* tokens: {len(docx_tokens)}, total occurrences: {sum(docx_tokens.values())}")
docx_extra = sorted(set(docx_tokens.keys()) - set(old_ids))
print(f"DOCX TC-* NOT in 152 old_ids: {docx_extra}")
print(f"DOCX UAT tokens: {dict(docx_uat)}")

# Check file locks
print("\n=== Checking file locks ===")
for fpath in [TC_MAIN, TC_COPY, UT_FILE, DOCX_FILE]:
    try:
        with open(fpath, 'r+b'):
            print(f"  UNLOCKED: {os.path.basename(fpath)}")
    except PermissionError as e:
        print(f"  LOCKED (PermissionError): {os.path.basename(fpath)} - {e}")
