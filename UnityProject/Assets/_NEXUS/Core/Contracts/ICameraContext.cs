using UnityEngine;
using NEXUS.Core.Enums;

namespace NEXUS.Core.Contracts
{
    /// <summary>Read-only camera context supplied by the player/camera composition root.</summary>
    public interface ICameraContext
    {
        /// <summary>May temporarily be null during initialization, teardown, or scene transitions; consumers must guard it.</summary>
        Transform CameraTarget { get; }
        Vector3 WorldVelocity { get; }
        CameraMode CurrentCameraMode { get; }

        /// <summary>Must equal (CurrentCameraMode == CameraMode.FirstPerson).</summary>
        bool IsFirstPerson { get; }
    }
}
