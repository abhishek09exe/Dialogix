using System.ComponentModel.DataAnnotations;

namespace Dialogix.Api.Contracts.Messages;

public record SendMessageRequest([Required, MinLength(1)] string Content);

public record MessageResponse(Guid Id, Guid SenderId, string SenderDisplayName, string Content, DateTime SentAt, bool IsFlaggedToxic);
