using System;
using System.IO;
using System.Linq;
using Dapper;
using JayCo413.DataManager.GeneralDatabase;
using JayCo413.DataManager.Migration;
using JayCo413.DataManager.PostgreSql;
using Npgsql;
using Xunit;

namespace JayCo413.DataManager.Tests
{
    /// <summary>
    /// Live tests against a real PostgreSQL server through the DataManager migration components. Every test works
    /// inside its own throwaway <c>dm_test_&lt;guid&gt;</c> schema, which it drops afterwards; no other schema is
    /// touched. Without the credential described in <see cref="PostgreSqlIntegrationSettings"/> they are skipped.
    /// </summary>
    public sealed class PostgreSqlMigrationIntegrationTests
    {
        private const string TargetName = "IntegrationTarget";

        [Fact]
        public void Migrator_AppliesPlpgsqlPartial_WithBodiesStoredExactly()
        {
            var settings = LoadSettingsOrSkip();
            using var schema = PostgreSqlTestSchema.Create(settings);
            using var partials = new PartialsDirectory();
            partials.Write(PlpgsqlPartialFixture.PartialFileName, PlpgsqlPartialFixture.ForSchema(schema.SchemaName));

            Migrate(schema, partials.Path);

            using var connection = Open(schema);
            var function = connection.QuerySingle<(string Body, bool IsSecurityDefiner, string[] Config, bool PublicCanExecute)>(
                @"SELECT p.prosrc,
                         p.prosecdef,
                         p.proconfig,
                         EXISTS (SELECT 1 FROM aclexplode(p.proacl) a WHERE a.grantee = 0 AND a.privilege_type = 'EXECUTE')
                  FROM pg_proc p
                  JOIN pg_namespace n ON n.oid = p.pronamespace
                  WHERE n.nspname = @SchemaName AND p.proname = 'contact_note_add'",
                new { schema.SchemaName });

            Assert.Equal(PlpgsqlPartialFixture.ContactNoteAddBody, function.Body);
            Assert.True(function.IsSecurityDefiner);
            Assert.Equal(new[] { $"search_path=pg_catalog, {schema.SchemaName}" }, function.Config);
            Assert.False(function.PublicCanExecute);

            var comment = connection.QuerySingle<string>(
                "SELECT obj_description('contact_note_add(text, jsonb, text)'::regprocedure, 'pg_proc')");
            Assert.Equal("Adds a note; addresses look like caller@example.test", comment);

            // The DO block ran: it seeded exactly one row through the function, with the := assignments applied.
            var seed = connection.QuerySingle<(string Email, string Label, string CreatedBy)>(
                "SELECT email_address, note_document ->> 'label', created_by FROM seed_contact_note JOIN contact_note USING (contact_note_id, email_address)");
            Assert.Equal("seed@example.test", seed.Email);
            Assert.Equal("owner@example.test:system:migration", seed.Label);
            Assert.Equal("system:migration", seed.CreatedBy);

            var appliedPartials = connection.Query<string>(
                "SELECT partial_name FROM database_partial_history WHERE folder_name = @TargetName",
                new { TargetName }).ToList();
            Assert.Equal(new[] { PlpgsqlPartialFixture.PartialFileName }, appliedPartials);
        }

        [Fact]
        public void Functions_CalledThroughDapperParameters_ReceiveValuesWithAtSignsIntact()
        {
            var settings = LoadSettingsOrSkip();
            using var schema = PostgreSqlTestSchema.Create(settings);
            using var partials = new PartialsDirectory();
            partials.Write(PlpgsqlPartialFixture.PartialFileName, PlpgsqlPartialFixture.ForSchema(schema.SchemaName));
            Migrate(schema, partials.Path);

            using var connection = Open(schema);
            var id = connection.ExecuteScalar<long>(
                "SELECT contact_note_add(@EmailAddress, @NoteDocument::jsonb, @ActorName)",
                new
                {
                    EmailAddress = "agent@example.test",
                    NoteDocument = "{\"kind\": \"dapper\", \"text\": \"x := @y; $$ not a body $$\"}",
                    ActorName = "agent:@session",
                });
            var description = connection.QuerySingle<string>(
                "SELECT contact_note_describe(@Id)",
                new { Id = id });
            var text = connection.QuerySingle<string>(
                "SELECT note_document ->> 'text' FROM contact_note WHERE contact_note_id = @Id",
                new { Id = id });

            Assert.Equal("agent@example.test <at> owner@example.test:agent:@session", description);
            Assert.Equal("x := @y; $$ not a body $$", text);

            var refusal = Assert.Throws<PostgresException>(
                () => connection.ExecuteScalar<long>(
                    "SELECT contact_note_add(@EmailAddress, '{}'::jsonb, 'agent:test')",
                    new { EmailAddress = "no-at-sign" }));
            Assert.Equal("email address no-at-sign has no @", refusal.MessageText);
        }

