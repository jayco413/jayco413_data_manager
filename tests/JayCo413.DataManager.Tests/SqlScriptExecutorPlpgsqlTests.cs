using JayCo413.DataManager.GeneralDatabase;
using JayCo413.DataManager.Migration;
using Xunit;

namespace JayCo413.DataManager.Tests
{
    /// <summary>
    /// Proves, without a database, that <c>SqlScriptExecutor</c> hands a plpgsql partial to the driver unchanged.
    /// The live tests in <see cref="PostgreSqlMigrationIntegrationTests"/> prove the driver and server accept it.
    /// </summary>
    public sealed class SqlScriptExecutorPlpgsqlTests
    {
        [Fact]
        public void ExecuteScript_PlpgsqlPartialWithoutGo_IsSentAsOneUnchangedBatch()
        {
            var provider = new CapturingDbProvider();
            var executor = new SqlScriptExecutor(new DbConnectionFactory(provider, "unused"));
            var partial = PlpgsqlPartialFixture.ForSchema("dm_test_unit");

            executor.ExecuteScript(partial);

            var executed = Assert.Single(provider.ExecutedCommandTexts);
            Assert.Equal(partial, executed);
        }

        [Fact]
        public void ExecuteScript_GoLines_SplitBatchesWithoutTouchingDollarQuotedBodies()
        {
            var provider = new CapturingDbProvider();
            var executor = new SqlScriptExecutor(new DbConnectionFactory(provider, "unused"));
            var partial = PlpgsqlPartialFixture.ForSchema("dm_test_unit");
            var script = partial
                + "\r\nGO\r\nCREATE INDEX CONCURRENTLY ix_contact_note_email_address ON contact_note (email_address);\r\n";

            executor.ExecuteScript(script);

            Assert.Equal(2, provider.ExecutedCommandTexts.Count);
            Assert.Equal(partial + "\r\n", provider.ExecutedCommandTexts[0]);
            Assert.StartsWith("CREATE INDEX CONCURRENTLY", provider.ExecutedCommandTexts[1]);
        }

        [Fact]
        public void ExecuteScript_GoInsideBodyText_IsNotASeparatorUnlessAloneOnItsLine()
        {
            var provider = new CapturingDbProvider();
            var executor = new SqlScriptExecutor(new DbConnectionFactory(provider, "unused"));
            const string script = "DO $$\nBEGIN\n    RAISE NOTICE 'GO';\n    PERFORM 1; -- go\nEND\n$$;\n";

            executor.ExecuteScript(script);

            Assert.Equal(script, Assert.Single(provider.ExecutedCommandTexts));
        }
    }
}
