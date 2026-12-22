import bpy
import sys
import os
import json
import struct
import argparse

WORKSPACE = r"c:\Users\TRIEU\OneDrive\Desktop\Marterial Game\OUTBREAK_CAPSTONES_V1"

TARGETS = [
    {
        "path": "Assets/Prefab/Cleaning/Cloth Towel.glb",
        "target_tris": 3500,
        "max_tex": 1024,
        "min_mesh_tris_to_decimate": 500,
    },
    {
        "path": "Assets/Prefab/Invertory/Items/vintage_flashlight.glb",
        "target_tris": 5000,
        "max_tex": 1024,
        "min_mesh_tris_to_decimate": 500,
    },
    {
        "path": "Assets/Prefab/DCA/scifi_tablet.glb",
        "target_tris": 4500,
        "max_tex": 1024,
        "min_mesh_tris_to_decimate": 500,
    },
    {
        "path": "Assets/Laboratory/Survivor_DieuChe/display-terminal/source/Display Textured Blender.glb",
        "target_tris": 9000,
        "max_tex": 1024,
        "min_mesh_tris_to_decimate": 200,
    },
    {
        "path": "Assets/Prefabs/Weapon Locker/armory_slider.glb",
        "target_tris": 9000,
        "max_tex": 1024,
        "min_mesh_tris_to_decimate": 2000,
    },
    {
        "path": "Assets/Prefabs/MAP/Model/hospital_bed.glb",
        "target_tris": 12000,
        "max_tex": 1024,
        "min_mesh_tris_to_decimate": 500,
    },
]


def read_glb_json(filepath):
    with open(filepath, "rb") as f:
        header = f.read(12)
        magic, version, length = struct.unpack("<4sII", header)
        if magic != b"glTF":
            raise ValueError(f"Not a valid GLB file: {filepath}")
        chunk_len, chunk_type = struct.unpack("<II", f.read(8))
        if chunk_type != 0x4E4F534A:  # JSON
            raise ValueError(f"First chunk is not JSON in {filepath}")
        json_bytes = f.read(chunk_len)
    return json.loads(json_bytes.decode("utf-8"))


def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def count_mesh_tris(mesh):
    mesh.calc_loop_triangles()
    return len(mesh.loop_triangles)


def has_armature_or_rig(obj):
    if obj.find_armature() is not None:
        return True
    for mod in obj.modifiers:
        if mod.type == "ARMATURE":
            return True
    if obj.vertex_groups and len(obj.vertex_groups) > 0:
        if obj.parent and obj.parent.type == "ARMATURE":
            return True
    return False


def has_shape_keys(obj):
    return (
        obj.data is not None
        and getattr(obj.data, "shape_keys", None) is not None
        and len(obj.data.shape_keys.key_blocks) > 0
    )


def inspect_glb(rel_path):
    abs_path = os.path.join(WORKSPACE, rel_path)
    size_mb = os.path.getsize(abs_path) / (1024 * 1024)
    gltf_json = read_glb_json(abs_path)
    scene_name = None
    if gltf_json.get("scenes"):
        scene_name = gltf_json["scenes"][0].get("name")

    reset_scene()
    bpy.ops.import_scene.gltf(filepath=abs_path)

    meshes = []
    total_tris = 0
    total_verts = 0
    armatures = [o.name for o in bpy.data.objects if o.type == "ARMATURE"]
    actions = [a.name for a in bpy.data.actions]
    all_have_uvs = True

    for obj in bpy.data.objects:
        if obj.type == "MESH":
            tris = count_mesh_tris(obj.data)
            verts = len(obj.data.vertices)
            total_tris += tris
            total_verts += verts
            uvs = [uv.name for uv in obj.data.uv_layers]
            if len(uvs) == 0:
                all_have_uvs = False
            meshes.append({
                "name": obj.name,
                "tris": tris,
                "verts": verts,
                "uvs": uvs,
                "materials": [m.name if m else None for m in obj.data.materials],
                "rigged": has_armature_or_rig(obj),
                "shape_keys": has_shape_keys(obj),
            })

    images = []
    max_img_dim = 0
    for img in bpy.data.images:
        if img.name in ("Render Result", "Viewer Node"):
            continue
        w, h = img.size[0], img.size[1]
        max_img_dim = max(max_img_dim, w, h)
        images.append({
            "name": img.name,
            "size": [w, h],
            "file_format": img.file_format,
            "packed_kb": round(len(img.packed_file.data) / 1024, 1) if img.packed_file else 0,
        })

    return {
        "path": rel_path,
        "scene_name": scene_name,
        "size_mb": round(size_mb, 3),
        "total_tris": total_tris,
        "total_verts": total_verts,
        "mesh_count": len(meshes),
        "all_have_uvs": all_have_uvs,
        "max_img_dim": max_img_dim,
        "image_count": len(images),
        "armatures": armatures,
        "actions": actions,
        "meshes": meshes,
        "images": images,
    }


