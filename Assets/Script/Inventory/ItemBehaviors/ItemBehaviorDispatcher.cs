using System;
using System.Collections.Generic;
using UnityEngine;

namespace Outbreak.Inventory.ItemBehaviors
{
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
            Register(new RoleHandbookBehavior());
        }

        public static void Register(IItemBehavior behavior)
        {
            if (behavior == null || string.IsNullOrEmpty(behavior.ItemId)) return;
            _registry[behavior.ItemId] = behavior;
        }

        public static bool TryExecute(string itemId, GameObject user, ItemData itemData, out bool shouldConsume)
        {
            shouldConsume = true;
            if (string.IsNullOrEmpty(itemId)) return false;

            if (_registry.TryGetValue(itemId, out var behavior))
            {
                if (behavior is WalkingStickBehavior
                    || behavior is RadarBehavior
                    || behavior is ElectricPistolBehavior
                    || behavior is Mg4FormulaFragmentBehavior
                    || behavior is Mg4FormulaDocumentBehavior
                    || behavior is EvacQuizTabletBehavior
                    || behavior is RoleHandbookBehavior)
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
