using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using Jobbr.ComponentModel.JobStorage;
using Jobbr.ComponentModel.JobStorage.Model;

namespace Jobbr.Server.Storage
{
    /// <summary>
    /// In-memory job storage provider.
    /// </summary>
    public class InMemoryJobStorageProvider : IJobStorageProvider
    {
        private readonly IDictionary<string, Expression<Func<JobTriggerBase, object>>> _triggerOrderByMapping = new Dictionary<string, Expression<Func<JobTriggerBase, object>>>
        {
            { nameof(JobTriggerBase.UserDisplayName), e => e.UserDisplayName },
            { nameof(JobTriggerBase.UserId), e => e.UserId },
            { nameof(JobTriggerBase.Comment), e => e.Comment },
            { nameof(JobTriggerBase.Parameters), e => e.Parameters },
            { nameof(JobTriggerBase.Id), e => e.Id },
            { nameof(JobTriggerBase.JobId), e => e.JobId },
            { nameof(JobTriggerBase.CreatedDateTimeUtc), e => e.CreatedDateTimeUtc }
        };

        private readonly IDictionary<string, Expression<Func<Job, object>>> _jobOrderByMapping = new Dictionary<string, Expression<Func<Job, object>>>
        {
            { nameof(Job.Id), e => e.Id },
            { nameof(Job.Title), e => e.Title },
            { nameof(Job.Type), e => e.Type },
            { nameof(Job.UniqueName), e => e.UniqueName },
            { nameof(Job.CreatedDateTimeUtc), e => e.CreatedDateTimeUtc },
            { nameof(Job.UpdatedDateTimeUtc), e => e.UpdatedDateTimeUtc }
        };

        private readonly IDictionary<string, Expression<Func<JobRun, object>>> _jobRunOrderByMapping = new Dictionary<string, Expression<Func<JobRun, object>>>
        {
            { nameof(JobRun.Id), e => e.Id },
            { nameof(JobRun.ActualStartDateTimeUtc), e => e.ActualStartDateTimeUtc },
            { nameof(JobRun.InstanceParameters), e => e.InstanceParameters },
            { nameof(JobRun.JobParameters), e => e.JobParameters },
            { nameof(JobRun.PlannedStartDateTimeUtc), e => e.PlannedStartDateTimeUtc },
            { nameof(JobRun.ActualEndDateTimeUtc), e => e.ActualEndDateTimeUtc },
            { nameof(JobRun.EstimatedEndDateTimeUtc), e => e.EstimatedEndDateTimeUtc },
            { nameof(JobRun.State), e => e.State },
            { nameof(JobRun.Progress), e => e.Progress }
        };

        // Guards every list and ID counter below. Jobbr reads and writes the storage from the scheduler,
        // the executor and the web API at the same time.
        private readonly object _sync = new();

        private readonly List<JobTriggerBase> _localTriggers = new();
        private readonly List<Job> _localJobs = new();
        private readonly List<JobRun> _localJobRuns = new();

        private long _lastJobId;
        private long _lastTriggerId;
        private long _lastJobRunId;

        /// <summary>
        /// Get job triggers by job ID.
        /// </summary>
        /// <param name="jobId">Job ID.</param>
        /// <param name="page">Page number.</param>
        /// <param name="pageSize">Page size.</param>
        /// <param name="showDeleted">Include deleted job triggers.</param>
        /// <returns>Paged list of job triggers.</returns>
        public PagedResult<JobTriggerBase> GetTriggersByJobId(long jobId, int page = 1, int pageSize = 50, bool showDeleted = false)
        {
            lock (_sync)
            {
                var enumerable = ApplyFilters(null, null, null, _localTriggers.Where(t => t.JobId == jobId && (showDeleted || t.Deleted == false)));

                return ToPagedResult(enumerable.OrderByDescending(t => t.IsActive).ThenBy(t => t.Id), page, pageSize);
            }
        }

