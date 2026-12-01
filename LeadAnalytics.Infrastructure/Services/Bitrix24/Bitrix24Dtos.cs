using System.Text.Json.Serialization;

namespace LeadAnalytics.Infrastructure.Services.Bitrix24;

internal sealed class BitrixV3ListEnvelope
{
    public BitrixV3ListResult? Result { get; set; }
}

internal sealed class BitrixV3ListResult
{
    public List<BitrixV3Lead>? Items { get; set; }
}

internal sealed class BitrixV3GetEnvelope
{
    public BitrixV3GetResult? Result { get; set; }
}

internal sealed class BitrixV3GetResult
{
    public BitrixV3Lead? Item { get; set; }
}

internal sealed class BitrixV3Lead
{
    public long Id { get; set; }
    public string? Title { get; set; }
    public string? Name { get; set; }
    public string? LastName { get; set; }
    public string? StageId { get; set; }
    public string? SourceId { get; set; }
    public long? AssignedById { get; set; }
    public string? CreatedTime { get; set; }
    public string? UpdatedTime { get; set; }
    public List<BitrixMultiField>? Phone { get; set; }
    public List<BitrixMultiField>? Email { get; set; }
    public BitrixV3Stage? Stage { get; set; }
    public BitrixV3Source? Source { get; set; }
    public BitrixV3User? AssignedBy { get; set; }
}

internal sealed class BitrixV3Stage
{
    public string? Name { get; set; }
}

internal sealed class BitrixV3Source
{
    public string? Name { get; set; }
}

internal sealed class BitrixV3User
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
}

internal sealed class BitrixMultiField
{
    public string? Value { get; set; }
    public string? ValueTypeId { get; set; }
}

internal sealed class BitrixV2ListEnvelope
{
    public List<BitrixV2Lead>? Result { get; set; }
    public int? Next { get; set; }
}

internal sealed class BitrixV2GetEnvelope
{
    public BitrixV2Lead? Result { get; set; }
}

internal sealed class BitrixV2Lead
{
    [JsonPropertyName("ID")]
    public long Id { get; set; }

    [JsonPropertyName("TITLE")]
    public string? Title { get; set; }

    [JsonPropertyName("NAME")]
    public string? Name { get; set; }

    [JsonPropertyName("LAST_NAME")]
    public string? LastName { get; set; }

    [JsonPropertyName("STATUS_ID")]
    public string? StatusId { get; set; }

    [JsonPropertyName("SOURCE_ID")]
    public string? SourceId { get; set; }

    [JsonPropertyName("ASSIGNED_BY_ID")]
    public string? AssignedById { get; set; }

    [JsonPropertyName("DATE_CREATE")]
    public string? DateCreate { get; set; }

    [JsonPropertyName("DATE_MODIFY")]
    public string? DateModify { get; set; }

    [JsonPropertyName("PHONE")]
    public List<BitrixV2MultiField>? Phone { get; set; }

    [JsonPropertyName("EMAIL")]
    public List<BitrixV2MultiField>? Email { get; set; }
}

internal sealed class BitrixV2MultiField
{
    [JsonPropertyName("VALUE")]
    public string? Value { get; set; }

    [JsonPropertyName("VALUE_TYPE")]
    public string? ValueType { get; set; }
}
