// <copyright file="BotCompanionPostgreSqlTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using System.Threading;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Bots;
using MUnique.OpenMU.GameLogic.Views;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.Persistence.EntityFramework;
using MUnique.OpenMU.Persistence.EntityFramework.Json;
using MUnique.OpenMU.PlugIns;
using Npgsql;

/// <summary>
/// Tests that the bot companions of a character are saved in a PostgreSQL database and loaded with the account.
/// Set <c>OPENMU_TEST_POSTGRES</c> to the connection string of a disposable PostgreSQL server, with a user which
/// may create databases, to run it. It creates a database with a unique name and drops it afterwards.
/// </summary>
[TestFixture]
[NonParallelizable]
internal class BotCompanionPostgreSqlTest
{
    private readonly string _databaseName = "openmu_companions_" + Guid.NewGuid().ToString("N");
    private IDisposable? _connectionSettings;
    private PersistenceContextProvider _contextProvider = null!;
    private GameConfiguration _configuration = null!;

    /// <summary>
    /// Creates the database with the test accounts.
    /// </summary>
    [OneTimeSetUp]
    public async Task CreateDatabaseAsync()
    {
        var connectionString = Environment.GetEnvironmentVariable("OPENMU_TEST_POSTGRES");
        if (string.IsNullOrEmpty(connectionString))
        {
            Assert.Ignore("Set OPENMU_TEST_POSTGRES to run the PostgreSQL tests of the bot companions.");
        }

        // The migrations read the role names from 'User Id=...;' and their passwords from 'Password=...;'.
        var server = new NpgsqlConnectionStringBuilder(connectionString);
        var databaseConnection = $"Server={server.Host};Port={server.Port};User Id={server.Username};Password={server.Password};Database={this._databaseName};Command Timeout=120;";
        this._connectionSettings = ConnectionConfigurator.UseTemporarily(new OneDatabaseSettingProvider(databaseConnection));
        if (!JsonConverterRegistry.Converters.OfType<LocalizedStringJsonConverter>().Any())
        {
            JsonConverterRegistry.RegisterConverter(new LocalizedStringJsonConverter());
        }

        if (!JsonConverterRegistry.Converters.OfType<BinaryAsHexJsonConverter>().Any())
        {
            JsonConverterRegistry.RegisterConverter(new BinaryAsHexJsonConverter());
        }

        this._contextProvider = new PersistenceContextProvider(new NullLoggerFactory(), null);
        await this._contextProvider.ApplyAllPendingUpdatesAsync().ConfigureAwait(false);
        await new MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.DataInitialization(this._contextProvider, new NullLoggerFactory()).CreateInitialDataAsync(1, true).ConfigureAwait(false);

        using var context = this._contextProvider.CreateNewConfigurationContext();
        this._configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).Single();
    }

    /// <summary>
    /// Drops the database and brings back the previous connection settings.
    /// </summary>
    [OneTimeTearDown]
    public async Task DropDatabaseAsync()
    {
        if (this._connectionSettings is null)
        {
            return;
        }

        try
        {
            await using var context = new EntityDataContext();
            await context.Database.EnsureDeletedAsync().ConfigureAwait(false);
        }
        finally
        {
            this._connectionSettings.Dispose();
        }
    }

    /// <summary>
    /// Tests that companions, their affinity and their removal survive a new login of the player.
    /// </summary>
    [Test]
    public async Task CompanionsSurviveLoginAsync()
    {
        await using (var player = await this.LoginAsync().ConfigureAwait(false))
        {
            await BotCompanionBook.MeetAsync(player, "Aldor", 8).ConfigureAwait(false);
            await BotCompanionBook.MeetAsync(player, "Brena", 8).ConfigureAwait(false);
            await BotCompanionBook.ChangeAffinityAsync(player, "Aldor", 42).ConfigureAwait(false);
            Assert.That(await player.SaveProgressAsync().ConfigureAwait(false), Is.True);
        }

        await using (var player = await this.LoginAsync().ConfigureAwait(false))
        {
            Assert.That(await BotCompanionBook.GetAllAsync(player).ConfigureAwait(false), Is.EqualTo(new[] { ("Aldor", 42), ("Brena", 0) }));
            await BotCompanionBook.RemoveAsync(player, "Aldor").ConfigureAwait(false);
            Assert.That(await player.SaveProgressAsync().ConfigureAwait(false), Is.True);
        }

        await using (var player = await this.LoginAsync().ConfigureAwait(false))
        {
            Assert.That(await BotCompanionBook.GetAllAsync(player).ConfigureAwait(false), Is.EqualTo(new[] { ("Brena", 0) }));
        }

        await using var context = new EntityDataContext();
        var rows = await context.Database.SqlQueryRaw<int>("""SELECT count(*)::int AS "Value" FROM data."BotCompanion" """).ToListAsync().ConfigureAwait(false);
        Assert.That(rows.Single(), Is.EqualTo(1));
    }

    private async Task<Player> LoginAsync()
    {
        var mapInitializer = new MapInitializer(this._configuration, new NullLogger<MapInitializer>(), NullDropGenerator.Instance, null);
        var gameContext = new GameContext(this._configuration, this._contextProvider, mapInitializer, new NullLoggerFactory(), new PlugInManager(null, new NullLoggerFactory(), null, null), NullDropGenerator.Instance, new ConfigurationChangeMediator());
        mapInitializer.PlugInManager = gameContext.PlugInManager;
        mapInitializer.PathFinderPool = gameContext.PathFinderPool;
        var player = new DatabasePlayer(gameContext);
        player.Account = await player.PersistenceContext.GetAccountByLoginNameAsync("test1").ConfigureAwait(false);
        await player.PlayerState.TryAdvanceToAsync(PlayerState.LoginScreen).ConfigureAwait(false);
        await player.PlayerState.TryAdvanceToAsync(PlayerState.Authenticated).ConfigureAwait(false);
        await player.PlayerState.TryAdvanceToAsync(PlayerState.CharacterSelection).ConfigureAwait(false);
        await player.SetSelectedCharacterAsync(player.Account!.Characters.Single(character => character.Name == "test1Dk")).ConfigureAwait(false);
        return player;
    }

    private sealed class DatabasePlayer(IGameContext gameContext) : Player(gameContext)
    {
        /// <inheritdoc />
        protected override ICustomPlugInContainer<IViewPlugIn> CreateViewPlugInContainer() => new MockViewPlugInContainer();
    }

    /// <summary>
    /// Gives every context the connection to the test database.
    /// </summary>
    private sealed class OneDatabaseSettingProvider : IDatabaseConnectionSettingProvider
    {
        private readonly string _connectionString;

        public OneDatabaseSettingProvider(string connectionString)
        {
            this._connectionString = connectionString;
        }

        public Task? Initialization => null;

        public Task InitializeAsync(CancellationToken cancellationToken)
            => cancellationToken.IsCancellationRequested ? Task.FromCanceled(cancellationToken) : Task.CompletedTask;

        public ConnectionSetting GetConnectionSetting<TContextType>()
            where TContextType : DbContext
            => this.GetConnectionSetting(typeof(TContextType));

        public ConnectionSetting GetConnectionSetting(Type contextType)
            => new() { ContextTypeName = contextType.FullName, ConnectionString = this._connectionString, DatabaseEngine = DatabaseEngine.Npgsql };
    }
}
