namespace NEXUS.Core.Contracts
{
    /// <summary>Receives abstract gameplay damage. Returns the amount actually applied.</summary>
    public interface IDamageable
    {
        float ApplyDamage(float amount);
    }
}
