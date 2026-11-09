namespace HGW.Core
{
    public interface IRandomSource
    {
        ulong State { get; }
        int NextInt(int minInclusive, int maxExclusive);
    }
}
