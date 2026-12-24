using UnityEngine;

namespace GooGlory
{
    /// <summary>
    /// Marks a collider as "can be hit" and routes hits to the IDamageable on this object or a parent.
    /// Put one on every collider that should take damage (the player's CharacterController, an enemy body, ...).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public class Hurtbox : MonoBehaviour
    {
        public IDamageable Owner => GetComponentInParent<IDamageable>();

        public GameObject OwnerObject => (Owner as Component) != null ? ((Component)Owner).gameObject : null;
    }
}
