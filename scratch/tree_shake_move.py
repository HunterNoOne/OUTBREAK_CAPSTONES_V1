#!/usr/bin/env python3
"""
Transitive Reachability Graph (BFS Tree-Shaking) for Unity project OUTBREAK_CAPSTONES_V1.
Moves unreachable assets (+ .meta files) to _UnusedBackup/Assets/... preserving relative paths.
Never permanently deletes files. Guarantees 0 broken GUID references in kept files.
"""

import argparse
import os
import re
import shutil
import sys
import time
from collections import Counter, defaultdict, deque
from pathlib import Path

PROJECT_ROOT = Path(__file__).resolve().parent.parent
ASSETS_DIR = PROJECT_ROOT / "Assets"
PROJECT_SETTINGS_DIR = PROJECT_ROOT / "ProjectSettings"
BACKUP_ROOT = PROJECT_ROOT / "_UnusedBackup"
REPORT_PATH = PROJECT_ROOT / "Docs" / "Cleaned_Unused_Assets.md"

GUID_LINE_RE = re.compile(rb"^guid:\s*([0-9a-f]{32})\b", re.MULTILINE)
GUID_ANY_RE = re.compile(rb"(?<![0-9a-fA-F])[0-9a-f]{32}(?![0-9a-fA-F])")

ACTIVE_SCENES = [
    "Assets/Scenes/Trieu/V3/Trieu_Login_V2.unity",
    "Assets/Scenes/Trieu/V3/Trieu_Lobby_V3.unity",
    "Assets/Scenes/Trieu/V3/Map_bio_1_V4.unity",
    "Assets/Scenes/Khoa/Map_Forest.unity",
]

ACTIVE_SCENE_FOLDERS = [
    "Assets/Scenes/Trieu/V3/Trieu_Login_V2",
    "Assets/Scenes/Trieu/V3/Trieu_Lobby_V3",
    "Assets/Scenes/Trieu/V3/Map_bio_1_V4",
    "Assets/Scenes/Khoa/Map_Forest",
]

PROTECTED_PREFIXES = (
    "Assets/Settings/",
    "Assets/HDRPDefaultResources/",
    "Assets/Photon/",
    "Assets/Firebase/",
    "Assets/Plugins/",
    "Assets/Fonts/",
    "Assets/StreamingAssets/",
    "Assets/Script/",
    "Assets/Scripts/",
    "Assets/Editor/",
)

PROTECTED_EXTENSIONS = {
    ".cs", ".asmdef", ".asmref", ".dll", ".so", ".a", ".bundle", ".srcaar",
    ".inputactions", ".shader", ".shadergraph", ".shadersubgraph", ".compute",
    ".hlsl", ".cginc", ".uss", ".uxml", ".wlt", ".rsp", ".json", ".xml",
    ".txt", ".md",
}

MODEL_EXTENSIONS = {".fbx", ".glb", ".gltf", ".obj", ".blend", ".dae"}
SIBLING_TEXTURE_MAT_EXTS = {
    ".png", ".jpg", ".jpeg", ".tga", ".exr", ".hdr", ".psd", ".tif", ".tiff",
    ".bmp", ".dds", ".mat", ".mtl", ".bin",
}

# Extensions eligible to be moved when unreachable (everything not in PROTECTED_EXTENSIONS)
MOVABLE_CATEGORIES = {
    "Prefabs": {".prefab"},
    "3D Models": {".fbx", ".glb", ".gltf", ".obj", ".blend", ".dae", ".mtl", ".bin", ".3ds", ".max"},
    "Materials": {".mat", ".physicmaterial", ".physicsmaterial2d"},
    "Textures": {".png", ".jpg", ".jpeg", ".tga", ".exr", ".hdr", ".psd", ".tif", ".tiff", ".bmp", ".gif", ".webp", ".dds", ".cubemap", ".rendertexture"},
    "Audio": {".wav", ".mp3", ".ogg", ".aiff", ".aif", ".flac"},
    "Animations & Controllers": {".anim", ".controller", ".overridecontroller", ".mask", ".playable"},
    "Scenes": {".unity"},
    "Unity Assets & Terrain": {".asset", ".terrainlayer", ".lighting", ".flare", ".guiskin", ".fontsettings", ".mixer", ".vfx", ".preset", ".spriteatlas", ".spriteatlasv2"},
    "Fonts & Other Media": {".ttf", ".otf", ".ttc", ".mp4", ".mov", ".webm", ".pdf", ".unitypackage"},
}


