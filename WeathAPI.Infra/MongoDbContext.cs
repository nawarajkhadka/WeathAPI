using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;
using MongoNet;

namespace WeathAPI.Infra
{
    public class MongoDbContext : IMongoDbContext
    {
        private IMongoDatabase database { get; set; }
        private MongoClient client { get; set; }
        public MongoDbContext(IOptions<DatabaseSettings> databaseSettings)
        {
            BsonSerializer.RegisterSerializer(new GuidSerializer(BsonType.String));
            client = new MongoClient(databaseSettings.Value.ConnectionString);
            database = client.GetDatabase(databaseSettings.Value.DatabaseName);
        }

        public IMongoCollection<TEntity> GetCollection<TEntity>(string name)
        {
            return database.GetCollection<TEntity>(name);
        }

        public IMongoDatabase GetDataBase()
        {
            return database;
        }
    }
}
