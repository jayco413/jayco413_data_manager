using System;
using JayCo413.DataManager.PostgreSql;
using Xunit;

namespace JayCo413.DataManager.Tests
{
    public sealed class PostgreSqlIdentifierTests
    {
        [Theory]
        [InlineData("DatabasePartialHistory", "database_partial_history")]
        [InlineData("databasePartialHistory", "database_partial_history")]
        [InlineData("database_partial_history", "database_partial_history")]
        [InlineData("Customer", "customer")]
        [InlineData("SQLHistory", "sql_history")]
        [InlineData("ArtItemV2Document", "art_item_v2_document")]
        [InlineData("Is_Archived", "is_archived")]
        [InlineData("Migrations.DatabasePartialHistory", "migrations.database_partial_history")]
        [InlineData("  ArtFile  ", "art_file")]
        public void ToSnakeCase_ConvertsToLowercaseSnakeCase(string name, string expected)
        {
            Assert.Equal(expected, PostgreSqlIdentifier.ToSnakeCase(name));
        }

        [Theory]
        [InlineData(" ")]
        [InlineData("Art File")]
        [InlineData("art-file")]
        [InlineData("art\"file")]
        [InlineData("1ArtFile")]
        [InlineData("Schema..Table")]
        [InlineData("Café")]
        public void ToSnakeCase_RefusesInvalidNames(string name)
        {
            Assert.Throws<ArgumentException>(() => PostgreSqlIdentifier.ToSnakeCase(name));
        }

        [Fact]
        public void ToSnakeCase_RefusesPartsLongerThanPostgreSqlKeeps()
        {
            var atLimit = new string('a', PostgreSqlIdentifier.MaximumLength);

            Assert.Equal(atLimit, PostgreSqlIdentifier.ToSnakeCase(atLimit));
            Assert.Throws<ArgumentException>(() => PostgreSqlIdentifier.ToSnakeCase(atLimit + "a"));
        }
    }
}