        /// <summary>
        /// Get active triggers.
        /// </summary>
        /// <param name="page">Page number.</param>
        /// <param name="pageSize">Page size.</param>
        /// <param name="jobTypeFilter">Job type.</param>
        /// <param name="jobUniqueNameFilter">Job unique name.</param>
        /// <param name="query">Query.</param>
        /// <param name="sort">Sort.</param>
        /// <returns>A paged list result of active triggers.</returns>
        public PagedResult<JobTriggerBase> GetActiveTriggers(int page = 1, int pageSize = 50, string jobTypeFilter = null, string jobUniqueNameFilter = null, string query = null, params string[] sort)
        {
            lock (_sync)
            {
                var deletedJobIds = _localJobs.Where(j => j.Deleted).Select(j => j.Id).ToList();
                var enumerable = ApplyFilters(jobTypeFilter, jobUniqueNameFilter, query, _localTriggers.Where(t => t.IsActive && t.Deleted == false && deletedJobIds.Contains(t.JobId) == false));

                enumerable = sort == null || sort.Length == 0
                    ? enumerable.OrderByDescending(o => o.CreatedDateTimeUtc)
                    : ApplySorting(sort, enumerable, _triggerOrderByMapping);

                return ToPagedResult(enumerable, page, pageSize);
            }
        }

        /// <summary>
        /// Get job runs.
        /// </summary>
        /// <param name="page">Page number.</param>
        /// <param name="pageSize">Page size.</param>
        /// <param name="jobTypeFilter">Job type filter.</param>
        /// <param name="jobUniqueNameFilter">Job unique name filter.</param>
        /// <param name="query">Query.</param>
        /// <param name="showDeleted">Included deleted job runs in the result.</param>
        /// <param name="sort">Sort.</param>
        /// <returns>Paged result of job runs.</returns>
        public PagedResult<JobRun> GetJobRuns(int page = 1, int pageSize = 50, string jobTypeFilter = null, string jobUniqueNameFilter = null, string query = null, bool showDeleted = false, params string[] sort)
        {
            return QueryJobRuns((_, _) => true, page, pageSize, jobTypeFilter, jobUniqueNameFilter, query, showDeleted, sort, o => o.PlannedStartDateTimeUtc);
        }

        /// <summary>
        /// Get job runs by job ID.
        /// </summary>
        /// <param name="jobId">Job ID.</param>
        /// <param name="page">Page number.</param>
        /// <param name="pageSize">Page size.</param>
        /// <param name="showDeleted">Include deleted job runs.</param>
        /// <param name="sort">Sort.</param>
        /// <returns>Paged result of job runs.</returns>
        public PagedResult<JobRun> GetJobRunsByJobId(long jobId, int page = 1, int pageSize = 50, bool showDeleted = false, params string[] sort)
        {
            return QueryJobRuns((jr, _) => jr.Job?.Id == jobId, page, pageSize, null, null, null, showDeleted, sort, o => o.PlannedStartDateTimeUtc);
        }

        /// <summary>
        /// Get job runs by trigger ID.
        /// </summary>
        /// <param name="jobId">Job ID.</param>
        /// <param name="triggerId">Trigger ID.</param>
        /// <param name="page">Page number.</param>
        /// <param name="pageSize">Page size.</param>
        /// <param name="showDeleted">Include deleted job runs in the result.</param>
        /// <param name="sort">Sort.</param>
        /// <returns>Paged result of job runs.</returns>
        public PagedResult<JobRun> GetJobRunsByTriggerId(long jobId, long triggerId, int page = 1, int pageSize = 50, bool showDeleted = false, params string[] sort)
        {
            return QueryJobRuns((jr, _) => jr.Trigger?.Id == triggerId && jr.Job?.Id == jobId, page, pageSize, null, null, null, showDeleted, sort, o => o.PlannedStartDateTimeUtc);
        }

        /// <summary>
        /// Get trigger by ID.
        /// </summary>
        /// <param name="jobId">Job ID.</param>
        /// <param name="triggerId">Trigger ID.</param>
        /// <returns>Found job trigger.</returns>
        public JobTriggerBase GetTriggerById(long jobId, long triggerId)
        {
            lock (_sync)
            {
                return _localTriggers.FirstOrDefault(t => t.Id == triggerId && t.JobId == jobId).Clone();
            }
        }

        /// <summary>
        /// Get last job run by trigger ID.
        /// </summary>
        /// <param name="jobId">Job ID.</param>
        /// <param name="triggerId">Trigger ID.</param>
        /// <param name="utcNow">Current time in UTC.</param>
        /// <returns>Last job run.</returns>
        public JobRun GetLastJobRunByTriggerId(long jobId, long triggerId, DateTime utcNow)
        {
            lock (_sync)
            {
                return _localJobRuns
                    .Where(jr => jr.Trigger?.Id == triggerId && jr.Job?.Id == jobId && jr.Deleted == false && jr.ActualEndDateTimeUtc < utcNow)
                    .OrderByDescending(jr => jr.ActualEndDateTimeUtc)
                    .Select(CloneWithCurrentReferences)
                    .FirstOrDefault();
            }
        }

