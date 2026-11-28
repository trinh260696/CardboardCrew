namespace CardboardCrew.Game
{
    /// <summary>Default booster store: adapter over <see cref="SaveService"/> (platform key-value store).</summary>
    public sealed class PlayerPrefsBoosterStore : IBoosterStore
    {
        public const string Key = SaveService.BoostersKey;

        public string Load() => SaveService.LoadBoosters();

        public void Save(string data) => SaveService.SaveBoosters(data);
    }
}
