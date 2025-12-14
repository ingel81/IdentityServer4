using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace IdentityServer4.EntityFramework.IntegrationTests
{
    /// <summary>
    /// Base class for integration tests, responsible for initializing test database providers & an xUnit class fixture
    /// </summary>
    /// <typeparam name="TClass">The type of the class.</typeparam>
    /// <typeparam name="TDbContext">The type of the database context.</typeparam>
    /// <typeparam name="TStoreOption">The type of the store option.</typeparam>
    /// <seealso cref="DatabaseProviderFixture{T}" />
    public class IntegrationTest<TClass, TDbContext, TStoreOption> : IClassFixture<DatabaseProviderFixture<TDbContext>>
        where TDbContext : DbContext
    {
        public static readonly TheoryData<DbContextOptions<TDbContext>> TestDatabaseProviders;
        public static readonly List<DbContextOptions<TDbContext>> TestDatabaseProvidersList;
        protected readonly TStoreOption StoreOptions = Activator.CreateInstance<TStoreOption>();

        static IntegrationTest()
        {
            var config = new ConfigurationBuilder()
                .AddEnvironmentVariables()
                .Build();

            TestDatabaseProvidersList = new List<DbContextOptions<TDbContext>>();

            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                Console.WriteLine($"Running Local Tests for {typeof(TClass).Name}");

                TestDatabaseProvidersList.Add(DatabaseProviderBuilder.BuildInMemory<TDbContext>(typeof(TClass).Name));
                //TestDatabaseProvidersList.Add(DatabaseProviderBuilder.BuildSqlite<TDbContext>(typeof(TClass).Name));
                //TestDatabaseProvidersList.Add(DatabaseProviderBuilder.BuildLocalDb<TDbContext>(typeof(TClass).Name));
            }
            else
            {
                TestDatabaseProvidersList.Add(DatabaseProviderBuilder.BuildInMemory<TDbContext>(typeof(TClass).Name));
                TestDatabaseProvidersList.Add(DatabaseProviderBuilder.BuildSqlite<TDbContext>(typeof(TClass).Name));
                Console.WriteLine("Skipping DB integration tests on non-Windows");
            }

            TestDatabaseProviders = new TheoryData<DbContextOptions<TDbContext>>();
            foreach (var provider in TestDatabaseProvidersList)
            {
                TestDatabaseProviders.Add(provider);
            }
        }

        protected IntegrationTest(DatabaseProviderFixture<TDbContext> fixture)
        {
            fixture.Options = TestDatabaseProvidersList;
            fixture.StoreOptions = StoreOptions;
        }
    }
}