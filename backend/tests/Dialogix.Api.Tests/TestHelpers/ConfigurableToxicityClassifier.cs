using Dialogix.Domain.Abstractions;

namespace Dialogix.Api.Tests.TestHelpers;

// A controllable fake (vs. FakeToxicityClassifier's always-false) for tests that specifically
// need to verify behavior when a message IS flagged toxic.
public class ConfigurableToxicityClassifier(bool isToxic) : IToxicityClassifier
{
    public bool IsToxic(string text) => isToxic;
}
