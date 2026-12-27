using System.Linq;
using System.Text.Json;
using Jobbr.Server.WebAPI.Model;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Jobbr.WebAPI.Tests
{
    [TestClass]
    public class DefaultJsonOptionsTests
    {
        [TestMethod]
        public void Deserialize_JobWithTriggers_ReturnsDerivedTriggerTypes()
        {
            var json = "{\"id\":1,\"trigger\":[{\"triggerType\":\"Instant\",\"id\":1},{\"triggerType\":\"Scheduled\",\"id\":2},{\"triggerType\":\"Recurring\",\"id\":3,\"definition\":\"* * * * *\"}]}";

            var job = JsonSerializer.Deserialize<JobDto>(json, DefaultJsonOptions.Options);

            Assert.IsInstanceOfType<InstantTriggerDto>(job.Trigger[0]);
            Assert.IsInstanceOfType<ScheduledTriggerDto>(job.Trigger[1]);
            var recurringTrigger = Assert.IsInstanceOfType<RecurringTriggerDto>(job.Trigger[2]);
            Assert.AreEqual("* * * * *", recurringTrigger.Definition);
        }

        [TestMethod]
        public void Serialize_TriggerAsBaseType_ContainsTriggerTypeOnce()
        {
            JobTriggerDtoBase trigger = new RecurringTriggerDto { Definition = "* * * * *" };

            var json = JsonSerializer.Serialize(trigger, DefaultJsonOptions.Options);

            var triggerTypes = JsonDocument.Parse(json).RootElement.EnumerateObject().Where(p => p.Name == "triggerType").Select(p => p.Value.GetString());
            CollectionAssert.AreEqual(new[] { "Recurring" }, triggerTypes.ToArray());
        }
    }
}
