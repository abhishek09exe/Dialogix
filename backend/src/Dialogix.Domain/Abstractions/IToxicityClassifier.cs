namespace Dialogix.Domain.Abstractions;

// Contract only — ML.NET types stay out of Domain, same pattern as ITokenService/IAiAssistantService.
public interface IToxicityClassifier
{
    bool IsToxic(string text);
}