def rel_posix(path: Path) -> str:
    return path.relative_to(PROJECT_ROOT).as_posix()


def is_protected_asset(rel: str) -> bool:
    if rel in ACTIVE_SCENES:
        return True
    for sf in ACTIVE_SCENE_FOLDERS:
        if rel == sf or rel.startswith(sf + "/"):
            return True
    for pref in PROTECTED_PREFIXES:
        if rel.startswith(pref):
            return True
    parts = rel.split("/")
    # Any directory segment named Resources anywhere under Assets/
    for seg in parts[1:-1]:
        if seg.lower() == "resources":
            return True
    ext = Path(rel).suffix.lower()
    if ext in PROTECTED_EXTENSIONS:
        return True
    return False


def categorize_ext(ext: str) -> str:
    ext_l = ext.lower()
    for cat, exts in MOVABLE_CATEGORIES.items():
        if ext_l in exts:
            return cat
    return f"Other ({ext_l or 'no-ext'})"


def extract_guids_from_file(path: Path, valid_guids: set[str]) -> set[str]:
    try:
        data = path.read_bytes()
    except OSError:
        return set()
    found = set()
    for m in GUID_ANY_RE.finditer(data):
        g = m.group(0).decode("ascii")
        if g in valid_guids:
            found.add(g)
    return found


def build_asset_index():
    """
    Walk Assets/ and collect:
    - all_files: set of rel_posix for non-.meta files
    - all_metas: set of rel_posix for .meta files
    - guid_to_rel: dict[guid, rel_posix] (can be file or folder)
    - rel_to_guid: dict[rel_posix, guid]
    - folder_metas: set of rel_posix of folders that have .meta
    """
    all_files: set[str] = set()
    all_dirs: set[str] = set()
    guid_to_rel: dict[str, str] = {}
    rel_to_guid: dict[str, str] = {}

    for dirpath, dirnames, filenames in os.walk(ASSETS_DIR):
        dp = Path(dirpath)
        if dp != ASSETS_DIR:
            all_dirs.add(rel_posix(dp))
        for fn in filenames:
            p = dp / fn
            rp = rel_posix(p)
            if fn.endswith(".meta"):
                target_rp = rp[:-5]
                try:
                    data = p.read_bytes()
                except OSError:
                    continue
                m = GUID_LINE_RE.search(data)
                if m:
                    g = m.group(1).decode("ascii")
                    guid_to_rel[g] = target_rp
                    rel_to_guid[target_rp] = g
            else:
                all_files.add(rp)

    return all_files, all_dirs, guid_to_rel, rel_to_guid


