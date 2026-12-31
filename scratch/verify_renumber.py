import json
import os
import re
import zipfile
from collections import Counter
import openpyxl
from lxml import etree

WORKSPACE = os.getcwd()
DOCS_DIR = os.path.join(WORKSPACE, "Docs", "docs")
TC_MAIN = os.path.join(DOCS_DIR, "SEP490_Report5_Test_Cases_v2.xlsx")
TC_COPY = os.path.join(DOCS_DIR, "SEP490_Report5_Test_Cases_v2 (1).xlsx")
UT_FILE = os.path.join(DOCS_DIR, "SEP490_Report5_Unit_Test_v2.xlsx")
DOCX_FILE = os.path.join(DOCS_DIR, "SEP490_Report5_Test_Documentation_v2.docx")
MAPPING_JSON = os.path.join(WORKSPACE, "scratch", "tc_id_mapping.json")

W_NS = "http://schemas.openxmlformats.org/wordprocessingml/2006/main"
SINGLE_TC_RE = re.compile(r'TC-(?:[0-9]{2}\.[0-9]+|E2E\.[0-9]+)')

with open(MAPPING_JSON, "r", encoding="utf-8") as f:
    mapping_data = json.load(f)

expected_new_ids = [r["new_id"] for r in mapping_data["rows"]]
valid_new_set = set(expected_new_ids)
assert len(valid_new_set) == 152

# 1. Verify both Test Cases workbooks
for path in [TC_MAIN, TC_COPY]:
    wb = openpyxl.load_workbook(path, data_only=False)
    ws = wb["Test Cases"]
    actual_ids = [ws.cell(r, 1).value for r in range(6, 158)]
    assert actual_ids == expected_new_ids, f"Mismatch in {os.path.basename(path)}!"
    # Check all sheets for invalid TC-* tokens and count formulas
    invalid = []
    formula_count = 0
    for sname in wb.sheetnames:
        s = wb[sname]
        for r in range(1, s.max_row + 1):
            for c in range(1, s.max_column + 1):
                v = s.cell(r, c).value
                if isinstance(v, str):
                    if v.startswith("="):
                        formula_count += 1
                    for tok in SINGLE_TC_RE.findall(v):
                        if tok not in valid_new_set:
                            invalid.append((sname, r, c, tok, v))
    print(f"[OK] {os.path.basename(path)}: 152/152 sequential, formulas={formula_count}, invalid_tc_tokens={len(invalid)}")
    assert not invalid, f"Invalid tokens in {path}: {invalid}"

# 2. Verify Unit Test workbook
wb_ut = openpyxl.load_workbook(UT_FILE, data_only=False)
ut_tokens = []
ut_invalid = []
ut_formulas = 0
for sname in wb_ut.sheetnames:
    s = wb_ut[sname]
    for r in range(1, s.max_row + 1):
        for c in range(1, s.max_column + 1):
            v = s.cell(r, c).value
            if isinstance(v, str):
                if v.startswith("="):
                    ut_formulas += 1
                for tok in SINGLE_TC_RE.findall(v):
                    ut_tokens.append(tok)
                    if tok not in valid_new_set:
                        ut_invalid.append((sname, r, c, tok, v))
print(f"[OK] {os.path.basename(UT_FILE)}: {len(ut_tokens)} TC refs ({len(set(ut_tokens))} unique), formulas={ut_formulas}, invalid={len(ut_invalid)}")
assert not ut_invalid, f"Invalid tokens in UT: {ut_invalid}"

# 3. Verify DOCX
with zipfile.ZipFile(DOCX_FILE, "r") as z:
    root = etree.fromstring(z.read("word/document.xml"))
    docx_invalid = []
    docx_tokens = Counter()
    for i, p in enumerate(root.findall(f".//{{{W_NS}}}p")):
        txt = "".join(t.text or "" for t in p.findall(f".//{{{W_NS}}}t"))
        for tok in SINGLE_TC_RE.findall(txt):
            docx_tokens[tok] += 1
            if tok not in valid_new_set:
                docx_invalid.append((i, tok, txt[:120]))

    # Also check Table 2.4 has all 152 new IDs in exact order
    tables = root.findall(f".//{{{W_NS}}}tbl")
    table24_ids = []
    for tbl in tables:
        rows = tbl.findall(f"./{{{W_NS}}}tr")
        if len(rows) == 153:  # 1 header + 152 rows
            for tr in rows[1:]:
                tcs = tr.findall(f"./{{{W_NS}}}tc")
                first_cell = "".join(t.text or "" for t in tcs[0].findall(f".//{{{W_NS}}}t")).strip()
                table24_ids.append(first_cell)
            break

print(f"[OK] {os.path.basename(DOCX_FILE)}: {sum(docx_tokens.values())} TC refs ({len(docx_tokens)} unique), invalid={len(docx_invalid)}")
assert not docx_invalid, f"Invalid tokens in DOCX: {docx_invalid[:10]}"
print(f"[OK] DOCX Table 2.4 row count = {len(table24_ids)}, exact match with Excel 152 rows = {table24_ids == expected_new_ids}")
assert table24_ids == expected_new_ids, "Table 2.4 mismatch!"
print("ALL CHECKS PASSED 100%!")
