using NEXUS.Core.Data;

namespace NEXUS.Core.Contracts
{
    /// <summary>Read-only access to the latest locomotion snapshot.</summary>
    public interface ILocomotionReadable
    {
        LocomotionSnapshot CurrentSnapshot { get; }
    }
}
