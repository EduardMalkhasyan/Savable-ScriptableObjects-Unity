namespace Project.Tools.SOHelp
{
    public interface ISOLoader
    {
        void SaveData();
        void DeleteData();
        void ManualSaveData();
        void SaveReserveData();
        void ManualDeleteData();
    }

    public interface ISOLoaderState : ISOLoader
    {
        bool Savable { get; }
        bool AutoSave { get; }
        string PrefsKey { get; }
        string TypeFullName { get; }
        string LegacyPrefsKey { get; }

        void RestoreFactoryDefaults();
        bool FlushIfChanged();
    }
}
