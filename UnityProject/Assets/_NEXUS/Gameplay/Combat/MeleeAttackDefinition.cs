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
        [Tooltip("Set this to the dedicated layers containing damageable hitboxes. Zero disables hit detection.")]
        [SerializeField] private LayerMask targetLayers = 0;
        [SerializeField] private QueryTriggerInteraction triggerInteraction = QueryTriggerInteraction.Collide;

        [Header("Timing")]
        [SerializeField, Min(0f)] private float windup = 0.2f;
        [SerializeField, Min(0.01f)] private float activeDuration = 0.16f;
        [SerializeField, Min(0f)] private float recovery = 0.45f;
        [Tooltip("Minimum time between attack starts. The effective value is never shorter than the full attack sequence.")]
        [SerializeField, Min(0f)] private float cooldown = 0.81f;

        public float Damage => damage;
        public float Radius => radius;
        public Vector3 LocalCenter => localCenter;
        public LayerMask TargetLayers => targetLayers;
        public QueryTriggerInteraction TriggerInteraction => triggerInteraction;
        public float Windup => windup;
        public float ActiveDuration => activeDuration;
        public float Recovery => recovery;
        public float Cooldown => Mathf.Max(cooldown, windup + activeDuration + recovery);

        private void OnValidate()
        {
            damage = Mathf.Max(0f, damage);
            radius = Mathf.Max(0.01f, radius);
            windup = Mathf.Max(0f, windup);
            activeDuration = Mathf.Max(0.01f, activeDuration);
            recovery = Mathf.Max(0f, recovery);
            cooldown = Mathf.Max(cooldown, windup + activeDuration + recovery);
        }
    }
}