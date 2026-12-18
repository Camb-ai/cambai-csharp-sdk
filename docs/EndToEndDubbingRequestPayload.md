# EndToEndDubbingRequestPayload

Request for `client.Dub.EndToEndDubbingAsync`, `POST /apis/dub`.
Existing request fields keep their meaning in both modes.

| Property | Type | Description |
| --- | --- | --- |
| `Mode` | `EndToEndDubbingRequestPayloadMode?` | Optional. `Standard` sends `standard`; `Agentic` sends `agentic`. Omitted by default, leaving the backend's standard pipeline unchanged. |
| `Prompt` | `string?` | Optional free-text direction for the agent, such as tone, audience, names or things to keep. Ignored in standard mode. |

Both fields are serialized only when non-null. An explicitly supplied empty prompt
is still sent. A prompt supplements the requested language; it does not replace it.
Agentic mode requires `TargetLanguage` or a nonempty `TargetLanguages`. Missing
both returns HTTP 400 with
`invalid_input: Provide \`target_language\` or \`target_languages\`.`

```csharp
var request = new EndToEndDubbingRequestPayload
{
    VideoUrl = "https://example.com/video.mp4",
    SourceLanguage = 1,
    TargetLanguages = new List<int> { 54 },
    Mode = EndToEndDubbingRequestPayloadMode.Agentic,
    Prompt = "Keep the tone formal."
};
```

See [dubbing API and polling](DubClient.md).
