namespace CardboardCrew.Game
{
    public interface IBoosterStore
    {
        string Load();
        void Save(string data);
    }
}