        /// <summary>
        /// Get next job run by trigger ID.
        /// </summary>
        /// <param name="jobId">Job ID.</param>
        /// <param name="triggerId">Trigger ID.</param>
        /// <param name="utcNow">Current time in UTC.</param>
        /// <returns>Next job run.</returns>
        public JobRun GetNextJobRunByTriggerId(long jobId, long triggerId, DateTime utcNow)
        {
            lock (_sync)
            {
                return _localJobRuns
                    .Where(jr => jr.Trigger?.Id == triggerId && jr.Job?.Id == jobId && jr.Deleted == false && jr.State == JobRunStates.Scheduled && jr.PlannedStartDateTimeUtc >= utcNow)
                    .OrderBy(jr => jr.PlannedStartDateTimeUtc)
                    .Select(CloneWithCurrentReferences)
                    .FirstOrDefault();
            }
        }

        /// <summary>
        /// Get job runs by state.
        /// </summary>
        /// <param name="state">State.</param>
        /// <param name="page">Page number.</param>
        /// <param name="pageSize">Page size.</param>
        /// <param name="jobTypeFilter">Job type filter.</param>
        /// <param name="jobUniqueNameFilter">Job unique name filter.</param>
        /// <param name="query">Query.</param>
        /// <param name="showDeleted">Include deleted job runs in the result.</param>
        /// <param name="sort">Sort.</param>
        /// <returns>Paged result of job runs.</returns>
        public PagedResult<JobRun> GetJobRunsByState(JobRunStates state, int page = 1, int pageSize = 50, string jobTypeFilter = null, string jobUniqueNameFilter = null, string query = null, bool showDeleted = false, params string[] sort)
        {
            return QueryJobRuns((jr, _) => jr.State == state, page, pageSize, jobTypeFilter, jobUniqueNameFilter, query, showDeleted, sort, o => o.PlannedStartDateTimeUtc);
        }

        /// <summary>
        /// Get job runs by states.
        /// </summary>
        /// <param name="states">States.</param>
        /// <param name="page">Page number.</param>
        /// <param name="pageSize">Page size.</param>
        /// <param name="jobTypeFilter">Job type filter.</param>
        /// <param name="jobUniqueNameFilter">Job unique name filter.</param>
        /// <param name="query">Query.</param>
        /// <param name="showDeleted">Include deleted job runs in the result.</param>
        /// <param name="sort">Sort.</param>
        /// <returns>Paged result of job runs.</returns>
        public PagedResult<JobRun> GetJobRunsByStates(JobRunStates[] states, int page = 1, int pageSize = 50, string jobTypeFilter = null, string jobUniqueNameFilter = null, string query = null, bool showDeleted = false, params string[] sort)
        {
            return QueryJobRuns((jr, _) => states.Contains(jr.State), page, pageSize, jobTypeFilter, jobUniqueNameFilter, query, showDeleted, sort, o => o.PlannedStartDateTimeUtc);
        }

        /// <summary>
        /// Get job runs by user ID.
        /// </summary>
        /// <param name="userId">User ID.</param>
        /// <param name="page">Page number.</param>
        /// <param name="pageSize">Page size.</param>
        /// <param name="jobTypeFilter">Job type filter.</param>
        /// <param name="jobUniqueNameFilter">Job unique name filter.</param>
        /// <param name="showDeleted">Include deleted job runs in the result.</param>
        /// <param name="sort">Sort.</param>
        /// <returns>Found job runs as a paged list.</returns>
        public PagedResult<JobRun> GetJobRunsByUserId(string userId, int page = 1, int pageSize = 50, string jobTypeFilter = null, string jobUniqueNameFilter = null, bool showDeleted = false, params string[] sort)
        {
            return QueryJobRuns((_, trigger) => string.Equals(trigger?.UserId, userId, StringComparison.OrdinalIgnoreCase), page, pageSize, jobTypeFilter, jobUniqueNameFilter, null, showDeleted, sort, o => o.Id);
        }

