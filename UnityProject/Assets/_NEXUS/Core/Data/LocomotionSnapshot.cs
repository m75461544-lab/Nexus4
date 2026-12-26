using System;
using UnityEngine;
using NEXUS.Core.Enums;

namespace NEXUS.Core.Data
{
    /// <summary>Immutable, sanitized snapshot of the player's locomotion state.</summary>
    public readonly struct LocomotionSnapshot : IEquatable<LocomotionSnapshot>
    {
        public readonly Vector3 Position;
        public readonly Vector3 Velocity;

        /// <summary>World-space vertical velocity. Producers must keep this equal to Velocity.y.</summary>
        public readonly float VerticalVelocity;

        public readonly Vector2 MoveInput;
        public readonly LocomotionState State;
        public readonly bool IsGrounded;

        public LocomotionSnapshot(Vector3 position, Vector3 velocity, float verticalVelocity,
            Vector2 moveInput, LocomotionState state, bool isGrounded)
        {
            Position = NexusMath.Sanitize(position);
            Velocity = NexusMath.Sanitize(velocity);
            VerticalVelocity = NexusMath.IsFinite(verticalVelocity) ? verticalVelocity : 0f;
            MoveInput = NexusMath.Sanitize(moveInput);
            State = state == LocomotionState.Grounded
                || state == LocomotionState.Rising
                || state == LocomotionState.Falling
                ? state : LocomotionState.Grounded;
            IsGrounded = isGrounded;
        }

        public bool Equals(LocomotionSnapshot other)
        {
            return Position.Equals(other.Position)
                && Velocity.Equals(other.Velocity)
                && VerticalVelocity.Equals(other.VerticalVelocity)
                && MoveInput.Equals(other.MoveInput)
                && State == other.State
                && IsGrounded == other.IsGrounded;
        }

        public override bool Equals(object obj) => obj is LocomotionSnapshot other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = Position.GetHashCode();
                hash = (hash * 397) ^ Velocity.GetHashCode();
                hash = (hash * 397) ^ VerticalVelocity.GetHashCode();
                hash = (hash * 397) ^ MoveInput.GetHashCode();
                hash = (hash * 397) ^ (int)State;
                hash = (hash * 397) ^ IsGrounded.GetHashCode();
                return hash;
            }
        }

        public static bool operator ==(LocomotionSnapshot left, LocomotionSnapshot right) => left.Equals(right);
        public static bool operator !=(LocomotionSnapshot left, LocomotionSnapshot right) => !left.Equals(right);
    }
}
