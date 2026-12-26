namespace NEXUS.Core.Contracts
{
    /// <summary>Optional combat input contract, kept separate from locomotion input.</summary>
    public interface ICombatInputSource
    {
        /// <summary>Returns and consumes one attack-pressed edge.</summary>
        bool ReadAttackPressed();
    }
}
