using System;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Jobbr.ComponentModel.JobStorage;
using Jobbr.ComponentModel.JobStorage.Model;
using Jobbr.Server.Storage;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;

namespace Jobbr.Server.UnitTests.Storage
{
    [TestClass]
    public class InMemoryJobStorageProviderTests
    {
        private readonly IJobStorageProvider _provider;

        public InMemoryJobStorageProviderTests()
        {
            _provider = new InMemoryJobStorageProvider();
        }

        [TestMethod]
        public void AddJob_ShouldSetId()
        {
            // Arrange
            var jobs = Enumerable.Range(0, 4).Select(_ => new Job()).ToList();

            // Act
            jobs.ForEach(job => _provider.AddJob(job));

            // Assert
            jobs.ShouldAllBe(job => job.Id != 0);
            jobs.Select(job => job.Id).ShouldBeUnique();
            _provider.GetJobsCount().ShouldBe(jobs.Count);
        }

        [Ignore("Job.UniqueName initiates that the name must be unique. However, this is currently not enforced in any way.")]
        [TestMethod]
        public void AddJob_NonUniqueName_ShouldThrow()
        {
            // Arrange
            var identifier = "my-unique-identifier";
            _provider.AddJob(new Job { UniqueName = identifier });
            var job = new Job { UniqueName = identifier };

            // Act & Assert
            Should.Throw<DuplicateNameException>(() => _provider.AddJob(job));
        }

        [TestMethod]
        public void AddTrigger_RecurringTrigger_ShouldSetIdAndJobId()
        {
            // Arrange
            var jobId = 1;
            var trigger = new RecurringTrigger();

            // Act
            _provider.AddTrigger(jobId, trigger);

            // Assert
            trigger.JobId.ShouldBe(jobId);
            trigger.Id.ShouldBe(1);
        }

        [TestMethod]
        public void AddTrigger_InstantTrigger_ShouldSetIdAndJobId()
        {
            // Arrange
            var jobId = 1;
            var trigger = new InstantTrigger();

            // Act
            _provider.AddTrigger(jobId, trigger);

            // Assert
            trigger.JobId.ShouldBe(jobId);
            trigger.Id.ShouldBe(1);
        }

        [TestMethod]
        public void AddTrigger_ScheduledTrigger_ShouldSetIdAndJobId()
        {
            // Arrange
            var jobId = 1;
            var trigger = new ScheduledTrigger();

            // Act
            _provider.AddTrigger(jobId, trigger);

            // Assert
            trigger.JobId.ShouldBe(jobId);
            trigger.Id.ShouldBe(1);
        }

        [TestMethod]
        public void AddJobRun_ShouldSetId()
        {
            // Arrange
            var jobRun1 = new JobRun();
            var jobRun2 = new JobRun();

            // Act
            _provider.AddJobRun(jobRun1);
            _provider.AddJobRun(jobRun2);

            // Assert
            jobRun1.Id.ShouldBe(1);
            jobRun2.Id.ShouldBe(2);
        }

        [TestMethod]
        public void GetJobById_ShouldReturnClone()
        {
            // Arrange
            var job = new Job();
            _provider.AddJob(job);

            // Act
            var result = _provider.GetJobById(job.Id);

            // Assert
            result.ShouldNotBeNull().ShouldNotBe(job);
        }

        [TestMethod]
        public void GetJobByUniqueName_ShouldReturnClone()
        {
            // Arrange
            var identifier = "my-unique-identifier";
            var job = new Job { UniqueName = identifier };
            _provider.AddJob(job);

            // Act
            var result = _provider.GetJobByUniqueName(identifier);

            // Assert
            result.ShouldNotBeNull().ShouldNotBe(job);
            result.UniqueName.ShouldBe(identifier);
        }

        [TestMethod]
        public void GetTriggerById_ShouldReturnClone()
        {
            // Arrange
            var jobId = 1;
            var trigger = new RecurringTrigger();
            _provider.AddTrigger(jobId, trigger);

            // Act
            var result = _provider.GetTriggerById(jobId, trigger.Id);

            // Assert
            result.ShouldNotBeNull().ShouldNotBe(trigger);
            result.ShouldBeOfType<RecurringTrigger>();
            result.JobId.ShouldBe(jobId);
        }

