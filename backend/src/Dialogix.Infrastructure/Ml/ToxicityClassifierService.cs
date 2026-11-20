using Dialogix.Domain.Abstractions;
using Microsoft.Extensions.ML;

namespace Dialogix.Infrastructure.Ml;

// PredictionEnginePool (from Microsoft.Extensions.ML) is the recommended way to use an
// ML.NET model in an ASP.NET Core app: a plain PredictionEngine isn't thread-safe, so using
// one directly across concurrent requests would corrupt predictions. The pool manages a set
// of engines internally and hands one out per call safely.
public class ToxicityClassifierService(PredictionEnginePool<ToxicityModelInput, ToxicityModelOutput> predictionEnginePool)
    : IToxicityClassifier
{
    public const string ModelName = "ToxicityModel";

    public bool IsToxic(string text)
    {
        var prediction = predictionEnginePool.Predict(ModelName, new ToxicityModelInput { Text = text });
        return prediction.IsToxic;
    }
}
