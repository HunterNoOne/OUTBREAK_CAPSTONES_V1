import json
import os
import re
import shutil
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
XML_SPACE = "{http://www.w3.org/XML/1998/namespace}space"

# Canonical sequential group order for rows 6..157 (152 rows total)
# Maps Covers prefix -> (group_num, expected_count, start_sub_index)
GROUP_SPEC = [
    ("F-01",  1, 7, 1),
    ("F-02",  2, 7, 1),
    ("F-03",  3, 7, 1),
    ("F-04",  4, 7, 1),
    ("F-05",  5, 7, 1),
    ("F-06",  6, 7, 1),
    ("F-07A", 7, 7, 1),
    ("F-07B", 7, 7, 8),
    ("F-08A", 8, 7, 1),
    ("F-08B", 8, 7, 8),
    ("F-09",  9, 7, 1),
    ("F-10",  10, 7, 1),
    ("F-11A", 11, 7, 1),
    ("F-11B", 11, 7, 8),
    ("F-12",  12, 7, 1),
    ("F-13",  13, 7, 1),
    ("F-14",  14, 7, 1),
    ("F-15",  15, 7, 1),
    ("WF-01", 16, 1, 1),
    ("WF-02", 16, 1, 2),
    ("TR-",   17, 16, 1),
    ("NFR-",  18, 8, 1),
]

# Legacy/phantom IDs that were NOT in the 152 rows (left over from Review 2)
LEGACY_PHANTOM_FIXES = {
    "TC-07.4": "TC-01.2",  # Row 7 (F-01) Procedure referenced old TC-07.4 PlayMode
    "TC-07.6": "TC-09.6",  # EvacuationHelipad / Helipad defense System TC (F-09)
    "TC-13.1": "TC-05.6",  # DCA bulkhead door lockdown System TC (F-05)
}

# Exact paragraph-level range rewrites for DOCX summary/traceability paragraphs
DOCX_RANGE_REWRITES = {
    "TC-E2E.01, TC-01.1..TC-04.10, TC-05.1..TC-05.5, TC-06.3..TC-10.7, TC-16.1..TC-16.7, TC-17.1..TC-17.11":
        "TC-16.1, TC-01.1..TC-04.7, TC-06.1..TC-10.7, TC-15.1..TC-15.7, TC-17.1..TC-17.11",
    "TC-E2E.02, TC-05.6..TC-05.12, TC-11.1..TC-15.14, TC-17.12..TC-17.16":
        "TC-16.2, TC-05.1..TC-05.7, TC-11.1..TC-14.7, TC-17.12..TC-17.16",
    "TC-11.1, TC-11.4, TC-11.5, TC-11.7, TC-17.12..TC-17.14, TC-18.4":
        "TC-11.1, TC-11.2, TC-11.4, TC-11.7, TC-17.12..TC-17.14, TC-18.8",
    "TC-08.10, TC-11.2, TC-11.3, TC-12.2, TC-15.1..TC-15.14":
        "TC-08.13, TC-11.11, TC-11.13, TC-12.1..TC-13.7, TC-18.6",
    "TC-01.1, TC-02.2, TC-03.2, TC-06.5..TC-06.7; UT-F11":
        "TC-06.1..TC-06.6; UT-F11",
    "TC-05.1, TC-10.1, TC-10.5, TC-17.1..TC-17.3; UT-F06":
        "TC-10.3, TC-10.6, TC-10.7, TC-17.1..TC-17.3; UT-F06",
    "TC-01.3..TC-04.10, TC-07.1, TC-17.7; UT-F01, UT-F02, UT-F03":
        "TC-01.1..TC-04.7, TC-07.6, TC-17.7; UT-F01, UT-F02, UT-F03",
    "TC-07.1, TC-07.5, TC-07.10..TC-07.12, TC-07.14, TC-17.8; UT-F12":
        "TC-07.1..TC-07.3, TC-07.5..TC-07.7, TC-17.8; UT-F12",
    "TC-07.3, TC-07.7..TC-07.9, TC-07.15, TC-07.17, TC-17.9; UT-F04":
        "TC-07.8..TC-07.11, TC-07.13, TC-07.14, TC-17.9; UT-F04",
    "TC-05.6..TC-05.9, TC-05.11, TC-17.15; UT-F13":
        "TC-05.1..TC-05.4, TC-05.6, TC-17.15; UT-F13",
    "TC-15.1, TC-15.5..TC-15.7, TC-15.12; UT-F15":
        "TC-13.1..TC-13.4, TC-13.6; UT-F15",
    "Table 2.4 - Complete Register of Committed Test Cases (TC-01.1 to TC-18.4 & TC-E2E.01..02)":
        "Table 2.4 - Complete Register of Committed Test Cases (TC-01.1 to TC-18.8)",
    "TC-01.3..01.5, TC-02.3..02.5, TC-03.3..03.5, TC-04.4..04.6":
        "TC-01.1..TC-01.3, TC-02.1..TC-02.3, TC-03.1..TC-03.3, TC-04.1..TC-04.3",
    "TC-10.7, TC-17.1..17.4, TC-17.11":
        "TC-10.5, TC-17.1..TC-17.4, TC-17.11",
}