        [TestMethod]
        public void GetJobRunById_ShouldReturnClone()
        {
            // Arrange
            var jobRun = new JobRun();
            _provider.AddJobRun(jobRun);

            // Act
            var result = _provider.GetJobRunById(jobRun.Id);

            // Assert
            result.ShouldNotBeNull().ShouldNotBe(jobRun);
        }

        [TestMethod]
        public void DisableTrigger_ShouldSetIsActive()
        {
            // Arrange
            var jobId = 1;
            var trigger = new RecurringTrigger { IsActive = true };
            _provider.AddTrigger(jobId, trigger);

            // Act
            _provider.DisableTrigger(jobId, trigger.Id);

            // Assert
            trigger.IsActive.ShouldBeFalse();
        }

        [TestMethod]
        public void DisableTrigger_BadId_ShouldThrow()
        {
            // Arrange
            var jobId = 1;
            var trigger = new RecurringTrigger { IsActive = true };
            _provider.AddTrigger(jobId, trigger);

            // Act & Assert
            Should.Throw<InvalidOperationException>(() => _provider.DisableTrigger(jobId, trigger.Id + 1));
        }

        [TestMethod]
        public void EnableTrigger_ShouldSetIsActive()
        {
            // Arrange
            var jobId = 1;
            var trigger = new RecurringTrigger { IsActive = false };
            _provider.AddTrigger(jobId, trigger);

            // Act
            _provider.EnableTrigger(jobId, trigger.Id);

            // Assert
            trigger.IsActive.ShouldBeTrue();
        }

        [TestMethod]
        public void EnableTrigger_BadId_ShouldThrow()
        {
            // Arrange
            var jobId = 1;
            var trigger = new RecurringTrigger { IsActive = false };
            _provider.AddTrigger(jobId, trigger);

            // Act & Assert
            Should.Throw<InvalidOperationException>(() => _provider.EnableTrigger(jobId, trigger.Id + 1));
        }

        [TestMethod]
        public void Update_Job_ShouldReplaceExisting()
        {
            // Arrange
            var job = new Job();
            _provider.AddJob(job);

            var jobUpdate = new Job { Id = job.Id };
            var identifier = "my-unique-identifier";
            jobUpdate.UniqueName = identifier;
            var jobCount = _provider.GetJobsCount();

            // Act
            _provider.Update(jobUpdate);

            // Assert
            _provider.GetJobsCount().ShouldBe(jobCount);
            job = _provider.GetJobById(job.Id);
            job.UniqueName.ShouldBe(jobUpdate.UniqueName);
        }

        [Ignore("The AddJob() method generates the Job.Id values.\nThe Update() method behaves like an upsert but does not generate any Job.Id values.\n" +
            "Therefore, adding a Job with a custom Job.Id can cause unknown behavior.\nHowever, the Update() method neither provides a valid Job.Id nor throws an acording error")]
        [TestMethod]
        public void Update_NewJob_ShouldSetIdOrThrow()
        {
            // Arrange
            var job = new Job { Id = 4 };

            // Act
            _provider.Update(job);

            // Assert
            job.Id.ShouldBe(1); // or throw...
        }

        [TestMethod]
        public void Update_JobRun_ShouldReplaceExisting()
        {
            // Arrange
            var jobRun = new JobRun();
            _provider.AddJobRun(jobRun);

            var jobRunUpdate = new JobRun { Id = jobRun.Id };
            var jobParameters = "{ key: 2, value: \"test\"}";
            jobRunUpdate.JobParameters = jobParameters;

            // Act
            _provider.Update(jobRunUpdate);

            // Assert
            jobRun = _provider.GetJobRunById(jobRun.Id);
            jobRun.JobParameters.ShouldBe(jobRunUpdate.JobParameters);
        }

