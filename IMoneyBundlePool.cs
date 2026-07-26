namespace DreamHotel.MoneyStackSystem
{
    /// <summary>Common return target for a MoneyBundle, implemented by MoneyPool and MoneyStackPool.</summary>
    public interface IMoneyBundlePool
    {
        void Return(MoneyBundle bundle);
    }
}
