using UnityEngine;
namespace NEXUS.Core {
 public static class NexusMath {
  public const float DefaultMinDeltaTime=0.0001f, DefaultMaxDeltaTime=0.1f;
  public static bool IsFinite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
  public static float SafeDeltaTime(float dt,float min=DefaultMinDeltaTime,float max=DefaultMaxDeltaTime){if(!IsFinite(min)||min<=0f)min=DefaultMinDeltaTime;if(!IsFinite(max)||max<min)max=Mathf.Max(min,DefaultMaxDeltaTime);if(!IsFinite(dt)||dt<=0f)return min;return Mathf.Clamp(dt,min,max);}
  public static Vector2 Sanitize(Vector2 v)=>new Vector2(IsFinite(v.x)?v.x:0f,IsFinite(v.y)?v.y:0f);
  public static Vector3 Sanitize(Vector3 v)=>new Vector3(IsFinite(v.x)?v.x:0f,IsFinite(v.y)?v.y:0f,IsFinite(v.z)?v.z:0f);
  public static float ExpDampFactor(float s,float dt)=>!IsFinite(s)||s<=0f?0f:1f-Mathf.Exp(-s*SafeDeltaTime(dt));
  public static float ExpDamp(float c,float t,float s,float dt){if(!IsFinite(c))c=0f;if(!IsFinite(t))t=c;return Mathf.LerpUnclamped(c,t,ExpDampFactor(s,dt));}
  public static Vector2 ExpDamp(Vector2 c,Vector2 t,float s,float dt)=>Vector2.LerpUnclamped(Sanitize(c),Sanitize(t),ExpDampFactor(s,dt));
  public static Vector3 ExpDamp(Vector3 c,Vector3 t,float s,float dt)=>Vector3.LerpUnclamped(Sanitize(c),Sanitize(t),ExpDampFactor(s,dt));
  public static Vector2 ApplyRadialDeadzone(Vector2 v,float d){v=Sanitize(v);if(!IsFinite(d))d=0f;d=Mathf.Clamp01(d);float m=v.magnitude;if(!IsFinite(m)||m<=d)return Vector2.zero;if(m>1f)v/=m;m=Mathf.Min(m,1f);return v.normalized*Mathf.Clamp01((m-d)/Mathf.Max(1f-d,0.0001f));}
  public static float CalculateJumpVelocity(float h,float g){if(!IsFinite(h)||h<=0f||!IsFinite(g)||g>=-0.0001f)return 0f;float r=Mathf.Sqrt(-2f*g*h);return IsFinite(r)?r:0f;}
 }
}