def run_bfs(
    all_files: set[str],
    all_dirs: set[str],
    guid_to_rel: dict[str, str],
    rel_to_guid: dict[str, str],
    protect_model_siblings: bool = True,
):
    valid_guids = set(guid_to_rel.keys())
    reachable_files: set[str] = set()
    reachable_dirs: set[str] = set()
    scanned_files: set[str] = set()
    queue: deque[str] = deque()

    def enqueue_rel(rp: str):
        if rp in all_files:
            if rp not in reachable_files:
                reachable_files.add(rp)
                queue.append(rp)
        elif rp in all_dirs:
            if rp not in reachable_dirs:
                reachable_dirs.add(rp)
                # Also scan folder's .meta just in case
                meta_p = PROJECT_ROOT / (rp + ".meta")
                if meta_p.is_file():
                    for g in extract_guids_from_file(meta_p, valid_guids):
                        target = guid_to_rel[g]
                        if target != rp:
                            enqueue_rel(target)

    # 1. Seed initial protected roots in Assets/
    protected_root_count = 0
    for rp in sorted(all_files):
        if is_protected_asset(rp):
            protected_root_count += 1
            enqueue_rel(rp)

    # 2. Seed all ProjectSettings/*.asset GUID references
    ps_refs = 0
    if PROJECT_SETTINGS_DIR.is_dir():
        for p in sorted(PROJECT_SETTINGS_DIR.glob("*.asset")):
            for g in extract_guids_from_file(p, valid_guids):
                ps_refs += 1
                enqueue_rel(guid_to_rel[g])

    # Pre-index directory -> files for fast model sibling lookup
    dir_to_files: dict[str, list[str]] = defaultdict(list)
    for rp in all_files:
        parent = rp.rsplit("/", 1)[0] if "/" in rp else ""
        dir_to_files[parent].append(rp)

    model_sibling_additions: list[str] = []

    def drain_queue():
        while queue:
            rp = queue.popleft()
            if rp in scanned_files:
                continue
            scanned_files.add(rp)

            full_p = PROJECT_ROOT / rp
            meta_p = PROJECT_ROOT / (rp + ".meta")
            own_guid = rel_to_guid.get(rp)

            # Always scan .meta
            if meta_p.is_file():
                for g in extract_guids_from_file(meta_p, valid_guids):
                    if g != own_guid:
                        enqueue_rel(guid_to_rel[g])

            # Scan the asset itself
            if full_p.is_file():
                for g in extract_guids_from_file(full_p, valid_guids):
                    if g != own_guid:
                        enqueue_rel(guid_to_rel[g])

            # If reachable 3D model, check sibling textures/materials if enabled
            if protect_model_siblings and Path(rp).suffix.lower() in MODEL_EXTENSIONS:
                parent = rp.rsplit("/", 1)[0] if "/" in rp else ""
                candidate_dirs = [
                    parent,
                    f"{parent}/Textures",
                    f"{parent}/textures",
                    f"{parent}/Materials",
                    f"{parent}/materials",
                    f"{parent}/Texture",
                    f"{parent}/texture",
                ]
                for cdir in candidate_dirs:
                    for sib in dir_to_files.get(cdir, ()):
                        if sib not in reachable_files and Path(sib).suffix.lower() in SIBLING_TEXTURE_MAT_EXTS:
                            model_sibling_additions.append(sib)
                            enqueue_rel(sib)

    drain_queue()

    # Fixed-point self-verification invariant:
    # Check that NO kept file or kept .meta or ProjectSettings/*.asset contains
    # the GUID of any file scheduled to be moved.
    unreachable_files = all_files - reachable_files
    moved_guids = {rel_to_guid[rp] for rp in unreachable_files if rp in rel_to_guid}
    fix_rounds = 0
    while True:
        newly_found = set()
        for rp in list(reachable_files):
            for check_p in (PROJECT_ROOT / rp, PROJECT_ROOT / (rp + ".meta")):
                if check_p.is_file():
                    for g in extract_guids_from_file(check_p, moved_guids):
                        newly_found.add(guid_to_rel[g])
        if not newly_found:
            break
        fix_rounds += 1
        for rp in newly_found:
            enqueue_rel(rp)
        drain_queue()
        unreachable_files = all_files - reachable_files
        moved_guids = {rel_to_guid[rp] for rp in unreachable_files if rp in rel_to_guid}

    return (
        reachable_files,
        unreachable_files,
        reachable_dirs,
        protected_root_count,
        ps_refs,
        model_sibling_additions,
        fix_rounds,
    )


def calc_size_bytes(rel_paths: set[str], include_meta: bool = True) -> int:
    total = 0
    for rp in rel_paths:
        p = PROJECT_ROOT / rp
        if p.is_file():
            total += p.stat().st_size
        if include_meta:
            mp = PROJECT_ROOT / (rp + ".meta")
            if mp.is_file():
                total += mp.stat().st_size
    return total


def move_file_preserving_rel(src: Path, dst: Path):
    dst.parent.mkdir(parents=True, exist_ok=True)
    shutil.move(str(src), str(dst))


def cleanup_empty_dirs(protected_dirs: set[str]) -> int:
    """
    Bottom-up walk of Assets/. Any directory that contains no remaining files or
    subdirectories is removed, and its matching .meta file is moved to _UnusedBackup/.
    """
    removed_dirs = 0
    # Bottom-up walk
    for dirpath, dirnames, filenames in os.walk(ASSETS_DIR, topdown=False):
        dp = Path(dirpath)
        if dp == ASSETS_DIR:
            continue
        rp = rel_posix(dp)
        # Check actual contents on disk right now
        entries = list(dp.iterdir())
        if len(entries) == 0:
            # Wait: what if a kept file references this folder's GUID?
            # If it's in protected_dirs, keep it to preserve 0 broken GUIDs!
            if rp in protected_dirs:
                continue
            dp.rmdir()
            removed_dirs += 1
            meta_p = Path(str(dp) + ".meta")
            if meta_p.is_file():
                dst_meta = BACKUP_ROOT / (rp + ".meta")
                move_file_preserving_rel(meta_p, dst_meta)
    return removed_dirs


