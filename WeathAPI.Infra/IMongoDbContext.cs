using MongoDB.Driver;
namespace WeathAPI.Infra
{
    public interface IMongoDbContext
    {
        IMongoCollection<TEntity> GetCollection<TEntity>(string name);
        IMongoDatabase GetDataBase();
    }
}
