using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Amazon.Lambda.Core;
using Newtonsoft.Json.Linq;

[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace EsepWebhook {
    public class Function {
        private static readonly HttpClient client = new HttpClient();

        public async Task<string> FunctionHandler(JObject input, ILambdaContext context) {
            string slackUrl = Environment.GetEnvironmentVariable("SLACK_URL");
            string issueUrl = input["issue"]?["html_url"]?.ToString() ?? "(no issue link)";
            string message = $"🚀 New GitHub issue created: {issueUrl}";

            var payload = new { text = message };
            var json = Newtonsoft.Json.JsonConvert.SerializeObject(payload);

            var response = await client.PostAsync(slackUrl,
                new StringContent(json, Encoding.UTF8, "application/json"));

            context.Logger.LogLine($"Posted to Slack with status {response.StatusCode}");
            return response.StatusCode.ToString();
        }
    }
}
