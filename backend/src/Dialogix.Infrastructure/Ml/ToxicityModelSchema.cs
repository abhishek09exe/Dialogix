using Microsoft.ML.Data;

namespace Dialogix.Infrastructure.Ml;

public class ToxicityModelInput
{
    public string Text { get; set; } = string.Empty;
}

public class ToxicityModelOutput
{
    [ColumnName("PredictedLabel")]
    public bool IsToxic { get; set; }

    public float Probability { get; set; }

    public float Score { get; set; }
}
