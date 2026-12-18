using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CambApi;

namespace Dubbing;

class Program
{
    static async Task Main(string[] args)
    {
        var apiKey = Environment.GetEnvironmentVariable("CAMB_API_KEY");
        if (string.IsNullOrEmpty(apiKey))
        {
            Console.WriteLine("Please set CAMB_API_KEY environment variable.");
            return;
        }

        var client = new CambApiClient(apiKey);

        Console.WriteLine("Starting Dubbing Task...");

        try
        {
            var result = await client.Dub.EndToEndDubbingAsync(new EndToEndDubbingRequestPayload
            {
                VideoUrl = "https://example.com/video.mp4",
                SourceLanguage = 1,
                TargetLanguages = new List<int> { 54 },
                Mode = EndToEndDubbingRequestPayloadMode.Agentic,
                Prompt = "Keep the tone formal."
                // Omit Mode and Prompt for the standard pipeline.
            });

            Console.WriteLine($"Dubbing Task Created. Task ID: {result.TaskId}");

            // Agentic tasks have an agent_ prefix and can take minutes for a short clip.
            var deadline = DateTime.UtcNow.AddMinutes(30);
            while (DateTime.UtcNow < deadline)
            {
                var status = await client.Dub.GetEndToEndDubbingStatusAsync(
                    result.TaskId, new GetEndToEndDubbingStatusDubTaskIdGetRequest());
                if (status.Status == CambApi.TaskStatus.Error)
                {
                    // Message may contain side, detail and the full agent status.
                    Console.WriteLine($"Dubbing failed: {System.Text.Json.JsonSerializer.Serialize(status.Message?.Value)}");
                    return;
                }
                if (status.Status == CambApi.TaskStatus.Success)
                {
                    if (status.RunId == null)
                        throw new InvalidOperationException("Successful dub has no run ID.");
                    var output = await client.Dub.GetDubbedRunInfoAsync(
                        status.RunId, new GetDubbedRunInfoDubResultRunIdGetRequest());
                    Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(output.Value));
                    return;
                }
                await Task.Delay(TimeSpan.FromSeconds(10));
            }
            Console.WriteLine("Polling timed out. Save the task ID and resume polling later.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
        }
    }
}