        /// <summary>
        /// Get job runs by user display name.
        /// </summary>
        /// <param name="userDisplayName">User display name.</param>
        /// <param name="page">Page number.</param>
        /// <param name="pageSize">Page size.</param>
        /// <param name="jobTypeFilter">Job type filter.</param>
        /// <param name="jobUniqueNameFilter">Job unique name filter.</param>
        /// <param name="showDeleted">Include deleted job runs in the result.</param>
        /// <param name="sort">Sort.</param>
        /// <returns>Found job runs as a paged result.</returns>
        public PagedResult<JobRun> GetJobRunsByUserDisplayName(string userDisplayName, int page = 1, int pageSize = 50, string jobTypeFilter = null, string jobUniqueNameFilter = null, bool showDeleted = false, params string[] sort)
        {
            return QueryJobRuns((_, trigger) => string.Equals(trigger?.UserDisplayName, userDisplayName, StringComparison.OrdinalIgnoreCase), page, pageSize, jobTypeFilter, jobUniqueNameFilter, null, showDeleted, sort, o => o.Id);
        }

        /// <summary>
        /// Search jobs.
        /// </summary>
        /// <param name="page">Page number.</param>
        /// <param name="pageSize">Page size.</param>
        /// <param name="jobTypeFilter">Job type filter.</param>
        /// <param name="jobUniqueNameFilter">Job unique name filter.</param>
        /// <param name="query">Query.</param>
        /// <param name="showDeleted">Include deleted jobs.</param>
        /// <param name="sort">Sort.</param>
        /// <returns>Found jobs as a paged result.</returns>
        public PagedResult<Job> GetJobs(int page = 1, int pageSize = 50, string jobTypeFilter = null, string jobUniqueNameFilter = null, string query = null, bool showDeleted = false, params string[] sort)
        {
            lock (_sync)
            {
                var enumerable = ApplyFilters(jobTypeFilter, jobUniqueNameFilter, query, _localJobs.Where(j => showDeleted || j.Deleted == false));

                enumerable = sort == null || sort.Length == 0
                    ? enumerable.OrderByDescending(o => o.CreatedDateTimeUtc)
                    : ApplySorting(sort, enumerable, _jobOrderByMapping);

                return ToPagedResult(enumerable, page, pageSize);
            }
        }

        /// <summary>
        /// Get by job ID.
        /// </summary>
        /// <param name="id">Job ID.</param>
        /// <returns>The job.</returns>
        public Job GetJobById(long id)
        {
            lock (_sync)
            {
                return _localJobs.FirstOrDefault(j => j.Id == id).Clone();
            }
        }

        /// <summary>
        /// Get job by unique name.
        /// </summary>
        /// <param name="identifier">Unique name.</param>
        /// <returns>The found job.</returns>
        public Job GetJobByUniqueName(string identifier)
        {
            lock (_sync)
            {
                return _localJobs.FirstOrDefault(j => string.Equals(j.UniqueName, identifier, StringComparison.OrdinalIgnoreCase)).Clone();
            }
        }

        /// <summary>
        /// Get job run by job run ID.
        /// </summary>
        /// <param name="id">Job run ID.</param>
        /// <returns>Found job run or null.</returns>
        public JobRun GetJobRunById(long id)
        {
            lock (_sync)
            {
                return CloneWithCurrentReferences(_localJobRuns.FirstOrDefault(j => j.Id == id));
            }
        }

        /// <summary>
        /// Add job.
        /// </summary>
        /// <param name="job">Job to add.</param>
        public void AddJob(Job job)
        {
            lock (_sync)
            {
                job.Id = ++_lastJobId;
                job.CreatedDateTimeUtc ??= DateTime.UtcNow;
                _localJobs.Add(job);
            }
        }

        /// <summary>
        /// Add recurring trigger.
        /// </summary>
        /// <param name="jobId">Job ID.</param>
        /// <param name="trigger">Trigger to add.</param>
        public void AddTrigger(long jobId, RecurringTrigger trigger)
        {
            AddTriggerInternal(jobId, trigger);
        }

        /// <summary>
        /// Add instant trigger.
        /// </summary>
        /// <param name="jobId">Job ID.</param>
        /// <param name="trigger">Trigger to add.</param>
        public void AddTrigger(long jobId, InstantTrigger trigger)
        {
            AddTriggerInternal(jobId, trigger);
        }

        /// <summary>
        /// Add scheduled trigger.
        /// </summary>
        /// <param name="jobId">Job ID.</param>
        /// <param name="trigger">Trigger to add.</param>
        public void AddTrigger(long jobId, ScheduledTrigger trigger)
        {
            AddTriggerInternal(jobId, trigger);
        }

