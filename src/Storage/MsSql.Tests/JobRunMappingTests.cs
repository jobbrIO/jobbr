using System;
using Jobbr.ComponentModel.JobStorage.Model;
using Jobbr.Storage.MsSql.Entities;
using Jobbr.Storage.MsSql.Mapping;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;

namespace Jobbr.Storage.MsSql.Tests
{
    [TestClass]
    public class JobRunMappingTests
    {
        [TestMethod]
        public void ToModel_ScheduledTrigger_ShouldMapToScheduledTrigger()
        {
            // Arrange
            var startDateTimeUtc = new DateTime(2027, 1, 15, 7, 30, 0, DateTimeKind.Utc);
            var entity = new JobRunInfo { TriggerId = 3, TriggerType = Entities.TriggerType.ScheduledTrigger, TriggerStartDateTimeUtc = startDateTimeUtc };

            // Act
            var jobRun = entity.ToModel();

            // Assert
            var trigger = jobRun.Trigger.ShouldBeOfType<ScheduledTrigger>();
            trigger.Id.ShouldBe(3);
            trigger.StartDateTimeUtc.ShouldBe(startDateTimeUtc);
        }
    }
}
