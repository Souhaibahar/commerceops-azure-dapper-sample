namespace CommerceOps.Contracts.Responses;

public sealed record ImportAcceptedResponse(
    Guid ImportId,
    string Status,
    string CorrelationId);