def downscale_images(max_tex):
    resized = []
    for img in bpy.data.images:
        if img.name in ("Render Result", "Viewer Node"):
            continue
        w, h = img.size[0], img.size[1]
        if w == 0 or h == 0:
            continue
        if w > max_tex or h > max_tex:
            scale = min(max_tex / float(w), max_tex / float(h))
            new_w = max(1, int(round(w * scale)))
            new_h = max(1, int(round(h * scale)))
            img.scale(new_w, new_h)
            img.pack()
            resized.append((img.name, f"{w}x{h}->{new_w}x{new_h}"))
    return resized


def decimate_scene_meshes(target_tris, min_mesh_tris):
    mesh_objs = [o for o in bpy.data.objects if o.type == "MESH"]
    total_tris = sum(count_mesh_tris(o.data) for o in mesh_objs)
    if total_tris <= target_tris:
        return {"decimated": False, "before_tris": total_tris, "after_tris": total_tris, "details": []}

    # Identify eligible (non-rigged, no shape keys, above min_mesh_tris) vs fixed meshes
    eligible = []
    fixed_tris = 0
    for o in mesh_objs:
        tris = count_mesh_tris(o.data)
        if has_armature_or_rig(o) or has_shape_keys(o) or tris < min_mesh_tris:
            fixed_tris += tris
        else:
            eligible.append((o, tris))

    eligible_tris = sum(t for _, t in eligible)
    if eligible_tris == 0:
        return {"decimated": False, "before_tris": total_tris, "after_tris": total_tris, "details": []}

    remaining_budget = max(int(target_tris * 0.25), target_tris - fixed_tris)
    ratio = min(1.0, max(0.001, remaining_budget / float(eligible_tris)))

    details = []
    bpy.ops.object.select_all(action="DESELECT")
    for o, orig_tris in eligible:
        bpy.context.view_layer.objects.active = o
        o.select_set(True)
        mod = o.modifiers.new(name="AutoDecimate", type="DECIMATE")
        mod.decimate_type = "COLLAPSE"
        mod.ratio = ratio
        mod.use_collapse_triangulate = True
        bpy.ops.object.modifier_apply(modifier=mod.name)
        new_tris = count_mesh_tris(o.data)
        details.append({"name": o.name, "before": orig_tris, "after": new_tris, "ratio": round(ratio, 5)})
        o.select_set(False)

    after_tris = sum(count_mesh_tris(o.data) for o in mesh_objs)
    return {"decimated": True, "before_tris": total_tris, "after_tris": after_tris, "ratio": round(ratio, 5), "details": details}


