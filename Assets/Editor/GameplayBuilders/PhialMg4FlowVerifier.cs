#if UNITY_EDITOR
using Outbreak.Game;
using Outbreak.Inventory;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Static checks for MG4 phial flow (3 lọ rỗng → đong → Vaccine gần hoàn thiện → picpod → nhiệt → Vaccine hoàn thiện).
/// Menu: Outbreak/NV8/Verify Phial MG4 flow assets
/// </summary>
public static class PhialMg4FlowVerifier
{
    [MenuItem("Outbreak/Power & Acts/Verify Phial MG4 Flow", priority = 53)]
    public static void Verify()
    {
        int fail = 0;
        fail += Check("Phials FBX", AssetDatabase.LoadAssetAtPath<GameObject>(PhialMg4AssetsBuilder.PhialsFbx) != null);
        fail += Check("PCR plate OBJ",
            AssetDatabase.LoadAssetAtPath<Object>("Assets/Laboratory/PcrPlate/cgt_pcr_plate_nakedsingularity.obj") != null);
        fail += Check("Phial Glass mat",
            AssetDatabase.LoadAssetAtPath<Material>("Assets/Laboratory/Materials/Phial Glass.mat") != null
            || PhialMg4AssetsBuilder.EnsurePhialMaterial() != null);

        if (AssetDatabase.LoadAssetAtPath<GameObject>(PhialMg4AssetsBuilder.PrefabPath) == null
            || AssetDatabase.LoadAssetAtPath<ItemData>(PhialMg4AssetsBuilder.EmptyItemDataPath) == null)
            PhialMg4AssetsBuilder.BuildAll();

        fail += Check("PreparedSampleVial prefab",
            AssetDatabase.LoadAssetAtPath<GameObject>(PhialMg4AssetsBuilder.PrefabPath) != null);
        fail += Check("EmptyPhialPickup prefab",
            AssetDatabase.LoadAssetAtPath<GameObject>(PhialMg4AssetsBuilder.EmptyPrefabPath) != null);

        ItemData nearStable = AssetDatabase.LoadAssetAtPath<ItemData>(PhialMg4AssetsBuilder.ItemDataPath);
        fail += Check("item_mg4_prepared_vial exists", nearStable != null);
        if (nearStable != null)
        {
            fail += Check("itemName = Vaccine gần hoàn thiện",
                nearStable.itemName == Mg4EmptyPhialItems.NearStableDisplayName);
            fail += Check("itemId kept", nearStable.itemId == ChemicalMixingStation.PreparedVialItemId);
        }

        ItemData empty = AssetDatabase.LoadAssetAtPath<ItemData>(PhialMg4AssetsBuilder.EmptyItemDataPath);
        fail += Check("item_mg4_empty_phial exists", empty != null);
        if (empty != null)
        {
            fail += Check("empty itemId", empty.itemId == Mg4EmptyPhialItems.EmptyPhial);
            fail += Check("empty maxStack >= 3", empty.maxStack >= Mg4EmptyPhialItems.RequiredCount);
            fail += Check("empty dropPrefab", empty.dropPrefab != null);
        }

        ChemicalMixingStation station = Object.FindFirstObjectByType<ChemicalMixingStation>();
        if (station != null)
        {
            SerializedObject so = new SerializedObject(station);
            fail += Check("scene measuringVialC bound", so.FindProperty("measuringVialA").objectReferenceValue != null
                && so.FindProperty("measuringVialC").objectReferenceValue != null);
            fail += Check("scene world empty phials bound",
                so.FindProperty("worldEmptyPhialA") != null
                && so.FindProperty("worldEmptyPhialA").objectReferenceValue != null
                && so.FindProperty("worldEmptyPhialC").objectReferenceValue != null);
            fail += Check("scene insertedVialVisual bound", so.FindProperty("insertedVialVisual").objectReferenceValue != null);
            GameTaskObject task = station.GetComponent<GameTaskObject>();
            fail += Check("task displayName", task != null && task.displayName == "Pha Chế " + Mg4EmptyPhialItems.FinalDisplayName);
        }
        else
        {
            Debug.LogWarning("[NV8] No ChemicalMixingStation in open scenes — run Rebuild vaccine lab first.");
        }

        string msg = fail == 0
            ? "Phial MG4 flow assets OK.\nPlay: nhặt 3 lọ rỗng → lắp bàn → đong → " + Mg4EmptyPhialItems.NearStableDisplayName + " → gắn picpod2 → nhiệt 50 → " + Mg4EmptyPhialItems.FinalDisplayName + "."
            : $"Phial MG4 verify finished with {fail} issue(s). See Console.";
        Debug.Log(fail == 0 ? "[NV8] " + msg : "[NV8] VERIFY FAIL — " + msg);
        EditorUtility.DisplayDialog("NV8 Phial MG4 verify", msg, "OK");
    }

    private static int Check(string label, bool ok)
    {
        if (ok)
        {
            Debug.Log("[NV8] PASS " + label);
            return 0;
        }

        Debug.LogError("[NV8] FAIL " + label);
        return 1;
    }
}
#endif
