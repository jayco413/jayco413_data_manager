using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;

namespace JayCo413.DataManager.Tests
{
    /// <summary>
    /// A connection that hands out <see cref="CapturingDbCommand"/> instances and never touches a database.
    /// </summary>
    internal sealed class CapturingDbConnection : DbConnection
    {
        private readonly List<string> _executedCommandTexts;
        private ConnectionState _state = ConnectionState.Closed;

        public CapturingDbConnection(List<string> executedCommandTexts)
        {
            _executedCommandTexts = executedCommandTexts;
        }

        [System.Diagnostics.CodeAnalysis.AllowNull]
        public override string ConnectionString { get; set; } = string.Empty;

        public override string Database => "capturing";

        public override string DataSource => "capturing";

        public override string ServerVersion => "0";

        public override ConnectionState State => _state;

        public override void ChangeDatabase(string databaseName)
        {
            throw new NotSupportedException();
        }

        public override void Close()
        {
            _state = ConnectionState.Closed;
        }

        public override void Open()
        {
            _state = ConnectionState.Open;
        }

        protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel)
        {
            throw new NotSupportedException();
        }

        protected override DbCommand CreateDbCommand()
        {
            return new CapturingDbCommand(this, _executedCommandTexts);
        }
    }
}