        [Fact]
        public void Migrator_SecondRun_SkipsAppliedPartials()
        {
            var settings = LoadSettingsOrSkip();
            using var schema = PostgreSqlTestSchema.Create(settings);
            using var partials = new PartialsDirectory();
            partials.Write(PlpgsqlPartialFixture.PartialFileName, PlpgsqlPartialFixture.ForSchema(schema.SchemaName));

            Migrate(schema, partials.Path);
            Migrate(schema, partials.Path);

            using var connection = Open(schema);
            Assert.Equal(1L, connection.ExecuteScalar<long>("SELECT count(*) FROM contact_note"));
            Assert.Equal(1L, connection.ExecuteScalar<long>("SELECT count(*) FROM database_partial_history"));
        }

        [Fact]
        public void HistoryTable_IsLowercaseSnakeCaseInsideTheTestSchema()
        {
            var settings = LoadSettingsOrSkip();
            using var schema = PostgreSqlTestSchema.Create(settings);

            new DatabaseMigrationHistoryStore(Factory(schema)).EnsureHistoryTable();

            using var connection = Open(schema);
            var columns = connection.Query<string>(
                @"SELECT column_name FROM information_schema.columns
                  WHERE table_schema = @SchemaName AND table_name = 'database_partial_history'
                  ORDER BY ordinal_position",
                new { schema.SchemaName }).ToList();
            var primaryKey = connection.QuerySingle<string>(
                @"SELECT constraint_name FROM information_schema.table_constraints
                  WHERE table_schema = @SchemaName AND table_name = 'database_partial_history'
                    AND constraint_type = 'PRIMARY KEY'",
                new { schema.SchemaName });

            Assert.Equal(new[] { "folder_name", "partial_name", "applied_date_time" }, columns);
            Assert.Equal("pk_database_partial_history", primaryKey);
        }

        [Fact]
        public void FailingPartial_LeavesNoPartialSchemaAndNoHistoryRow()
        {
            var settings = LoadSettingsOrSkip();
            using var schema = PostgreSqlTestSchema.Create(settings);
            using var partials = new PartialsDirectory();
            partials.Write(
                "001_half_applied.sql",
                "CREATE TABLE half_applied (half_applied_id integer PRIMARY KEY);\nSELECT 1 / 0;\n");

            var failure = Assert.Throws<InvalidOperationException>(() => Migrate(schema, partials.Path));

            Assert.IsType<PostgresException>(failure.InnerException);
            using var connection = Open(schema);
            Assert.Null(connection.ExecuteScalar<string?>(
                "SELECT to_regclass(@QualifiedName)::text",
                new { QualifiedName = schema.SchemaName + ".half_applied" }));
            Assert.Equal(0L, connection.ExecuteScalar<long>("SELECT count(*) FROM database_partial_history"));
        }

        [Fact]
        public void GoSeparatedBatch_RunsOutsideTheFirstBatchTransaction()
        {
            var settings = LoadSettingsOrSkip();
            using var schema = PostgreSqlTestSchema.Create(settings);
            using var partials = new PartialsDirectory();

            // CREATE INDEX CONCURRENTLY cannot run inside a transaction block, so it only succeeds as its own batch.
            partials.Write(
                "001_concurrent_index.sql",
                "CREATE TABLE sample_entry (sample_entry_id integer PRIMARY KEY, entry_name text NOT NULL);\n"
                + "INSERT INTO sample_entry VALUES (1, 'first');\n"
                + "GO\n"
                + "CREATE INDEX CONCURRENTLY ix_sample_entry_entry_name ON sample_entry (entry_name);\n");

            Migrate(schema, partials.Path);

            using var connection = Open(schema);
            Assert.Equal(
                "ix_sample_entry_entry_name",
                connection.QuerySingle<string>(
                    "SELECT indexname FROM pg_indexes WHERE schemaname = @SchemaName AND tablename = 'sample_entry' AND indexname <> 'sample_entry_pkey'",
                    new { schema.SchemaName }));
        }

        private static PostgreSqlIntegrationSettings LoadSettingsOrSkip()
        {
            var settings = PostgreSqlIntegrationSettings.TryLoad(out var skipReason);
            if (settings is null)
            {
                Assert.Skip(skipReason);
            }

            return settings;
        }

        private static DbConnectionFactory Factory(PostgreSqlTestSchema schema)
        {
            return new DbConnectionFactory(PostgreSqlDbProvider.Instance, schema.ConnectionString);
        }

        private static NpgsqlConnection Open(PostgreSqlTestSchema schema)
        {
            var connection = new NpgsqlConnection(schema.ConnectionString);
            connection.Open();
            return connection;
        }

        private static void Migrate(PostgreSqlTestSchema schema, string partialsDirectory)
        {
            var factory = Factory(schema);
            var migrator = new DatabaseMigrator(new DatabaseMigrationHistoryStore(factory), new SqlPartialLoader());
            migrator.ApplyPendingPartials(new DatabaseMigrationTarget(TargetName, partialsDirectory, factory));
        }

        private sealed class PartialsDirectory : IDisposable
        {
            public PartialsDirectory()
            {
                Path = System.IO.Path.Combine(
                    System.IO.Path.GetTempPath(),
                    "JayCo413.DataManager.Tests",
                    "postgresql-partials-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(Path);
            }

            public string Path { get; }

            public void Write(string fileName, string content)
            {
                File.WriteAllText(System.IO.Path.Combine(Path, fileName), content);
            }

            public void Dispose()
            {
                if (Directory.Exists(Path))
                {
                    Directory.Delete(Path, recursive: true);
                }
            }
        }
    }
}