        /// <summary>
        /// Add job run.
        /// </summary>
        /// <param name="jobRun">Job run to add.</param>
        public void AddJobRun(JobRun jobRun)
        {
            lock (_sync)
            {
                jobRun.Id = ++_lastJobRunId;
                _localJobRuns.Add(jobRun);
            }
        }

        /// <summary>
        /// Disable trigger.
        /// </summary>
        /// <param name="jobId">Job ID.</param>
        /// <param name="triggerId">Trigger ID.</param>
        public void DisableTrigger(long jobId, long triggerId)
        {
            lock (_sync)
            {
                _localTriggers.Single(t => t.Id == triggerId && t.JobId == jobId).IsActive = false;
            }
        }

        /// <summary>
        /// Enable trigger.
        /// </summary>
        /// <param name="jobId">Job ID.</param>
        /// <param name="triggerId">Trigger ID.</param>
        public void EnableTrigger(long jobId, long triggerId)
        {
            lock (_sync)
            {
                _localTriggers.Single(t => t.Id == triggerId && t.JobId == jobId).IsActive = true;
            }
        }

        /// <summary>
        /// Delete trigger. Unimplemented.
        /// </summary>
        /// <param name="jobId">Job ID.</param>
        /// <param name="triggerId">Trigger ID.</param>
        /// <exception cref="NotImplementedException">Throws always.</exception>
        public void DeleteTrigger(long jobId, long triggerId)
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// Delete job. Unimplemented.
        /// </summary>
        /// <param name="jobId">Job ID.</param>
        /// <exception cref="NotImplementedException">Throws always.</exception>
        public void DeleteJob(long jobId)
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// Update job run.
        /// </summary>
        /// <param name="jobRun">New job run data.</param>
        public void Update(JobRun jobRun)
        {
            lock (_sync)
            {
                Upsert(_localJobRuns, jobRun, jobRun.Id, jr => jr.Id, ref _lastJobRunId);
            }
        }

        /// <summary>
        /// Update job run progress.
        /// </summary>
        /// <param name="jobRunId">Job run ID.</param>
        /// <param name="progress">Job run progress.</param>
        public void UpdateProgress(long jobRunId, double? progress)
        {
            lock (_sync)
            {
                _localJobRuns.First(p => p.Id == jobRunId).Progress = progress;
            }
        }

        /// <summary>
        /// Apply retention. Unimplemented.
        /// </summary>
        /// <param name="date">Offset.</param>
        /// <exception cref="NotImplementedException">Throws always.</exception>
        public void ApplyRetention(DateTimeOffset date)
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// Update job.
        /// </summary>
        /// <param name="job">New job information.</param>
        public void Update(Job job)
        {
            lock (_sync)
            {
                job.UpdatedDateTimeUtc = DateTime.UtcNow;
                Upsert(_localJobs, job, job.Id, j => j.Id, ref _lastJobId);
            }
        }

        /// <summary>
        /// Update an instant trigger.
        /// </summary>
        /// <param name="jobId">Job ID.</param>
        /// <param name="trigger">Trigger to update.</param>
        public void Update(long jobId, InstantTrigger trigger)
        {
            UpdateTriggerInternal(trigger);
        }

        /// <summary>
        /// Update a scheduled trigger.
        /// </summary>
        /// <param name="jobId">Job ID.</param>
        /// <param name="trigger">Trigger to update.</param>
        public void Update(long jobId, ScheduledTrigger trigger)
        {
            UpdateTriggerInternal(trigger);
        }

        /// <summary>
        /// Update a recurring trigger.
        /// </summary>
        /// <param name="jobId">Job ID.</param>
        /// <param name="trigger">Trigger to update.</param>
        public void Update(long jobId, RecurringTrigger trigger)
        {
            UpdateTriggerInternal(trigger);
        }

        /// <summary>
        /// If in-memory provider is available.
        /// </summary>
        /// <returns>If available.</returns>
        public bool IsAvailable()
        {
            return true;
        }

        /// <summary>
        /// Get jobs count in storage.
        /// </summary>
        /// <returns>Jobs count.</returns>
        public long GetJobsCount()
        {
            lock (_sync)
            {
                return _localJobs.Count(j => j.Deleted == false);
            }
        }

