using System;
using UnityEngine;

namespace LastRailV6.Combat
{
    [DisallowMultipleComponent]
    [AddComponentMenu("Last Rail/Expedition Inventory")]
    public sealed class ExpeditionInventory : MonoBehaviour
    {
        [SerializeField, Min(0)] private int capacity = 60;
        [SerializeField] private ExpeditionStack[] initialContents = Array.Empty<ExpeditionStack>();

        private ExpeditionInventoryState state;

        public ExpeditionInventoryState State
        {
            get
            {
                if (state != null) return state;

                state = new ExpeditionInventoryState(Mathf.Max(0, capacity));
                if (!state.TryRestore(new ExpeditionInventorySnapshot { items = initialContents ?? Array.Empty<ExpeditionStack>() }))
                    Debug.LogWarning("Inventario de expedición: contenido inicial inválido; se empieza vacío.", this);
                return state;
            }
        }
    }
}