def process_target(cfg):
    rel_path = cfg["path"]
    abs_path = os.path.join(WORKSPACE, rel_path)
    tmp_path = abs_path + ".tmp.glb"

    before_size_mb = os.path.getsize(abs_path) / (1024 * 1024)
    gltf_json = read_glb_json(abs_path)
    original_scene_name = None
    if gltf_json.get("scenes"):
        original_scene_name = gltf_json["scenes"][0].get("name")

    reset_scene()
    bpy.ops.import_scene.gltf(filepath=abs_path)

    # Preserve original glTF scene name for UnityGLTF _mainAssetIdentifier stability
    if original_scene_name:
        bpy.context.scene.name = original_scene_name

    # Step 1: Decimate meshes if above target_tris
    dec_info = decimate_scene_meshes(cfg["target_tris"], cfg["min_mesh_tris_to_decimate"])

    # Step 2: Downscale embedded textures > max_tex
    resized_imgs = downscale_images(cfg["max_tex"])

    # Step 3: Export to temp .glb with JPEG compression (alpha images auto-stay PNG in glTF I/O)
    bpy.ops.export_scene.gltf(
        filepath=tmp_path,
        export_format="GLB",
        export_image_format="JPEG",
        export_jpeg_quality=85,
        export_image_quality=85,
        export_texcoords=True,
        export_normals=True,
        export_materials="EXPORT",
        export_apply=True,
        export_draco_mesh_compression_enable=False,
    )

    if not os.path.exists(tmp_path) or os.path.getsize(tmp_path) == 0:
        raise RuntimeError(f"Export failed or produced empty file: {tmp_path}")

    # Replace original in-place (preserves .glb.meta GUID 100%)
    os.replace(tmp_path, abs_path)
    after_size_mb = os.path.getsize(abs_path) / (1024 * 1024)

    result = {
        "path": rel_path,
        "scene_name": original_scene_name,
        "before_mb": round(before_size_mb, 3),
        "after_mb": round(after_size_mb, 3),
        "saved_mb": round(before_size_mb - after_size_mb, 3),
        "before_tris": dec_info["before_tris"],
        "after_tris": dec_info["after_tris"],
        "decimated": dec_info["decimated"],
        "resized_images": resized_imgs,
    }
    print("DECIMATE_RESULT:", json.dumps(result))
    return result


def main():
    argv = sys.argv
    if "--" in argv:
        argv = argv[argv.index("--") + 1:]
    else:
        argv = []

    parser = argparse.ArgumentParser()
    parser.add_argument("--mode", choices=["inspect", "decimate", "verify"], default="inspect")
    parser.add_argument("--only", type=str, default=None)
    args = parser.parse_args(argv)

    selected = [t for t in TARGETS if not args.only or args.only.lower() in t["path"].lower()]

    if args.mode == "inspect":
        for t in selected:
            info = inspect_glb(t["path"])
            print("INSPECT_RESULT:", json.dumps(info))
    elif args.mode == "decimate":
        for t in selected:
            process_target(t)
    elif args.mode == "verify":
        all_ok = True
        for t in selected:
            info = inspect_glb(t["path"])
            ok = (
                info["total_tris"] <= t["target_tris"] * 1.15  # allow small tolerance around target
                and info["all_have_uvs"]
                and info["max_img_dim"] <= t["max_tex"]
                and info["mesh_count"] > 0
            )
            if not ok:
                all_ok = False
            summary = {
                "path": info["path"],
                "ok": ok,
                "scene_name": info["scene_name"],
                "size_mb": info["size_mb"],
                "total_tris": info["total_tris"],
                "target_tris": t["target_tris"],
                "mesh_count": info["mesh_count"],
                "all_have_uvs": info["all_have_uvs"],
                "max_img_dim": info["max_img_dim"],
                "image_count": info["image_count"],
            }
            print("VERIFY_RESULT:", json.dumps(summary))
        if not all_ok:
            print("VERIFY_STATUS: SOME_FAILED")
            sys.exit(1)
        print("VERIFY_STATUS: ALL_PASSED")


if __name__ == "__main__":
    main()
