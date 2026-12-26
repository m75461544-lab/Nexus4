namespace NEXUS.Core.Contracts
{
    /// <summary>Read-only health state for gameplay, UI, and AI systems.</summary>
    public interface IHealthReadable
    {
        float CurrentHealth { get; }
        float MaxHealth { get; }
        float HealthFraction { get; }
        bool IsAlive { get; }
    }
}
