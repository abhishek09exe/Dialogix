using Dialogix.Domain.Abstractions;

namespace Dialogix.Api.Tests.TestHelpers;

// A fake IToxicityClassifier so tests don't need the real trained ML.NET model loaded —
// we're testing MessageService/controller logic here, not the classifier itself.
public class FakeToxicityClassifier : IToxicityClassifier
{
    public bool IsToxic(string text) => false;
}
