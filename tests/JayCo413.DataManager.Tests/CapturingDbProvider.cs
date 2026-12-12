using System.Collections.Generic;
using System.Data.Common;
using JayCo413.DataManager.GeneralDatabase;

namespace JayCo413.DataManager.Tests
{
    /// <summary>
    /// A provider whose connections record command text instead of reaching a database, so tests can see exactly
    /// what <c>SqlScriptExecutor</c> would send.
    /// </summary>
    internal sealed class CapturingDbProvider : DbProvider
    {
        public CapturingDbProvider()
            : base("Capturing")
        {
        }

        public List<string> ExecutedCommandTexts { get; } = new List<string>();

        public override DbConnection CreateConnection(string connectionString)
        {
            return new CapturingDbConnection(ExecutedCommandTexts);
        }

        public override string BuildEnsureMigrationHistoryTableSql(string historyTableName)
        {
            return string.Empty;
        }
    }
}