        [Ignore("The AddJobRun() method generates the JobRun.Id values.\nThe Update() method behaves like an upsert but does not generate any JobRun.Id values.\n" +
                "Therefore, adding a JobRun with a custom JobRun.Id can cause unknown behavior.\nHowever, the Update() method neither provides a valid JobRun.Id nor throws an acording error")]
        [TestMethod]
        public void Update_NewJobRun_ShouldSetIdOrThrow()
        {
            // Arrange
            var jobRun = new JobRun { Id = 4 };

            // Act
            _provider.Update(jobRun);

            // Assert
            jobRun.Id.ShouldBe(1);
        }

        [TestMethod]
        public void UpdateProgress_ShouldSetProgress()
        {
            // Arrange
            var jobRun = new JobRun { Progress = 1 };
            _provider.AddJobRun(jobRun);

            // Act
            _provider.UpdateProgress(jobRun.Id, 2);

            // Assert
            jobRun.Progress.ShouldBe(2);
        }

        [TestMethod]
        public void UpdateProgress_NotFound_ShouldThrow()
        {
            // Act & Assert
            Should.Throw<InvalidOperationException>(() => _provider.UpdateProgress(2, 2));
        }

        [TestMethod]
        public void IsAvailable_ShouldReturnTrue()
        {
            // Act
            var result = _provider.IsAvailable();

            // Assert
            result.ShouldBeTrue();
        }

        [TestMethod]
        public void GetJobsCount_ShouldReturnCount()
        {
            // Arrange
            var jobs = Enumerable.Range(0, 4).Select(_ => new Job()).ToList();
            jobs.ForEach(job => _provider.AddJob(job));

            _provider.Update(new Job { Id = 2 }); // Update an existing job -> count remains the same
            _provider.Update(new Job { Id = 128 }); // Update a new job -> count increases

            // Act
            var result = _provider.GetJobsCount();

            // Assert
            result.ShouldBe(jobs.Count + 1);
        }

        [TestMethod]
        public void GetJobs_DefaultSearch_ShouldReturnsPagedList()
        {
            // Arrange
            var jobs = Enumerable.Range(0, 127).Select(_ => new Job()).ToList();
            jobs.ForEach(job => _provider.AddJob(job));

            // Act
            var result = _provider.GetJobs();

            // Assert
            result.Items.Count.ShouldBe(50);
            result.TotalItems.ShouldBe(jobs.Count);
            result.Items.Select(job => job.Id).ShouldBeSubsetOf(jobs.Select(job => job.Id));
        }

        [TestMethod]
        public void GetJobs_UniqueNameFilter_ShouldReturnsPagedList()
        {
            // Arrange
            var jobs = Enumerable.Range(0, 127).Select(x => new Job { UniqueName = $"unique-name-{x}" }).ToList();
            jobs.ForEach(job => _provider.AddJob(job));

            // Act
            var result = _provider.GetJobs(jobUniqueNameFilter: "unique-name-4");

            // Assert
            result.Items.Count.ShouldBe(1);
            result.TotalItems.ShouldBe(1);
        }

        [TestMethod]
        public void GetJobRunsByUserId_ShouldReturnPagedList()
        {
            // Arrange
            var userId = "Test User";
            var jobRuns = Enumerable.Range(0, 127).Select(_ => new JobRun { Trigger = new InstantTrigger { UserId = userId } }).ToList();
            var otherJobRuns = Enumerable.Range(0, 127).Select(_ => new JobRun { Trigger = new RecurringTrigger() }).ToList();
            jobRuns.ForEach(jobRun => _provider.AddJobRun(jobRun));
            otherJobRuns.ForEach(jobRun => _provider.AddJobRun(jobRun));

            // Act
            var result = _provider.GetJobRunsByUserId(userId);

            // Assert
            result.ShouldNotBeNull();
            result.Items.Count.ShouldBe(50);
            result.TotalItems.ShouldBe(jobRuns.Count);
        }