def build_mapping():
    wb_copy = openpyxl.load_workbook(TC_COPY, data_only=False)
    wb_main = openpyxl.load_workbook(TC_MAIN, data_only=False)
    ws_copy = wb_copy["Test Cases"]
    ws_main = wb_main["Test Cases"]

    # Build expected new IDs sequentially
    expected_specs = []
    for prefix, grp, count, start_sub in GROUP_SPEC:
        for i in range(count):
            expected_specs.append((prefix, f"TC-{grp:02d}.{start_sub + i}"))
    assert len(expected_specs) == 152, f"Expected 152 specs, got {len(expected_specs)}"

    rows_meta = []
    old_to_new = {}
    for idx in range(152):
        r = 6 + idx
        old_id_copy = ws_copy.cell(r, 1).value
        old_id_main = ws_main.cell(r, 1).value
        covers_copy = ws_copy.cell(r, 3).value
        covers_main = ws_main.cell(r, 3).value
        assert old_id_copy == old_id_main, f"Row {r} TC ID mismatch between main & copy: {old_id_main} vs {old_id_copy}"
        assert covers_copy == covers_main, f"Row {r} Covers mismatch between main & copy: {covers_main} vs {covers_copy}"

        prefix, new_id = expected_specs[idx]
        if prefix.endswith("-"):
            assert str(covers_copy).startswith(prefix), f"Row {r}: expected Covers starting with {prefix}, got {covers_copy}"
        else:
            assert str(covers_copy) == prefix, f"Row {r}: expected Covers == {prefix}, got {covers_copy}"

        old_to_new[old_id_copy] = new_id
        rows_meta.append({
            "row": r,
            "covers": covers_copy,
            "level": ws_copy.cell(r, 6).value,
            "old_id": old_id_copy,
            "new_id": new_id,
            "description": ws_copy.cell(r, 2).value,
        })

    # Verify strict 152-to-152 bijection
    assert len(old_to_new) == 152, f"Duplicate old IDs! len={len(old_to_new)}"
    assert len(set(old_to_new.values())) == 152, "Duplicate new IDs!"
    for k in LEGACY_PHANTOM_FIXES:
        assert k not in old_to_new, f"Legacy phantom key {k} collides with real old_id!"

    # Save mapping JSON for verifier-report5
    os.makedirs(os.path.dirname(MAPPING_JSON), exist_ok=True)
    with open(MAPPING_JSON, "w", encoding="utf-8") as f:
        json.dump({
            "total_rows": 152,
            "old_to_new": old_to_new,
            "legacy_phantom_fixes": LEGACY_PHANTOM_FIXES,
            "docx_range_rewrites": DOCX_RANGE_REWRITES,
            "rows": rows_meta,
        }, f, indent=2, ensure_ascii=False)
    print(f"Saved mapping table to {MAPPING_JSON} ({len(old_to_new)} rows)")
    return old_to_new


def build_regex(full_map):
    keys_sorted = sorted(full_map.keys(), key=len, reverse=True)
    return re.compile(
        r'(?<![A-Za-z0-9_])(' + '|'.join(re.escape(k) for k in keys_sorted) + r')(?![0-9])'
    )


def update_xlsx(path, pattern, full_map):
    wb = openpyxl.load_workbook(path, data_only=False)
    cells_changed = 0
    replacements = 0

    def repl(m):
        nonlocal replacements
        replacements += 1
        return full_map[m.group(1)]

    for sname in wb.sheetnames:
        ws = wb[sname]
        for r in range(1, ws.max_row + 1):
            for c in range(1, ws.max_column + 1):
                val = ws.cell(r, c).value
                if isinstance(val, str) and "TC-" in val:
                    new_val = pattern.sub(repl, val)
                    if new_val != val:
                        ws.cell(r, c).value = new_val
                        cells_changed += 1

    wb.save(path)
    print(f"Updated {os.path.basename(path)}: {cells_changed} cells changed, {replacements} token replacements")
    return cells_changed, replacements


