using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using WeathAPI.Contracts.Models;
using WeathAPI.Models;

namespace WeathAPI.Infra
{
    public class DatabaseInitializer : IDatabaseInitializer
    {
        private readonly MongoClient _mongoClient;
        private readonly IMongoDatabase _database;
        private readonly ILogger<DatabaseInitializer> _logger;
        private readonly MongoDbOptions _mongoOptions;

        public DatabaseInitializer(IOptions<MongoDbOptions> mongoOptions, ILogger<DatabaseInitializer> logger)
        {
            _mongoOptions = mongoOptions.Value;
            _logger = logger;
            _mongoClient = new MongoClient(_mongoOptions.ConnectionString);
            _database = _mongoClient.GetDatabase(_mongoOptions.DatabaseName);
        }

        public async Task InitializeAsync()
        {
            try
            {
                _logger.LogInformation("Starting database initialization for {DatabaseName}", _mongoOptions.DatabaseName);

                await EnsureDatabaseCreatedAsync();
                await CreateCollectionsAsync();
                await CreateIndexesAsync();                

                _logger.LogInformation("Database initialization completed successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during database initialization");
                throw;
            }
        }

        public async Task EnsureDatabaseCreatedAsync()
        {
            try
            {
                // Check if database exists
                var databaseNames = await (await _mongoClient.ListDatabaseNamesAsync()).ToListAsync();
                
                if (databaseNames.Contains(_mongoOptions.DatabaseName))
                {
                    _logger.LogInformation("Database {DatabaseName} already exists", _mongoOptions.DatabaseName);
                }
                else
                {
                    _logger.LogInformation("Creating database {DatabaseName}", _mongoOptions.DatabaseName);
                    
                    // Creating a collection will automatically create the database
                    await _database.CreateCollectionAsync("temp_collection");
                    await _database.DropCollectionAsync("temp_collection");
                    
                    _logger.LogInformation("Database {DatabaseName} created successfully", _mongoOptions.DatabaseName);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error ensuring database exists");
                throw;
            }
        }

        public async Task CreateCollectionsAsync()
        {
            try
            {
                var collectionNames = await (await _database.ListCollectionNamesAsync()).ToListAsync();
               
                const string weatherCollectionName = "weather_data";
                if (!collectionNames.Contains(weatherCollectionName))
                {
                    _logger.LogInformation("Creating collection {CollectionName}", weatherCollectionName);
                    
                    await _database.CreateCollectionAsync(weatherCollectionName);
                    
                    _logger.LogInformation("Collection {CollectionName} created successfully", weatherCollectionName);
                }
                else
                {
                    _logger.LogInformation("Collection {CollectionName} already exists", weatherCollectionName);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating collections");
                throw;
            }
        }

        public async Task CreateIndexesAsync()
        {
            try
            {
                var weatherCollection = _database.GetCollection<WeatherData>("weather_data");

                // Check existing indexes
                var existingIndexes = await (await weatherCollection.Indexes.ListAsync()).ToListAsync();
                var existingIndexNames = existingIndexes.Select(idx => idx["name"].AsString).ToHashSet();

                var indexesToCreate = new List<(string name, IndexKeysDefinition<WeatherData> keys, CreateIndexOptions options)>
                {
                    // Unique index on CityName for faster lookups and preventing duplicates
                    ("idx_cityname_unique", 
                     Builders<WeatherData>.IndexKeys.Ascending(w => w.CityName), 
                     new CreateIndexOptions { Unique = true, Name = "idx_cityname_unique" }),

                    // Compound index on Country and CityName for geographical queries
                    ("idx_country_cityname", 
                     Builders<WeatherData>.IndexKeys.Ascending(w => w.Country).Ascending(w => w.CityName), 
                     new CreateIndexOptions { Name = "idx_country_cityname" }),

                    // Index on LastUpdated for time-based queries
                    ("idx_lastupdated", 
                     Builders<WeatherData>.IndexKeys.Descending(w => w.LastUpdated), 
                     new CreateIndexOptions { Name = "idx_lastupdated" }),

                    // Text index for search functionality
                    ("idx_text_search", 
                     Builders<WeatherData>.IndexKeys.Text(w => w.CityName).Text(w => w.Country).Text(w => w.Description), 
                     new CreateIndexOptions { Name = "idx_text_search" }),

                    // Index on Temperature for sorting/filtering
                    ("idx_temperature", 
                     Builders<WeatherData>.IndexKeys.Ascending(w => w.Temperature), 
                     new CreateIndexOptions { Name = "idx_temperature" })
                };

                foreach (var (name, keys, options) in indexesToCreate)
                {
                    if (!existingIndexNames.Contains(name))
                    {
                        _logger.LogInformation("Creating index {IndexName}", name);
                        
                        try
                        {
                            await weatherCollection.Indexes.CreateOneAsync(new CreateIndexModel<WeatherData>(keys, options));
                            _logger.LogInformation("Index {IndexName} created successfully", name);
                        }
                        catch (MongoCommandException ex) when (ex.Code == 85) // IndexOptionsConflict
                        {
                            _logger.LogWarning("Index {IndexName} already exists with different options", name);
                        }
                    }
                    else
                    {
                        _logger.LogInformation("Index {IndexName} already exists", name);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating indexes");
                throw;
            }
        }       
    }
}