        [TestMethod]
        public void GetJobRunsByStates_ShouldReturnPagedList()
        {
            // Arrange
            var allStates = Enum.GetValues<JobRunStates>();
            var jobRuns = Enumerable.Range(0, 127).Select(x => new JobRun { State = allStates[x % allStates.Length] }).ToList();
            jobRuns.ForEach(jobRun => _provider.AddJobRun(jobRun));
            var states = new[] { JobRunStates.Initializing, JobRunStates.Preparing, JobRunStates.Connected };
            var statesCount = jobRuns.Count(jobRun => states.Contains(jobRun.State));

            // Act
            var result = _provider.GetJobRunsByStates(states);

            // Assert
            result.TotalItems.ShouldBe(statesCount);
            result.Items.ShouldAllBe(item => states.Contains(item.State));
        }

        [TestMethod]
        public void AddJob_ConcurrentAdds_ShouldHandOutUniqueIds()
        {
            // Arrange
            var jobs = Enumerable.Range(0, 1000).Select(_ => new Job()).ToList();
            var jobRuns = Enumerable.Range(0, 1000).Select(_ => new JobRun { Trigger = new InstantTrigger() }).ToList();

            // Act
            Parallel.For(0, jobs.Count, i =>
            {
                _provider.AddJob(jobs[i]);
                _provider.AddJobRun(jobRuns[i]);
                _provider.GetJobs(pageSize: 10);
                _provider.GetJobRuns(pageSize: 10);
            });

            // Assert
            jobs.Select(job => job.Id).ShouldBeUnique();
            jobRuns.Select(jobRun => jobRun.Id).ShouldBeUnique();
            _provider.GetJobsCount().ShouldBe(jobs.Count);
            _provider.GetJobRuns().TotalItems.ShouldBe(jobRuns.Count);
        }

        [TestMethod]
        public void AddJob_AfterUpdateWithUnknownId_ShouldNotReuseId()
        {
            // Arrange
            _provider.Update(new Job { Id = 5 });
            var job = new Job();

            // Act
            _provider.AddJob(job);

            // Assert
            job.Id.ShouldBe(6);
        }

        [TestMethod]
        public void AddJob_ShouldSetCreatedDateTimeUtc()
        {
            // Arrange
            var job = new Job();

            // Act
            _provider.AddJob(job);

            // Assert
            job.CreatedDateTimeUtc.ShouldNotBeNull().ShouldBe(DateTime.UtcNow, TimeSpan.FromMinutes(1));
        }

        [TestMethod]
        public void AddTrigger_ShouldSetCreatedDateTimeUtc()
        {
            // Arrange
            var trigger = new InstantTrigger { DelayedMinutes = 5 };

            // Act
            _provider.AddTrigger(1, trigger);

            // Assert
            trigger.CreatedDateTimeUtc.ShouldBe(DateTime.UtcNow, TimeSpan.FromMinutes(1));
        }

        [TestMethod]
        public void AddTrigger_WithCreatedDateTimeUtc_ShouldKeepIt()
        {
            // Arrange
            var created = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var trigger = new ScheduledTrigger { CreatedDateTimeUtc = created };

            // Act
            _provider.AddTrigger(1, trigger);

            // Assert
            trigger.CreatedDateTimeUtc.ShouldBe(created);
        }

        [TestMethod]
        public void GetJobRunById_UnknownId_ShouldReturnNull()
        {
            // Act
            var result = _provider.GetJobRunById(42);

            // Assert
            result.ShouldBeNull();
        }

        [TestMethod]
        public void GetJobRunsByJobId_ShouldOnlyReturnRunsOfTheJob()
        {
            // Arrange
            var job = new Job();
            var otherJob = new Job();
            _provider.AddJob(job);
            _provider.AddJob(otherJob);
            Enumerable.Range(0, 3).ToList().ForEach(_ => _provider.AddJobRun(new JobRun { Job = job }));
            Enumerable.Range(0, 5).ToList().ForEach(_ => _provider.AddJobRun(new JobRun { Job = otherJob }));

            // Act
            var result = _provider.GetJobRunsByJobId((int)job.Id);

            // Assert
            result.TotalItems.ShouldBe(3);
            result.Items.ShouldAllBe(jobRun => jobRun.Job.Id == job.Id);
        }

