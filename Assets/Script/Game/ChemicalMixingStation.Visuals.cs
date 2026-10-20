using System;
using System.Collections.Generic;
using Fusion;
using Outbreak.Inventory;
using Outbreak.Interaction;
using OUTBREAK.Game;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Outbreak.Game
{
    /// <summary>
    /// MG4 — visual lọ trên bàn / ngoài map và hiệu ứng nổ.
    /// </summary>
    public partial class ChemicalMixingStation
    {
        private int _vialVisualKey = int.MinValue;

        public void SetThermalPod(Transform pod)
        {
            thermalPod = pod;
            CachePodColliders();
            _vialVisualKey = int.MinValue;
        }

        public void SetMeasuringVialVisuals(Transform vialA, Transform vialB, Transform vialC)
        {
            measuringVialA = vialA;
            measuringVialB = vialB;
            measuringVialC = vialC;
            _vialVisualKey = int.MinValue;
            RefreshWorldVialVisuals();
        }

        public void SetWorldEmptyPhialVisuals(Transform phialA, Transform phialB, Transform phialC)
        {
            worldEmptyPhialA = phialA;
            worldEmptyPhialB = phialB;
            worldEmptyPhialC = phialC;
            _vialVisualKey = int.MinValue;
            RefreshWorldVialVisuals();
        }

        public void SetInsertedVialVisual(Transform visual)
        {
            insertedVialVisual = visual;
            _vialVisualKey = int.MinValue;
            RefreshWorldVialVisuals();
        }

        public void RefreshWorldVialVisuals()
        {
            // Editor installer / pre-Spawned: không đọc [Networked] (Fusion sẽ throw).
            bool exported;
            bool showInserted;
            bool loaded;
            int worldMask;
            if (CanReadNetworkedState())
            {
                showInserted = SynthesisStage >= StageThermalControl;
                loaded = EmptyPhialsLoaded;
                worldMask = EmptyPhialsWorldMask;
                bool exportedByStage = PreparedVialExported || showInserted;
                // Túi đồ chỉ cần hỏi khi lọ C vẫn có thể đang nằm trên bàn.
                exported = exportedByStage || (loaded && LocalPlayerHasPreparedVial());
            }
            else
            {
                exported = false;
                showInserted = false;
                loaded = false;
                worldMask = 0b111;
            }

            int key = (exported ? 1 : 0)
                | (showInserted ? 2 : 0)
                | (loaded ? 4 : 0)
                | (worldMask << 3);
            if (key == _vialVisualKey) return;
            _vialVisualKey = key;

            // Trên bàn: chỉ hiện sau khi đã lắp 3 lọ rỗng; lọ C ẩn khi đã lấy ống gần ổn định.
            SetWorldEmptyActive(measuringVialA, loaded);
            SetWorldEmptyActive(measuringVialB, loaded);
            SetWorldEmptyActive(measuringVialC, loaded && !exported);

            SetWorldEmptyActive(worldEmptyPhialA, !loaded && (worldMask & 0b001) != 0);
            SetWorldEmptyActive(worldEmptyPhialB, !loaded && (worldMask & 0b010) != 0);
            SetWorldEmptyActive(worldEmptyPhialC, !loaded && (worldMask & 0b100) != 0);
            SetWorldEmptyActive(insertedVialVisual, showInserted);
        }

        private static void SetWorldEmptyActive(Transform t, bool active)
        {
            if (t != null && t.gameObject.activeSelf != active)
                t.gameObject.SetActive(active);
        }

        private Vector3 GetStationTop()
        {
            Transform table = transform.Find("Lab table");
            if (table == null) return transform.position + Vector3.up * 1.5f;
            Renderer[] renderers = table.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return transform.position + Vector3.up * 1.5f;
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_Explosion()
        {
            var burst = new GameObject("NV8_ChemicalBurst");
            burst.transform.position = GetStationTop() + Vector3.up * 0.2f;
            ParticleSystem ps = burst.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.duration = 0.7f;
            main.startLifetime = 0.8f;
            main.startSpeed = 2.5f;
            main.startSize = 0.22f;
            main.startColor = new Color(0.3f, 1f, 0.55f, 0.8f);
            main.loop = false;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 45) });
            ps.Play();
            Destroy(burst, 2f);
        }
    }
}
