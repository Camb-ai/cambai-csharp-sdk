# Dubbing API

## Create a dub

`client.Dub.EndToEndDubbingAsync(request)` calls `POST /apis/dub`.
Omit `Mode` or set `EndToEndDubbingRequestPayloadMode.Standard` for the existing
pipeline. Set `Agentic` to let an AI dubbing agent create the project, translate,
voice, review its takes and render. Optional `Prompt` supplies extra direction.
All existing options retain their meaning. See the
[request model](EndToEndDubbingRequestPayload.md).

The response is unchanged: `OrchestratorPipelineCallResult.TaskId`. Agentic task
IDs begin with `agent_`.

## Poll a dub

`client.Dub.GetEndToEndDubbingStatusAsync(taskId, request)` calls
`GET /apis/dub/{task_id}`. Pass the complete task ID, including `agent_`.
Agentic dubs can take minutes for a short clip; keep polling while pending.

| Status | Meaning for agentic tasks |
| --- | --- |
| `Pending` | The agent or run is still working. |
| `Success` | Every requested target language has a final render. |
| `Error` | Work has stopped without all requested renders. Inspect `Message`. |

`RunId` appears once the agent creates the run and can be null while pending or
on early errors. The response properties remain `Status`, `RunId`,
`ExceptionReason` and `Message`. `Message` already supports a string or
`Dictionary<string, object?>`, as well as null. Agentic messages contain `side`
with `agent`, `run` or null, `detail` as a string, and `agent` with the full agent
status. Nested dictionary values deserialize as `System.Text.Json.JsonElement`.

## Fetch the result

After success, call `client.Dub.GetDubbedRunInfoAsync(runId, request)` with the
returned `RunId`. `GET /apis/dub-result/{run_id}` is unchanged.

The [dubbing example](../examples/Dubbing/Program.cs) creates an agentic dub,
polls with a deadline and fetches its result.

Backend production rollout is pending. SDK release must wait for that rollout.