        [TestMethod]
        public void GetJobRunsByJobId_DeletedRuns_ShouldOnlyBeReturnedWithShowDeleted()
        {
            // Arrange
            var job = new Job();
            _provider.AddJob(job);
            _provider.AddJobRun(new JobRun { Job = job });
            _provider.AddJobRun(new JobRun { Job = job, Deleted = true });

            // Act
            var withoutDeleted = _provider.GetJobRunsByJobId((int)job.Id);
            var withDeleted = _provider.GetJobRunsByJobId((int)job.Id, showDeleted: true);

            // Assert
            withoutDeleted.TotalItems.ShouldBe(1);
            withoutDeleted.Items.ShouldAllBe(jobRun => jobRun.Deleted == false);
            withDeleted.TotalItems.ShouldBe(2);
        }

        [TestMethod]
        public void GetJobRuns_SecondPage_ShouldBeSortedBeforePaging()
        {
            // Arrange
            var start = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var jobRuns = Enumerable.Range(0, 30).Select(x => new JobRun { PlannedStartDateTimeUtc = start.AddMinutes(x) }).ToList();
            jobRuns.ForEach(jobRun => _provider.AddJobRun(jobRun));

            // Act
            var firstPage = _provider.GetJobRuns(page: 1, pageSize: 10);
            var secondPage = _provider.GetJobRuns(page: 2, pageSize: 10, sort: nameof(JobRun.PlannedStartDateTimeUtc));

            // Assert
            firstPage.Items.Select(jobRun => jobRun.PlannedStartDateTimeUtc).ShouldBe(Enumerable.Range(20, 10).Reverse().Select(x => start.AddMinutes(x)));
            secondPage.Items.Select(jobRun => jobRun.PlannedStartDateTimeUtc).ShouldBe(Enumerable.Range(10, 10).Select(x => start.AddMinutes(x)));
        }

        [TestMethod]
        public void GetActiveTriggers_JobUniqueNameFilter_ShouldReturnTriggersOfTheJob()
        {
            // Arrange
            var job = new Job { UniqueName = "my-job", Type = "my-type" };
            var otherJob = new Job { UniqueName = "other-job", Type = "my-type" };
            _provider.AddJob(job);
            _provider.AddJob(otherJob);
            _provider.AddTrigger(job.Id, new InstantTrigger { IsActive = true });
            _provider.AddTrigger(otherJob.Id, new InstantTrigger { IsActive = true });

            // Act
            var result = _provider.GetActiveTriggers(jobUniqueNameFilter: "my-job");

            // Assert
            result.TotalItems.ShouldBe(1);
            result.Items.ShouldAllBe(trigger => trigger.JobId == job.Id);
        }

        [TestMethod]
        public void GetNextJobRunByTriggerId_ShouldReturnEarliestScheduledRun()
        {
            // Arrange
            var now = DateTime.UtcNow;
            var trigger = new InstantTrigger();
            _provider.AddTrigger(1, trigger);
            var job = new Job { Id = 1 };
            _provider.AddJobRun(new JobRun { Job = job, Trigger = trigger, State = JobRunStates.Scheduled, PlannedStartDateTimeUtc = now.AddHours(2) });
            _provider.AddJobRun(new JobRun { Job = job, Trigger = trigger, State = JobRunStates.Scheduled, PlannedStartDateTimeUtc = now.AddHours(1) });
            _provider.AddJobRun(new JobRun { Job = job, Trigger = trigger, State = JobRunStates.Completed, PlannedStartDateTimeUtc = now.AddMinutes(30) });

            // Act
            var result = _provider.GetNextJobRunByTriggerId(1, trigger.Id, now);

            // Assert
            result.ShouldNotBeNull().PlannedStartDateTimeUtc.ShouldBe(now.AddHours(1));
        }

