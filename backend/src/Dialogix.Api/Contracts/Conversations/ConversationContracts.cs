using System.ComponentModel.DataAnnotations;

namespace Dialogix.Api.Contracts.Conversations;

public record CreateConversationRequest(
    [Required, MaxLength(200)] string Title,
    bool IsDirect,
    [Required, MinLength(1)] List<Guid> MemberUserIds);

public record ConversationSummaryResponse(Guid Id, string Title, bool IsDirect, DateTime CreatedAt, int MemberCount);
