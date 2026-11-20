using Microsoft.ML.Data;

namespace Dialogix.Ml.Training;

public class MessageSample
{
    [LoadColumn(0)]
    public string Text { get; set; } = string.Empty;

    [LoadColumn(1)]
    public bool IsToxic { get; set; }
}

public class MessagePrediction
{
    [ColumnName("PredictedLabel")]
    public bool IsToxic { get; set; }

    public float Probability { get; set; }

    public float Score { get; set; }
}
