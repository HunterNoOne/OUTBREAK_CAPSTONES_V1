using System;
using System.Collections.Generic;
using UnityEngine;
using Outbreak.UI;

namespace Outbreak.Inventory.ItemBehaviors
{
    /// <summary>
    /// Điều phối và định tuyến hành vi vật phẩm (Modular Item Behaviors).
    /// Giúp tách biệt logic từng item khỏi InventoryManager (tuân thủ SRP/OCP).
    /// Đảm bảo khi dùng thành công (Execute == true), Toast Notification luôn được kích hoạt.
    /// </summary>
    public static class ItemBehaviorDispatcher
    {
        private static readonly Dictionary<string, IItemBehavior> _registry =
            new Dictionary<string, IItemBehavior>(StringComparer.OrdinalIgnoreCase);

        static ItemBehaviorDispatcher()
        {
            Register(new AdrenalineBehavior());
            Register(new SterileGlovesBehavior());
            Register(new MedkitBehavior());
            Register(new VaccineBehavior("item_vaccine"));
            Register(new VaccineFeverBehavior());
            Register(new VaccineUltraBehavior());
            Register(new WalkingStickBehavior());
            Register(new ParacetamolBehavior());
            Register(new SedativeBehavior());
            Register(new StrongHealBehavior());
            Register(new VitaminCBehavior("Status_ImmunityBoost"));
            Register(new VitaminCBehavior("item_vitamin_c"));
            Register(new RadarBehavior());
            Register(new ElectricPistolBehavior());
            Register(new Mg4FormulaFragmentBehavior(1, Outbreak.Game.Mg4FormulaItems.Frag1));
            Register(new Mg4FormulaFragmentBehavior(2, Outbreak.Game.Mg4FormulaItems.Frag2));
            Register(new Mg4FormulaFragmentBehavior(3, Outbreak.Game.Mg4FormulaItems.Frag3));
            Register(new Mg4FormulaDocumentBehavior());
            Register(new EvacQuizTabletBehavior());
        }

        public static void Register(IItemBehavior behavior)
        {
            if (behavior == null || string.IsNullOrEmpty(behavior.ItemId)) return;
            _registry[behavior.ItemId] = behavior;
        }

        /// <summary>
        /// Thử thực thi hành vi tương ứng với ItemId.
        /// </summary>
        /// <param name="itemId">Mã vật phẩm (ví dụ: 'item_adrenaline', 'item_gloves')</param>
        /// <param name="user">GameObject người chơi</param>
        /// <param name="itemData">Dữ liệu ScriptableObject của vật phẩm</param>
        /// <param name="shouldConsume">Đầu ra: Có tiêu hao vật phẩm trong túi đồ không</param>
        /// <returns>True nếu hành vi tồn tại và thực thi thành công</returns>
        public static bool TryExecute(string itemId, GameObject user, ItemData itemData, out bool shouldConsume)
        {
            shouldConsume = true;
            if (string.IsNullOrEmpty(itemId)) return false;

            if (_registry.TryGetValue(itemId, out var behavior))
            {
                // Gậy gỗ, Radar, Súng điện, Tài liệu công thức MG4 và Quiz Tablet là công cụ dùng nhiều lần, không tiêu hao khi kích hoạt
                if (behavior is WalkingStickBehavior
                    || behavior is RadarBehavior
                    || behavior is ElectricPistolBehavior
                    || behavior is Mg4FormulaFragmentBehavior
                    || behavior is Mg4FormulaDocumentBehavior
                    || behavior is EvacQuizTabletBehavior)
                {
                    shouldConsume = false;
                }

                bool success = behavior.Execute(user, itemData);
                if (success)
                {
                    Debug.Log($"<color=#00FFA3>[ItemBehaviorDispatcher]</color> Đã thực thi thành công item: {itemId} cho {user?.name}");
                }
                return success;
            }

            return false;
        }

        public static bool HasBehavior(string itemId)
        {
            return !string.IsNullOrEmpty(itemId) && _registry.ContainsKey(itemId);
        }
    }
}
