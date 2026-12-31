import os
import re
import shutil
import zipfile
from lxml import etree

DOCX_FILE = os.path.join(os.getcwd(), "Docs", "docs", "SEP490_Report5_Test_Documentation_v2.docx")
W_NS = "http://schemas.openxmlformats.org/wordprocessingml/2006/main"
XML_SPACE = "{http://www.w3.org/XML/1998/namespace}space"

EXACT_FIXES = {
    "TC-01.4, 01.7, 02.6, 02.7, 03.6, 03.7, 04.7, 04.8, TC-17.7":
        "TC-01.4, TC-01.5, TC-02.4, TC-02.5, TC-03.4, TC-03.5, TC-04.4, TC-04.5, TC-17.7",
    "TC-01.6, 01.9, 02.8, 02.9, 03.8, 03.9, 04.9, 04.10":
        "TC-01.6, TC-01.7, TC-02.6, TC-02.7, TC-03.6, TC-03.7, TC-04.6, TC-04.7",
    "Initial Review 2 test cases (TC-01..TC-12 and TC-16.1) for core workflows WF-01 and WF-02.":
        "Initial Review 2 test cases (TC-01.1..TC-11.14 and TC-16.1) for core workflows WF-01 and WF-02.",
}

tmp_path = DOCX_FILE + ".tmp"
applied = []

with zipfile.ZipFile(DOCX_FILE, "r") as zin, zipfile.ZipFile(tmp_path, "w") as zout:
    for item in zin.infolist():
        data = zin.read(item.filename)
        if item.filename == "word/document.xml":
            root = etree.fromstring(data)
            for idx, p in enumerate(root.findall(f".//{{{W_NS}}}p")):
                t_elems = p.findall(f".//{{{W_NS}}}t")
                if not t_elems:
                    continue
                full_text = "".join(t.text or "" for t in t_elems)
                if full_text in EXACT_FIXES:
                    new_text = EXACT_FIXES[full_text]
                    t_elems[0].text = new_text
                    if new_text != new_text.strip():
                        t_elems[0].set(XML_SPACE, "preserve")
                    for t in t_elems[1:]:
                        t.text = ""
                    applied.append((idx, full_text, new_text))
            data = etree.tostring(root, xml_declaration=True, encoding="UTF-8", standalone="yes")
        zout.writestr(item, data)

# Verify XML and check for any other bare shorthand XX.Y next to TC-
with zipfile.ZipFile(tmp_path, "r") as zcheck:
    root = etree.fromstring(zcheck.read("word/document.xml"))
    bare_re = re.compile(r'(?<!TC-)(?<!\d)\b(?:0[1-9]|1[0-8])\.\d+\b')
    leftover_bare = []
    for idx, p in enumerate(root.findall(f".//{{{W_NS}}}p")):
        txt = "".join(t.text or "" for t in p.findall(f".//{{{W_NS}}}t"))
        if "TC-" in txt:
            hits = bare_re.findall(txt)
            if hits:
                leftover_bare.append((idx, hits, txt[:140]))

shutil.move(tmp_path, DOCX_FILE)
print(f"Applied {len(applied)}/3 exact fixes:")
for idx, old, new in applied:
    print(f"  p[{idx}]: {old!r} -> {new!r}")
print(f"Remaining bare XX.Y near TC- in DOCX: {len(leftover_bare)}")
for item in leftover_bare:
    print(" ", item)
assert len(applied) == 3, f"Expected 3 fixes, applied {len(applied)}"
