using UnityEngine;

namespace NEXUS.Gameplay.Combat
{
    /// <summary>Balance data for a reusable, animation-independent melee attack.</summary>
    [CreateAssetMenu(menuName = "NEXUS/Combat/Melee Attack", fileName = "MeleeAttack")]
    public sealed class MeleeAttackDefinition : ScriptableObject
    {
        [Header("Damage")]
        [SerializeField, Min(0f)] private float damage = 20f;
        [SerializeField, Min(0.01f)] private float radius = 1.15f;
        [SerializeField] private Vector3 localCenter = new Vector3(0f, 1f, 1f);
        [SerializeField] private LayerMask targetLayers = ~0;

        [Header("Timing")]
        [SerializeField, Min(0f)] private float windup = 0.2f;
        [SerializeField, Min(0.01f)] private float activeDuration = 0.16f;
        [SerializeField, Min(0f)] private float recovery = 0.45f;
        [SerializeField, Min(0f)] private float cooldown = 0.65f;

        public float Damage => damage;
        public float Radius => radius;
        public Vector3 LocalCenter => localCenter;
        public LayerMask TargetLayers => targetLayers;
        public float Windup => windup;
        public float ActiveDuration => activeDuration;
        public float Recovery => recovery;
        public float Cooldown => cooldown;

        private void OnValidate()
        {
            damage = Mathf.Max(0f, damage);
            radius = Mathf.Max(0.01f, radius);
            windup = Mathf.Max(0f, windup);
            activeDuration = Mathf.Max(0.01f, activeDuration);
            recovery = Mathf.Max(0f, recovery);
            cooldown = Mathf.Max(0f, cooldown);
        }
    }
}