        // Replaces the entry at its position, so concurrent readers never see it missing. Unknown IDs get
        // added, and the ID counter moves past them, so a later Add doesn't hand out the same ID again.
        private static void Upsert<T>(List<T> items, T item, long id, Func<T, long> getId, ref long lastId)
        {
            var index = items.FindIndex(i => getId(i) == id);

            if (index >= 0)
            {
                items[index] = item;
            }
            else
            {
                items.Add(item);
                lastId = Math.Max(lastId, id);
            }
        }

        private static PagedResult<T> ToPagedResult<T>(IEnumerable<T> sorted, int page, int pageSize, Func<T, T> clone = null)
        {
            var all = sorted.ToList();

            return new PagedResult<T>
            {
                Page = page,
                PageSize = pageSize,
                Items = all.Skip((page - 1) * pageSize).Take(pageSize).Select(clone ?? (item => item.Clone())).ToList(),
                TotalItems = all.Count,
            };
        }

        private static bool ContainsText(string value, string query)
        {
            return value != null && value.Contains(query, StringComparison.OrdinalIgnoreCase);
        }

        private JobRun CloneWithCurrentReferences(JobRun jobRun)
        {
            return new CurrentReferences(_localJobs, _localTriggers).Clone(jobRun);
        }

        private void AddTriggerInternal(long jobId, JobTriggerBase trigger)
        {
            lock (_sync)
            {
                trigger.Id = ++_lastTriggerId;
                trigger.JobId = jobId;

                // InstantTrigger delays and the dashboard's trigger list rely on the creation time.
                if (trigger.CreatedDateTimeUtc == default)
                {
                    trigger.CreatedDateTimeUtc = DateTime.UtcNow;
                }

                _localTriggers.Add(trigger);
            }
        }

        private void UpdateTriggerInternal(JobTriggerBase trigger)
        {
            lock (_sync)
            {
                Upsert(_localTriggers, trigger, trigger.Id, t => t.Id, ref _lastTriggerId);
            }
        }

        // The predicate gets the current trigger of the run, see CurrentReferences.
        private PagedResult<JobRun> QueryJobRuns(Func<JobRun, JobTriggerBase, bool> predicate, int page, int pageSize, string jobTypeFilter, string jobUniqueNameFilter, string query, bool showDeleted, string[] sort, Func<JobRun, object> defaultOrderDescending)
        {
            lock (_sync)
            {
                var references = new CurrentReferences(_localJobs, _localTriggers);
                var enumerable = _localJobRuns.Where(jr => (showDeleted || jr.Deleted == false) && predicate(jr, references.TriggerOf(jr)));
                enumerable = ApplyFilters(jobTypeFilter, jobUniqueNameFilter, query, enumerable, references.JobOf);

                enumerable = sort == null || sort.Length == 0
                    ? enumerable.OrderByDescending(defaultOrderDescending)
                    : ApplySorting(sort, enumerable, _jobRunOrderByMapping);

                return ToPagedResult(enumerable, page, pageSize, references.Clone);
            }
        }

        private IEnumerable<JobTriggerBase> ApplyFilters(string jobTypeFilter, string jobUniqueNameFilter, string query, IEnumerable<JobTriggerBase> enumerable)
        {
            if (string.IsNullOrWhiteSpace(jobTypeFilter) == false)
            {
                var jobIds = _localJobs.Where(p => string.Equals(p.Type, jobTypeFilter, StringComparison.OrdinalIgnoreCase)).Select(s => s.Id).ToList();

                enumerable = enumerable.Where(p => jobIds.Contains(p.JobId));
            }

            if (string.IsNullOrWhiteSpace(jobUniqueNameFilter) == false)
            {
                var jobIds = _localJobs.Where(p => string.Equals(p.UniqueName, jobUniqueNameFilter, StringComparison.OrdinalIgnoreCase)).Select(s => s.Id).ToList();

                enumerable = enumerable.Where(p => jobIds.Contains(p.JobId));
            }

            // Searches the trigger's job, like MsSql.
            if (string.IsNullOrWhiteSpace(query) == false)
            {
                var jobIds = _localJobs.Where(p => ContainsText(p.UniqueName, query) || ContainsText(p.Type, query) || ContainsText(p.Title, query)).Select(s => s.Id).ToList();

                enumerable = enumerable.Where(p => jobIds.Contains(p.JobId));
            }

            return enumerable;
        }

