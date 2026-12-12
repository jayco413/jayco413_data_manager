using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;

namespace JayCo413.DataManager.Tests
{
    /// <summary>
    /// A command that records its text when executed as a non-query and supports nothing else.
    /// </summary>
    internal sealed class CapturingDbCommand : DbCommand
    {
        private readonly List<string> _executedCommandTexts;

        public CapturingDbCommand(DbConnection connection, List<string> executedCommandTexts)
        {
            DbConnection = connection;
            _executedCommandTexts = executedCommandTexts;
        }

        [System.Diagnostics.CodeAnalysis.AllowNull]
        public override string CommandText { get; set; } = string.Empty;

        public override int CommandTimeout { get; set; }

        public override CommandType CommandType { get; set; }

        public override bool DesignTimeVisible { get; set; }

        public override UpdateRowSource UpdatedRowSource { get; set; }

        protected override DbConnection? DbConnection { get; set; }

        protected override DbParameterCollection DbParameterCollection => throw new NotSupportedException();

        protected override DbTransaction? DbTransaction { get; set; }

        public override void Cancel()
        {
        }

        public override int ExecuteNonQuery()
        {
            _executedCommandTexts.Add(CommandText);
            return 0;
        }

        public override object? ExecuteScalar()
        {
            throw new NotSupportedException();
        }

        public override void Prepare()
        {
        }

        protected override DbParameter CreateDbParameter()
        {
            throw new NotSupportedException();
        }

        protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior)
        {
            throw new NotSupportedException();
        }
    }
}
