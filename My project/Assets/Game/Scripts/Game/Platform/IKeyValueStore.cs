namespace CardboardCrew.Game
{
    public interface IKeyValueStore
    {
        bool HasKey(string k);
        string GetString(string k, string fallback);
        void SetString(string k, string v);
        void DeleteKey(string k);
    }
}
