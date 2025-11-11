using System;
using System.IO;
using System.Net.Http;
using System.Text;
using Amazon.Lambda.Core;
using Newtonsoft.Json;

// Use SystemTextJson serializer for the top-level object, that's fine with 'object input'
[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace EsepWebhook;

public class Function
{
    // Reuse a single HttpClient
    private static readonly HttpClient client = new HttpClient();

    public string FunctionHandler(object input, ILambdaContext context)
    {
        context.Logger.LogInformation($"FunctionHandler received: {input}");

        // Parse the top-level event
        dynamic json = JsonConvert.DeserializeObject(input.ToString());

        // If coming from API Gateway (proxy), the real GitHub payload is in json.body (a string).
        // If called directly (e.g., some tests/Postman), the issue may be at the top level.
        string bodyText = json?.body != null ? (string)json.body : input.ToString();
        dynamic body = JsonConvert.DeserializeObject(bodyText);

        // Extract the Issue URL (fallback if missing)
        string issueUrl = body?.issue?.html_url != null ? (string)body.issue.html_url : "(no issue link)";
        string message = $"🚀 New GitHub issue created: {issueUrl}";

        // Proper JSON payload (double quotes) via serializer
        var slackPayload = new { text = message };
        string payloadJson = JsonConvert.SerializeObject(slackPayload);

        // Post to Slack using env var
        string slackUrl = Environment.GetEnvironmentVariable("SLACK_URL");
        if (string.IsNullOrWhiteSpace(slackUrl))
        {
            context.Logger.LogError("SLACK_URL environment variable is not set.");
            return "Missing SLACK_URL";
        }

        var request = new HttpRequestMessage(HttpMethod.Post, slackUrl)
        {
            Content = new StringContent(payloadJson, Encoding.UTF8, "application/json")
        };

        var response = client.Send(request);
        context.Logger.LogInformation($"Posted to Slack with status {response.StatusCode}");

        using var reader = new StreamReader(response.Content.ReadAsStream());
        return reader.ReadToEnd();
    }
}
