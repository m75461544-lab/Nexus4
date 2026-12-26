using UnityEngine;
using NEXUS.Core.Enums;

namespace NEXUS.Core.Contracts
{
    /// <summary>Read-only camera context supplied by the player/camera composition root.</summary>
    public interface ICameraContext
    {
        Transform CameraTarget { get; }
        Vector3 WorldVelocity { get; }
        CameraMode CurrentCameraMode { get; }
        bool IsFirstPerson { get; }
    }
}
