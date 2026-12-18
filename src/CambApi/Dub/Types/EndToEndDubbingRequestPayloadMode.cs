using System.Runtime.Serialization;
using System.Text.Json.Serialization;
using CambApi.Core;

#nullable enable

namespace CambApi;

[JsonConverter(typeof(StringEnumSerializer<EndToEndDubbingRequestPayloadMode>))]
public enum EndToEndDubbingRequestPayloadMode
{
    [EnumMember(Value = "standard")]
    Standard,

    [EnumMember(Value = "agentic")]
    Agentic
}
