namespace WeathAPI.Infra
{
    public interface IDatabaseInitializer
    {
        Task InitializeAsync();
        Task EnsureDatabaseCreatedAsync();
        Task CreateCollectionsAsync();
        Task CreateIndexesAsync();
    }
}