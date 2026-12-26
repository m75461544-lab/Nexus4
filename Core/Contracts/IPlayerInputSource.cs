using UnityEngine;

namespace NEXUS.Core.Contracts
{
    /// <summary>Input abstraction. LookDelta is per-frame pointer delta; LookRate is degrees per second.</summary>
    public interface IPlayerInputSource
    {
        Vector2 ReadMove();
        bool ReadJumpPressed();
        bool ReadJumpHeld();
        bool ReadCameraTogglePressed();
        Vector2 ConsumeLookDelta();
        Vector2 ReadLookRate();
    }
}