        [TestMethod]
        public void Update_JobRun_ShouldKeepIdsUnique()
        {
            // Arrange
            var jobRuns = Enumerable.Range(0, 3).Select(_ => new JobRun()).ToList();
            jobRuns.ForEach(jobRun => _provider.AddJobRun(jobRun));

            // Act
            _provider.Update(new JobRun { Id = jobRuns[0].Id, Progress = 50 });
            var jobRun = new JobRun();
            _provider.AddJobRun(jobRun);

            // Assert
            jobRun.Id.ShouldBe(4);
            _provider.GetJobRuns().TotalItems.ShouldBe(4);
        }

        [TestMethod]
        public void TriggerLookups_WithOtherJobId_ShouldNotFindTheTrigger()
        {
            // Arrange
            var job = new Job { UniqueName = "my-job" };
            var otherJob = new Job { UniqueName = "other-job" };
            _provider.AddJob(job);
            _provider.AddJob(otherJob);
            var trigger = new ScheduledTrigger { IsActive = true, StartDateTimeUtc = DateTime.UtcNow.AddHours(1) };
            _provider.AddTrigger(otherJob.Id, trigger);
            _provider.AddJobRun(new JobRun { Job = new Job { Id = otherJob.Id }, Trigger = new ScheduledTrigger { Id = trigger.Id }, State = JobRunStates.Scheduled, PlannedStartDateTimeUtc = DateTime.UtcNow.AddHours(1) });

            // Act & Assert
            _provider.GetTriggerById(job.Id, trigger.Id).ShouldBeNull();
            _provider.GetNextJobRunByTriggerId(job.Id, trigger.Id, DateTime.UtcNow).ShouldBeNull();
            _provider.GetJobRunsByTriggerId(job.Id, trigger.Id).TotalItems.ShouldBe(0);
            Should.Throw<InvalidOperationException>(() => _provider.DisableTrigger(job.Id, trigger.Id));
            _provider.GetTriggerById(otherJob.Id, trigger.Id).IsActive.ShouldBeTrue();
            _provider.GetNextJobRunByTriggerId(otherJob.Id, trigger.Id, DateTime.UtcNow).ShouldNotBeNull();
        }

        [TestMethod]
        public void GetJobsAndTriggers_Deleted_ShouldOnlyBeReturnedWithShowDeleted()
        {
            // Arrange
            var job = new Job { UniqueName = "my-job" };
            var deletedJob = new Job { UniqueName = "deleted-job", Deleted = true };
            _provider.AddJob(job);
            _provider.AddJob(deletedJob);
            _provider.AddTrigger(job.Id, new InstantTrigger());
            _provider.AddTrigger(job.Id, new InstantTrigger { Deleted = true });

            // Act & Assert
            _provider.GetJobs().TotalItems.ShouldBe(1);
            _provider.GetJobs(showDeleted: true).TotalItems.ShouldBe(2);
            _provider.GetTriggersByJobId(job.Id).TotalItems.ShouldBe(1);
            _provider.GetTriggersByJobId(job.Id, showDeleted: true).TotalItems.ShouldBe(2);
        }

        [TestMethod]
        public void GetJobRuns_SortByStateAndProgress_ShouldSort()
        {
            // Arrange
            _provider.AddJobRun(new JobRun { State = JobRunStates.Processing, Progress = 20 });
            _provider.AddJobRun(new JobRun { State = JobRunStates.Completed, Progress = 100 });
            _provider.AddJobRun(new JobRun { State = JobRunStates.Processing, Progress = 80 });

            // Act
            var byState = _provider.GetJobRuns(sort: new[] { "State", "-Progress" });
            var byUnknownThenProgress = _provider.GetJobRuns(sort: new[] { "Unknown", "Progress" });

            // Assert
            byState.Items.Select(jr => jr.Progress).ShouldBe(new double?[] { 80, 20, 100 });
            byUnknownThenProgress.Items.Select(jr => jr.Progress).ShouldBe(new double?[] { 20, 80, 100 });
        }