def verify_post_move() -> dict:
    """
    Independent post-move verification:
    1. Collect all GUIDs in _UnusedBackup/Assets/**/*.meta
    2. Scan all remaining files & .meta in Assets/ and ProjectSettings/*.asset
    3. Verify 0 intersection
    4. Verify 0 missing .meta and 0 orphaned .meta in Assets/
    """
    moved_guids: dict[str, str] = {}
    backup_assets = BACKUP_ROOT / "Assets"
    if backup_assets.is_dir():
        for dirpath, _, filenames in os.walk(backup_assets):
            for fn in filenames:
                if fn.endswith(".meta"):
                    p = Path(dirpath) / fn
                    m = GUID_LINE_RE.search(p.read_bytes())
                    if m:
                        moved_guids[m.group(1).decode("ascii")] = p.relative_to(BACKUP_ROOT).as_posix()

    moved_guid_set = set(moved_guids.keys())
    broken_refs = []

    # Scan Assets/**
    for dirpath, _, filenames in os.walk(ASSETS_DIR):
        for fn in filenames:
            p = Path(dirpath) / fn
            hits = extract_guids_from_file(p, moved_guid_set)
            for g in hits:
                broken_refs.append((rel_posix(p), g, moved_guids[g]))

    # Scan ProjectSettings/*.asset
    if PROJECT_SETTINGS_DIR.is_dir():
        for p in PROJECT_SETTINGS_DIR.glob("*.asset"):
            hits = extract_guids_from_file(p, moved_guid_set)
            for g in hits:
                broken_refs.append((rel_posix(p), g, moved_guids[g]))

    # Meta hygiene check in Assets/
    missing_meta = []
    orphaned_meta = []
    for dirpath, dirnames, filenames in os.walk(ASSETS_DIR):
        dp = Path(dirpath)
        for dn in dirnames:
            d = dp / dn
            if not Path(str(d) + ".meta").is_file():
                missing_meta.append(rel_posix(d))
        for fn in filenames:
            p = dp / fn
            if fn.endswith(".meta"):
                target = Path(str(p)[:-5])
                if not target.exists():
                    orphaned_meta.append(rel_posix(p))
            else:
                if not Path(str(p) + ".meta").is_file():
                    missing_meta.append(rel_posix(p))

    return {
        "moved_guid_count": len(moved_guid_set),
        "broken_refs": broken_refs,
        "missing_meta": missing_meta,
        "orphaned_meta": orphaned_meta,
    }


