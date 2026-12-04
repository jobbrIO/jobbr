using System.Linq;
using System.Net.Http;
using System.Text.Json;
using Jobbr.Client;
using Jobbr.ComponentModel.JobStorage.Model;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Jobbr.WebAPI.Tests
{
    [TestClass]
    public class TriggerTypeTests : IntegrationTestBase
    {
        [TestMethod]
        public void GetTriggersForJob_ById_ContainsTriggerTypeOnce()
        {
            using (GivenRunningServerWithWebApi())
            {
                var job = new Job { UniqueName = "my-job" };
                JobStorage.AddJob(job);
                JobStorage.AddTrigger(job.Id, new RecurringTrigger { Definition = "* * * * *" });
                JobStorage.AddTrigger(job.Id, new ScheduledTrigger());
                JobStorage.AddTrigger(job.Id, new InstantTrigger());

                var triggerTypes = GetTriggerTypesPerItem($"jobs/{job.Id}/triggers");

                CollectionAssert.AreEquivalent(new[] { "Recurring", "Scheduled", "Instant" }, triggerTypes.Select(t => t.Single()).ToArray());
            }
        }

        [TestMethod]
        public void GetTriggersForJob_ByUniqueName_ReturnsTriggerDtos()
        {
            using (GivenRunningServerWithWebApi())
            {
                var job = new Job { UniqueName = "my-job" };
                JobStorage.AddJob(job);
                JobStorage.AddTrigger(job.Id, new RecurringTrigger { Definition = "0 12 * * *" });

                var items = GetItems("jobs/my-job/triggers");

                var item = items.Single();
                Assert.AreEqual("Recurring", GetTriggerTypes(item).Single());
                Assert.AreEqual("0 12 * * *", item.GetProperty("definition").GetString());
            }
        }

        [TestMethod]
        public void GetTriggerById_ContainsTriggerTypeOnce()
        {
            using (GivenRunningServerWithWebApi())
            {
                var job = new Job();
                JobStorage.AddJob(job);
                var trigger = new RecurringTrigger { Definition = "* * * * *" };
                JobStorage.AddTrigger(job.Id, trigger);

                var json = GetJson($"jobs/{job.Id}/triggers/{trigger.Id}");

                CollectionAssert.AreEqual(new[] { "Recurring" }, GetTriggerTypes(json));
            }
        }

        [TestMethod]
        public void GetJobById_Triggers_ContainTriggerTypeOnce()
        {
            using (GivenRunningServerWithWebApi())
            {
                var job = new Job();
                JobStorage.AddJob(job);
                JobStorage.AddTrigger(job.Id, new ScheduledTrigger());

                var trigger = GetJson($"jobs/{job.Id}").GetProperty("trigger").EnumerateArray().Single();

                CollectionAssert.AreEqual(new[] { "Scheduled" }, GetTriggerTypes(trigger));
            }
        }

        [TestMethod]
        public void AddTrigger_Response_ContainsTriggerTypeOnce()
        {
            using (GivenRunningServerWithWebApi())
            {
                var job = new Job();
                JobStorage.AddJob(job);

                using var httpClient = new HttpClient();
                var content = new StringContent("{\"triggerType\":\"Instant\",\"isActive\":true}", System.Text.Encoding.UTF8, "application/json");
                var response = httpClient.PostAsync(CreateUrl($"jobs/{job.Id}/triggers"), content).Result;

                Assert.AreEqual(System.Net.HttpStatusCode.Created, response.StatusCode);
                var json = JsonDocument.Parse(response.Content.ReadAsStringAsync().Result).RootElement;
                CollectionAssert.AreEqual(new[] { "Instant" }, GetTriggerTypes(json));
            }
        }

        [TestMethod]
        public void UpdateTrigger_WithoutTriggerType_ReturnsStoredTrigger()
        {
            using (GivenRunningServerWithWebApi())
            {
                var job = new Job();
                JobStorage.AddJob(job);
                var trigger = new RecurringTrigger { Definition = "0 12 * * *", IsActive = true };
                JobStorage.AddTrigger(job.Id, trigger);

                using var httpClient = new HttpClient();
                var content = new StringContent("{\"isActive\":false}", System.Text.Encoding.UTF8, "application/json");
                var response = httpClient.PatchAsync(CreateUrl($"jobs/{job.Id}/triggers/{trigger.Id}"), content).Result;

                Assert.AreEqual(System.Net.HttpStatusCode.OK, response.StatusCode);
                var json = JsonDocument.Parse(response.Content.ReadAsStringAsync().Result).RootElement;
                CollectionAssert.AreEqual(new[] { "Recurring" }, GetTriggerTypes(json));
                Assert.AreEqual("0 12 * * *", json.GetProperty("definition").GetString());
                Assert.IsFalse(json.GetProperty("isActive").GetBoolean());
            }
        }

        [TestMethod]
        public void GetJobRunById_TriggerType_MatchesTriggerDtoType()
        {
            using (GivenRunningServerWithWebApi())
            {
                var client = new JobbrClient(BackendAddress);

                var job = new Job();
                JobStorage.AddJob(job);

                var trigger = new ScheduledTrigger();
                JobStorage.AddTrigger(job.Id, trigger);

                var jobRun = new JobRun { Job = new Job { Id = job.Id }, Trigger = new ScheduledTrigger { Id = trigger.Id } };
                JobStorage.AddJobRun(jobRun);

                var jobRunDto = client.GetJobRunById(jobRun.Id);

                Assert.AreEqual("Scheduled", jobRunDto.TriggerType);
            }
        }

        private static string[] GetTriggerTypes(JsonElement trigger)
        {
            // JsonDocument keeps duplicate keys, a typed deserializer would silently take the last one.
            return trigger.EnumerateObject().Where(p => p.Name == "triggerType").Select(p => p.Value.GetString()).ToArray();
        }

        private JsonElement GetJson(string path)
        {
            using var httpClient = new HttpClient();
            var json = httpClient.GetStringAsync(CreateUrl(path)).Result;

            return JsonDocument.Parse(json).RootElement;
        }

        private JsonElement[] GetItems(string path)
        {
            return GetJson(path).GetProperty("items").EnumerateArray().ToArray();
        }

        private string[][] GetTriggerTypesPerItem(string path)
        {
            return GetItems(path).Select(GetTriggerTypes).ToArray();
        }
    }
}