        [TestMethod]
        public void GetActiveTriggers_ShouldSkipDeletedAndSearchTheJob()
        {
            // Arrange
            var job = new Job { UniqueName = "my-job", Title = "Nightly import" };
            var deletedJob = new Job { UniqueName = "deleted-job", Deleted = true };
            _provider.AddJob(job);
            _provider.AddJob(deletedJob);
            var trigger = new InstantTrigger { IsActive = true };
            _provider.AddTrigger(job.Id, trigger);
            _provider.AddTrigger(job.Id, new InstantTrigger { IsActive = true, Deleted = true });
            _provider.AddTrigger(deletedJob.Id, new InstantTrigger { IsActive = true });

            // Act
            var all = _provider.GetActiveTriggers();
            var searched = _provider.GetActiveTriggers(query: "import");

            // Assert
            all.Items.Select(t => t.Id).ShouldBe(new[] { trigger.Id });
            searched.Items.Select(t => t.Id).ShouldBe(new[] { trigger.Id });
        }

        [TestMethod]
        public void GetJobsCount_DeletedJob_ShouldNotBeCounted()
        {
            // Arrange
            _provider.AddJob(new Job { UniqueName = "my-job" });
            _provider.AddJob(new Job { UniqueName = "deleted-job", Deleted = true });

            // Act
            var count = _provider.GetJobsCount();

            // Assert
            count.ShouldBe(1);
        }

        [TestMethod]
        public void Update_Job_ShouldSetUpdatedDateTimeUtc()
        {
            // Arrange
            var job = new Job { UniqueName = "my-job" };
            _provider.AddJob(job);

            // Act
            _provider.Update(new Job { Id = job.Id, UniqueName = "my-job", Title = "New title" });

            // Assert
            _provider.GetJobById(job.Id).UpdatedDateTimeUtc.ShouldNotBeNull().ShouldBeInRange(DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow);
        }

        [TestMethod]
        public void GetJobRunById_AfterTriggerUpdate_ShouldReturnCurrentTrigger()
        {
            // Arrange
            var job = new Job { UniqueName = "my-job" };
            _provider.AddJob(job);
            var trigger = new RecurringTrigger { Definition = "*/5 * * * *" };
            _provider.AddTrigger(job.Id, trigger);
            var jobRun = new JobRun { Job = _provider.GetJobById(job.Id), Trigger = _provider.GetTriggerById(job.Id, trigger.Id) };
            _provider.AddJobRun(jobRun);

            // Act
            _provider.Update(job.Id, new RecurringTrigger { Id = trigger.Id, JobId = job.Id, Definition = "0 12 * * *" });
            _provider.Update(new Job { Id = job.Id, UniqueName = "renamed-job" });

            // Assert
            var result = _provider.GetJobRunById(jobRun.Id);
            result.Trigger.ShouldBeOfType<RecurringTrigger>().Definition.ShouldBe("0 12 * * *");
            result.Job.UniqueName.ShouldBe("renamed-job");
            _provider.GetJobRunsByJobId((int)job.Id).Items.Single().Trigger.ShouldBeOfType<RecurringTrigger>().Definition.ShouldBe("0 12 * * *");
        }

        [TestMethod]
        public void GetJobRuns_AfterJobAndTriggerUpdate_ShouldFilterOnCurrentValues()
        {
            // Arrange
            var job = new Job { UniqueName = "my-job" };
            _provider.AddJob(job);
            var trigger = new InstantTrigger { UserDisplayName = "alice" };
            _provider.AddTrigger(job.Id, trigger);
            _provider.AddJobRun(new JobRun { Job = _provider.GetJobById(job.Id), Trigger = _provider.GetTriggerById(job.Id, trigger.Id) });

            // Act
            _provider.Update(job.Id, new InstantTrigger { Id = trigger.Id, JobId = job.Id, UserDisplayName = "bob" });
            _provider.Update(new Job { Id = job.Id, UniqueName = "renamed-job" });

            // Assert
            _provider.GetJobRuns(jobUniqueNameFilter: "renamed-job").TotalItems.ShouldBe(1);
            _provider.GetJobRuns(jobUniqueNameFilter: "my-job").TotalItems.ShouldBe(0);
            _provider.GetJobRunsByUserDisplayName("bob").TotalItems.ShouldBe(1);
            _provider.GetJobRunsByUserDisplayName("alice").TotalItems.ShouldBe(0);
        }
    }
}
