namespace JayCo413.DataManager.Migration
{
    /// <summary>
    /// Coordinates the execution of SQL partial scripts for a database target.
    /// </summary>
    public sealed class DatabaseMigrator
    {
        private readonly DatabaseMigrationHistoryStore _historyStore;
        private readonly SqlPartialLoader _partialLoader;

        /// <summary>
        /// Creates a migrator with the given history store and a default partial loader.
        /// </summary>
        public DatabaseMigrator(DatabaseMigrationHistoryStore historyStore)
            : this(historyStore, new SqlPartialLoader())
        {
        }

        /// <summary>
        /// Creates a migrator with explicit collaborators (useful for testing).
        /// </summary>
        public DatabaseMigrator(DatabaseMigrationHistoryStore historyStore, SqlPartialLoader partialLoader)
        {
            _historyStore = historyStore ?? throw new ArgumentNullException(nameof(historyStore));
            _partialLoader = partialLoader ?? throw new ArgumentNullException(nameof(partialLoader));
        }

        /// <summary>
        /// Applies all pending partials for the specified target.
        /// Only partials that have not yet been recorded in history will be executed.
        /// </summary>
        public void ApplyPendingPartials(DatabaseMigrationTarget target)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            _historyStore.EnsureHistoryTable();

            var executedPartials = _historyStore.GetExecutedPartialNames(target.Name);
            var partials = _partialLoader.LoadPartials(target.PartialsDirectory);

            var scriptExecutor = new SqlScriptExecutor(target.ConnectionFactory);

            foreach (var partial in partials)
            {
                if (executedPartials.Contains(partial.Name))
                {
                    continue; // already applied
                }

                var sqlContent = File.ReadAllText(partial.FilePath);
                scriptExecutor.ExecuteScript(sqlContent);
                _historyStore.RecordPartialExecution(target.Name, partial.Name);
            }
        }
    }
}
