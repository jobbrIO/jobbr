using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using Jobbr.ComponentModel.JobStorage.Model;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Jobbr.WebAPI.Tests
{
    [TestClass]
    public class JobRunsByJobIdTests : IntegrationTestBase
    {
        [TestMethod]
        public void GetJobRunsByJobId_IdBeyondIntRange_ReturnsJobRuns()
        {
            using (GivenRunningServerWithWebApi())
            {
                var job = new Job { Id = int.MaxValue + 1L, UniqueName = "my-job" };
                JobStorage.Update(job);
                var jobRun = new JobRun { Job = new Job { Id = job.Id } };
                JobStorage.AddJobRun(jobRun);

                using var httpClient = new HttpClient();
                var response = httpClient.GetAsync(CreateUrl($"jobs/{job.Id}/runs")).Result;

                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
                var items = JsonDocument.Parse(response.Content.ReadAsStringAsync().Result).RootElement.GetProperty("items").EnumerateArray().ToArray();
                Assert.AreEqual(1, items.Length);
                Assert.AreEqual(jobRun.Id, items[0].GetProperty("jobRunId").GetInt64());
                Assert.AreEqual(job.Id, items[0].GetProperty("jobId").GetInt64());
            }
        }
    }
}