def replace_paragraph_runs(p_elem, pattern, full_map, stats):
    t_elems = p_elem.findall(f".//{{{W_NS}}}t")
    if not t_elems:
        return False

    texts = [t.text or "" for t in t_elems]
    full_text = "".join(texts)
    if "TC-" not in full_text:
        return False

    # Case 1: Exact range-summary paragraph rewrite
    if full_text in DOCX_RANGE_REWRITES:
        new_text = DOCX_RANGE_REWRITES[full_text]
        t_elems[0].text = new_text
        if new_text != new_text.strip():
            t_elems[0].set(XML_SPACE, "preserve")
        for t in t_elems[1:]:
            t.text = ""
        stats["range_rewrites"] += 1
        stats["paragraphs_changed"] += 1
        return True

    # Case 2: Run-aware simultaneous regex replacement across <w:t> spans
    matches = list(pattern.finditer(full_text))
    if not matches:
        return False

    # Build character offsets for each <w:t> element
    # Process matches in reverse order so earlier offsets stay valid
    changed = False
    for m in reversed(matches):
        m_start, m_end = m.start(), m.end()
        old_tok = m.group(1)
        new_tok = full_map[old_tok]
        stats["token_replacements"] += 1
        if new_tok == old_tok:
            continue

        # Recompute current offsets of t_elems
        offsets = []
        pos = 0
        for t in t_elems:
            txt = t.text or ""
            offsets.append((pos, pos + len(txt)))
            pos += len(txt)

        # Find overlapping t_elems
        first_idx = None
        for idx, (s, e) in enumerate(offsets):
            if e <= m_start or s >= m_end:
                continue
            txt = t_elems[idx].text or ""
            local_start = max(0, m_start - s)
            local_end = min(len(txt), m_end - s)
            if first_idx is None:
                first_idx = idx
                new_txt = txt[:local_start] + new_tok + txt[local_end:]
            else:
                new_txt = txt[:local_start] + txt[local_end:]
            t_elems[idx].text = new_txt
            if new_txt != new_txt.strip() or (len(new_txt) > 0 and (new_txt[0] == " " or new_txt[-1] == " ")):
                t_elems[idx].set(XML_SPACE, "preserve")
        changed = True

    if changed:
        stats["paragraphs_changed"] += 1
    return changed


def update_docx(path, pattern, full_map):
    stats = Counter()
    tmp_path = path + ".tmp"
    xml_targets = set()

    with zipfile.ZipFile(path, "r") as zin, zipfile.ZipFile(tmp_path, "w") as zout:
        for item in zin.infolist():
            data = zin.read(item.filename)
            if item.filename == "word/document.xml" or (
                item.filename.startswith("word/header") and item.filename.endswith(".xml")
            ) or (
                item.filename.startswith("word/footer") and item.filename.endswith(".xml")
            ):
                root = etree.fromstring(data)
                file_changed = False
                for p in root.findall(f".//{{{W_NS}}}p"):
                    if replace_paragraph_runs(p, pattern, full_map, stats):
                        file_changed = True
                if file_changed:
                    xml_targets.add(item.filename)
                    data = etree.tostring(root, xml_declaration=True, encoding="UTF-8", standalone="yes")
            # Preserve exact ZipInfo compression type
            zout.writestr(item, data)

    # Verify the new zip & XML parse cleanly before replacing original
    with zipfile.ZipFile(tmp_path, "r") as zcheck:
        etree.fromstring(zcheck.read("word/document.xml"))

    shutil.move(tmp_path, path)
    print(
        f"Updated {os.path.basename(path)}: modified {sorted(xml_targets)}, "
        f"paragraphs_changed={stats['paragraphs_changed']}, "
        f"range_rewrites={stats['range_rewrites']}, "
        f"token_replacements={stats['token_replacements']}"
    )
    return stats


def main():
    old_to_new = build_mapping()
    full_map = dict(old_to_new)
    full_map.update(LEGACY_PHANTOM_FIXES)
    pattern = build_regex(full_map)

    update_xlsx(TC_MAIN, pattern, full_map)
    update_xlsx(TC_COPY, pattern, full_map)
    update_xlsx(UT_FILE, pattern, full_map)
    update_docx(DOCX_FILE, pattern, full_map)


if __name__ == "__main__":
    main()