        private static IEnumerable<Job> ApplyFilters(string jobTypeFilter, string jobUniqueNameFilter, string query, IEnumerable<Job> enumerable)
        {
            if (string.IsNullOrWhiteSpace(jobTypeFilter) == false)
            {
                enumerable = enumerable.Where(p => string.Equals(p.Type, jobTypeFilter, StringComparison.OrdinalIgnoreCase));
            }

            if (string.IsNullOrWhiteSpace(jobUniqueNameFilter) == false)
            {
                enumerable = enumerable.Where(p => string.Equals(p.UniqueName, jobUniqueNameFilter, StringComparison.OrdinalIgnoreCase));
            }

            if (string.IsNullOrWhiteSpace(query) == false)
            {
                enumerable = enumerable.Where(p => ContainsText(p.Parameters, query) || ContainsText(p.Title, query) || ContainsText(p.Type, query) || ContainsText(p.UniqueName, query));
            }

            return enumerable;
        }

        private static IEnumerable<JobRun> ApplyFilters(string jobTypeFilter, string jobUniqueNameFilter, string query, IEnumerable<JobRun> enumerable, Func<JobRun, Job> jobOf)
        {
            if (string.IsNullOrWhiteSpace(jobTypeFilter) == false)
            {
                enumerable = enumerable.Where(p => string.Equals(jobOf(p)?.Type, jobTypeFilter, StringComparison.OrdinalIgnoreCase));
            }

            if (string.IsNullOrWhiteSpace(jobUniqueNameFilter) == false)
            {
                enumerable = enumerable.Where(p => string.Equals(jobOf(p)?.UniqueName, jobUniqueNameFilter, StringComparison.OrdinalIgnoreCase));
            }

            if (string.IsNullOrWhiteSpace(query) == false)
            {
                enumerable = enumerable.Where(p => ContainsText(p.InstanceParameters, query) || ContainsText(p.JobParameters, query) || ContainsText(jobOf(p)?.Title, query) || ContainsText(jobOf(p)?.Type, query) || ContainsText(jobOf(p)?.UniqueName, query));
            }

            return enumerable;
        }

        private static IEnumerable<T> ApplySorting<T>(string[] sort, IEnumerable<T> enumerable, IDictionary<string, Expression<Func<T, object>>> mapping)
        {
            IOrderedEnumerable<T> ordered = null;

            foreach (var sortProperty in sort)
            {
                var propertyName = sortProperty;
                bool ascending = true;

                if (propertyName.StartsWith("-"))
                {
                    propertyName = propertyName.TrimStart('-');
                    @ascending = false;
                }

                Expression<Func<T, object>> expression;

                // Unknown properties are skipped, so the first known one has to start the ordering.
                if (mapping.TryGetValue(propertyName, out expression) == false)
                {
                    continue;
                }

                var compiled = expression.Compile();

                if (ordered == null)
                {
                    ordered = @ascending ? enumerable.OrderBy(compiled) : enumerable.OrderByDescending(compiled);
                }
                else
                {
                    ordered = @ascending ? ordered.ThenBy(compiled) : ordered.ThenByDescending(compiled);
                }
            }

            return ordered ?? enumerable;
        }

        // A run only holds a snapshot of its trigger and job, so an edited trigger would still show its old
        // definition. MsSql joins the current rows instead, this does the same with the stored objects.
        // Only the returned runs get cloned, queries filter on the stored objects.
        private sealed class CurrentReferences
        {
            private readonly Dictionary<long, Job> _jobs;
            private readonly Dictionary<long, JobTriggerBase> _triggers;

            public CurrentReferences(IEnumerable<Job> jobs, IEnumerable<JobTriggerBase> triggers)
            {
                _jobs = jobs.ToDictionary(j => j.Id);
                _triggers = triggers.ToDictionary(t => t.Id);
            }

            public Job JobOf(JobRun jobRun)
            {
                return jobRun.Job != null && _jobs.TryGetValue(jobRun.Job.Id, out var job) ? job : jobRun.Job;
            }

            public JobTriggerBase TriggerOf(JobRun jobRun)
            {
                return jobRun.Trigger != null && _triggers.TryGetValue(jobRun.Trigger.Id, out var trigger) ? trigger : jobRun.Trigger;
            }

            public JobRun Clone(JobRun jobRun)
            {
                if (jobRun == null)
                {
                    return null;
                }

                var clone = jobRun.Clone();
                clone.Job = JobOf(jobRun).Clone();
                clone.Trigger = TriggerOf(jobRun).Clone();

                return clone;
            }
        }
    }
}