def generate_report(
    moved_files: list[tuple[str, int]],
    total_before_bytes: int,
    total_after_bytes: int,
    moved_bytes_with_meta: int,
    removed_empty_dirs: int,
    verify_res: dict,
):
    cat_counts: Counter = Counter()
    cat_bytes: Counter = Counter()
    for rp, sz in moved_files:
        cat = categorize_ext(Path(rp).suffix)
        cat_counts[cat] += 1
        cat_bytes[cat] += sz

    sorted_cats = sorted(cat_bytes.items(), key=lambda x: -x[1])
    top50 = sorted(moved_files, key=lambda x: -x[1])[:50]

    lines = [
        "# Unused Assets Cleanup Report (BFS Tree-Shaking)",
        "",
        "## Summary",
        "",
        "| Metric | Value |",
        "| :--- | ---: |",
        f"| `Assets/` Size Before | {total_before_bytes / (1024*1024):.2f} MB |",
        f"| `Assets/` Size After | {total_after_bytes / (1024*1024):.2f} MB |",
        f"| Total Moved to `_UnusedBackup/Assets/` (incl. `.meta`) | {moved_bytes_with_meta / (1024*1024):.2f} MB |",
        f"| Unreachable Asset Files Moved | {len(moved_files):,} |",
        f"| Empty Directories Cleaned (with `.meta` backed up) | {removed_empty_dirs:,} |",
        f"| Broken GUID References Remaining | {len(verify_res['broken_refs'])} |",
        f"| Missing `.meta` Files in `Assets/` | {len(verify_res['missing_meta'])} |",
        f"| Orphaned `.meta` Files in `Assets/` | {len(verify_res['orphaned_meta'])} |",
        "",
        "## Active Roots Protected",
        "- Build scenes in `ProjectSettings/EditorBuildSettings.asset`: `Trieu_Login_V2.unity`, `Trieu_Lobby_V3.unity`, `Map_bio_1_V4.unity`, `Map_Forest.unity`",
        "- All `ProjectSettings/*.asset` references",
        "- All `**/Resources/**` folders, `Assets/Settings/**`, `Assets/HDRPDefaultResources/**`, `Assets/Photon/**`, `Assets/Firebase/**`, `Assets/Plugins/**`, `Assets/Fonts/**`, `Assets/StreamingAssets/**`, `Assets/Script/**`, `Assets/Scripts/**`, `Assets/Editor/**`",
        "- All scripts, shaders, assemblies, configs (`.cs`, `.shader`, `.shadergraph`, `.dll`, `.asmdef`, `.json`, `.xml`, etc.) and sibling textures/materials of live 3D models",
        "",
        "## Breakdown by Asset Category",
        "",
        "| Category | Files Moved | Size (MB) |",
        "| :--- | ---: | ---: |",
    ]
    for cat, b in sorted_cats:
        lines.append(f"| {cat} | {cat_counts[cat]:,} | {b / (1024*1024):.2f} |")

    lines.extend([
        "",
        "## Top 50 Largest Moved Assets",
        "",
        "| # | Size (MB) | Relative Path |",
        "| ---: | ---: | :--- |",
    ])
    for idx, (rp, sz) in enumerate(top50, 1):
        lines.append(f"| {idx} | {sz / (1024*1024):.2f} | `{rp}` |")

    lines.append("")
    REPORT_PATH.parent.mkdir(parents=True, exist_ok=True)
    REPORT_PATH.write_text("\n".join(lines), encoding="utf-8")


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--dry-run", action="store_true", help="Analyze only, do not move files.")
    parser.add_argument("--no-model-siblings", action="store_true", help="Disable sibling texture/material protection for live 3D models.")
    args = parser.parse_args()

    t0 = time.time()
    print(f"[tree-shaker] Indexing Assets/ under {PROJECT_ROOT} ...")
    all_files, all_dirs, guid_to_rel, rel_to_guid = build_asset_index()
    print(f"[tree-shaker] Indexed {len(all_files):,} files, {len(all_dirs):,} dirs, {len(guid_to_rel):,} GUIDs in {time.time()-t0:.2f}s")

    total_before_bytes = sum(
        p.stat().st_size for p in ASSETS_DIR.rglob("*") if p.is_file()
    )

    t1 = time.time()
    (
        reachable_files,
        unreachable_files,
        reachable_dirs,
        protected_root_count,
        ps_refs,
        model_sibling_additions,
        fix_rounds,
    ) = run_bfs(
        all_files,
        all_dirs,
        guid_to_rel,
        rel_to_guid,
        protect_model_siblings=not args.no_model_siblings,
    )
    print(
        f"[tree-shaker] BFS completed in {time.time()-t1:.2f}s | "
        f"protected_roots={protected_root_count:,}, ps_refs={ps_refs:,}, "
        f"model_siblings_protected={len(model_sibling_additions):,}, fix_rounds={fix_rounds}"
    )

    kept_bytes = calc_size_bytes(reachable_files, include_meta=True)
    move_bytes = calc_size_bytes(unreachable_files, include_meta=True)
    print(f"[tree-shaker] Assets/ BEFORE: {total_before_bytes / (1024*1024):.2f} MB")
    print(f"[tree-shaker] REACHABLE: {len(reachable_files):,} files ({kept_bytes / (1024*1024):.2f} MB incl. meta)")
    print(f"[tree-shaker] UNREACHABLE: {len(unreachable_files):,} files ({move_bytes / (1024*1024):.2f} MB incl. meta)")

    # Print breakdown by category
    cat_counts: Counter = Counter()
    cat_bytes: Counter = Counter()
    ext_counts: Counter = Counter()
    ext_bytes: Counter = Counter()
    moved_info: list[tuple[str, int]] = []
    for rp in unreachable_files:
        sz = (PROJECT_ROOT / rp).stat().st_size
        moved_info.append((rp, sz))
        ext = Path(rp).suffix.lower()
        cat = categorize_ext(ext)
        cat_counts[cat] += 1
        cat_bytes[cat] += sz
        ext_counts[ext] += 1
        ext_bytes[ext] += sz

    print("\n--- Unreachable Breakdown by Category ---")
    for cat, b in sorted(cat_bytes.items(), key=lambda x: -x[1]):
        print(f"  {cat:28s}: {cat_counts[cat]:5d} files | {b / (1024*1024):8.2f} MB")

    print("\n--- Top 20 Unreachable Extensions ---")
    for ext, b in sorted(ext_bytes.items(), key=lambda x: -x[1])[:20]:
        print(f"  {ext or '(none)':20s}: {ext_counts[ext]:5d} files | {b / (1024*1024):8.2f} MB")

    print("\n--- Top 20 Largest Unreachable Files ---")
    for rp, sz in sorted(moved_info, key=lambda x: -x[1])[:20]:
        print(f"  {sz / (1024*1024):8.2f} MB  {rp}")

    if model_sibling_additions:
        sib_bytes = sum((PROJECT_ROOT / rp).stat().st_size for rp in model_sibling_additions)
        print(f"\n[info] Model sibling textures/mats protected: {len(model_sibling_additions):,} files ({sib_bytes/(1024*1024):.2f} MB)")

    if args.dry_run:
        print("\n[dry-run] No files moved.")
        return

    # Execute move
    print("\n[tree-shaker] Moving unreachable assets + .meta to _UnusedBackup/Assets/ ...")
    moved_bytes_with_meta = 0
    for rp in sorted(unreachable_files):
        src = PROJECT_ROOT / rp
        dst = BACKUP_ROOT / rp
        if src.is_file():
            moved_bytes_with_meta += src.stat().st_size
            move_file_preserving_rel(src, dst)
        src_meta = PROJECT_ROOT / (rp + ".meta")
        dst_meta = BACKUP_ROOT / (rp + ".meta")
        if src_meta.is_file():
            moved_bytes_with_meta += src_meta.stat().st_size
            move_file_preserving_rel(src_meta, dst_meta)

    removed_empty_dirs = cleanup_empty_dirs(reachable_dirs)
    print(f"[tree-shaker] Cleaned {removed_empty_dirs:,} empty directories (+ moved their .meta).")

    total_after_bytes = sum(
        p.stat().st_size for p in ASSETS_DIR.rglob("*") if p.is_file()
    )
    print(f"[tree-shaker] Assets/ AFTER: {total_after_bytes / (1024*1024):.2f} MB")

    print("[tree-shaker] Running independent post-move verification ...")
    verify_res = verify_post_move()
    print(
        f"[verify] moved_guids={verify_res['moved_guid_count']:,} | "
        f"broken_refs={len(verify_res['broken_refs'])} | "
        f"missing_meta={len(verify_res['missing_meta'])} | "
        f"orphaned_meta={len(verify_res['orphaned_meta'])}"
    )
    if verify_res["broken_refs"]:
        print("[ERROR] Broken refs detected (showing up to 20):")
        for src_rp, g, dst_rp in verify_res["broken_refs"][:20]:
            print(f"  {src_rp} -> {g} ({dst_rp})")
        sys.exit(2)
    if verify_res["missing_meta"]:
        print("[WARN] Missing .meta (showing up to 20):")
        for p in verify_res["missing_meta"][:20]:
            print(f"  {p}")
    if verify_res["orphaned_meta"]:
        print("[WARN] Orphaned .meta (showing up to 20):")
        for p in verify_res["orphaned_meta"][:20]:
            print(f"  {p}")

    generate_report(
        moved_info,
        total_before_bytes,
        total_after_bytes,
        moved_bytes_with_meta,
        removed_empty_dirs,
        verify_res,
    )
    print(f"[tree-shaker] Report written to {REPORT_PATH}")


if __name__ == "__main__":
    main()
