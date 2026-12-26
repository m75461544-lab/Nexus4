using System; using UnityEngine; using NEXUS.Core.Enums;
namespace NEXUS.Core.Data {
 public readonly struct LocomotionSnapshot : IEquatable<LocomotionSnapshot> {
  public readonly Vector3 Position, Velocity; public readonly float VerticalVelocity; public readonly Vector2 MoveInput; public readonly LocomotionState State; public readonly bool IsGrounded;
  public LocomotionSnapshot(Vector3 position, Vector3 velocity, float verticalVelocity, Vector2 moveInput, LocomotionState state, bool isGrounded) {
   Position=NexusMath.Sanitize(position); Velocity=NexusMath.Sanitize(velocity); VerticalVelocity=NexusMath.IsFinite(verticalVelocity)?verticalVelocity:0f; MoveInput=NexusMath.Sanitize(moveInput); State=Enum.IsDefined(typeof(LocomotionState),state)?state:LocomotionState.Grounded; IsGrounded=isGrounded;
  }
  public bool Equals(LocomotionSnapshot o)=>Position.Equals(o.Position)&&Velocity.Equals(o.Velocity)&&VerticalVelocity.Equals(o.VerticalVelocity)&&MoveInput.Equals(o.MoveInput)&&State==o.State&&IsGrounded==o.IsGrounded;
  public override bool Equals(object o)=>o is LocomotionSnapshot s&&Equals(s);
  public override int GetHashCode(){unchecked{int h=Position.GetHashCode();h=h*397^Velocity.GetHashCode();h=h*397^VerticalVelocity.GetHashCode();h=h*397^MoveInput.GetHashCode();h=h*397^(int)State;h=h*397^IsGrounded.GetHashCode();return h;}}
  public static bool operator ==(LocomotionSnapshot a,LocomotionSnapshot b)=>a.Equals(b); public static bool operator !=(LocomotionSnapshot a,LocomotionSnapshot b)=>!a.Equals(b);
 }
}