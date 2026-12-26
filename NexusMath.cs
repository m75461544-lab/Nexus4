using UnityEngine;

namespace NEXUS.Core
{
    /// <summary>Numerical helpers shared by NEXUS modules.</summary>
    public static class NexusMath
    {
        public const float DefaultMinDeltaTime = 0.0001f;
        public const float DefaultMaxDeltaTime = 0.1f;

        public static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        public static float SafeDeltaTime(float deltaTime,
            float min = DefaultMinDeltaTime, float max = DefaultMaxDeltaTime)
        {
            if (!IsFinite(min) || min <= 0f) min = DefaultMinDeltaTime;
            if (!IsFinite(max) || max < min) max = Mathf.Max(min, DefaultMaxDeltaTime);
            if (!IsFinite(deltaTime) || deltaTime <= 0f) return min;
            return Mathf.Clamp(deltaTime, min, max);
        }

        public static Vector2 Sanitize(Vector2 value)
        {
            return new Vector2(IsFinite(value.x) ? value.x : 0f,
                               IsFinite(value.y) ? value.y : 0f);
        }

        public static Vector3 Sanitize(Vector3 value)
        {
            return new Vector3(IsFinite(value.x) ? value.x : 0f,
                               IsFinite(value.y) ? value.y : 0f,
                               IsFinite(value.z) ? value.z : 0f);
        }

        public static float ExpDampFactor(float sharpness, float deltaTime)
        {
            if (!IsFinite(sharpness) || sharpness <= 0f) return 0f;
            float dt = SafeDeltaTime(deltaTime);
            return 1f - Mathf.Exp(-sharpness * dt);
        }

        public static float ExpDamp(float current, float target, float sharpness, float deltaTime)
        {
            if (!IsFinite(current)) current = 0f;
            if (!IsFinite(target)) target = current;
            return Mathf.LerpUnclamped(current, target, ExpDampFactor(sharpness, deltaTime));
        }

        public static Vector2 ExpDamp(Vector2 current, Vector2 target, float sharpness, float deltaTime)
        {
            current = Sanitize(current);
            target = Sanitize(target);
            return Vector2.LerpUnclamped(current, target, ExpDampFactor(sharpness, deltaTime));
        }

        public static Vector3 ExpDamp(Vector3 current, Vector3 target, float sharpness, float deltaTime)
        {
            current = Sanitize(current);
            target = Sanitize(target);
            return Vector3.LerpUnclamped(current, target, ExpDampFactor(sharpness, deltaTime));
        }

        public static Vector2 ApplyRadialDeadzone(Vector2 input, float deadzone)
        {
            input = Sanitize(input);
            if (!IsFinite(deadzone)) deadzone = 0f;
            deadzone = Mathf.Clamp01(deadzone);

            float magnitude = input.magnitude;
            if (!IsFinite(magnitude) || magnitude <= deadzone) return Vector2.zero;
            if (magnitude > 1f) input /= magnitude;
            magnitude = Mathf.Min(magnitude, 1f);

            float scaled = (magnitude - deadzone) / Mathf.Max(1f - deadzone, 0.0001f);
            return input.normalized * Mathf.Clamp01(scaled);
        }

        public static float CalculateJumpVelocity(float jumpHeight, float gravity)
        {
            if (!IsFinite(jumpHeight) || jumpHeight <= 0f) return 0f;
            if (!IsFinite(gravity) || gravity >= -0.0001f) return 0f;
            float result = Mathf.Sqrt(-2f * gravity * jumpHeight);
            return IsFinite(result) ? result : 0f;
        }
    }
}
