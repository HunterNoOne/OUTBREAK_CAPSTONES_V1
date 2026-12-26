using UnityEngine;
using Outbreak.Tutorial;
using OUTBREAK.Core;
using OUTBREAK.Game;

namespace Outbreak.Inventory.ItemBehaviors
{
    /// <summary>
    /// Non-consumable Handbook item behavior for Survivor and DCA (SRP / Adapter pattern).
    /// Opens the local player's role-specific 4-tab Field Guide UI.
    /// </summary>
    public sealed class RoleHandbookBehavior : IItemBehavior
    {
        public const string DefaultItemId = "item_role_handbook";

        public string ItemId => DefaultItemId;

        public bool Execute(GameObject user, ItemData itemData)
        {
            if (RoleGuideController.Instance == null)
            {
                Debug.LogWarning("[RoleHandbookBehavior] RoleGuideController.Instance not found in scene.");
                return false;
            }

            PlayerRole role = ResolveRole(user);
            RoleGuideController.Instance.ToggleGuideForRole(role);
            return true;
        }

        private static PlayerRole ResolveRole(GameObject user)
        {
            if (user != null)
            {
                var roleState = user.GetComponentInParent<PlayerState>();
                if (roleState != null)
                    return roleState.CurrentRole;
            }
            return PlayerRole.Survivor;
        }
    }
}
