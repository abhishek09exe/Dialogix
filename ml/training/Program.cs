using Dialogix.Ml.Training;
using Microsoft.ML;

var mlContext = new MLContext(seed: 1);

var samples = TrainingData.GetSamples();
Console.WriteLine($"Loaded {samples.Count} labeled samples ({samples.Count(s => s.IsToxic)} toxic, {samples.Count(s => !s.IsToxic)} normal).");

var data = mlContext.Data.LoadFromEnumerable(samples);
var split = mlContext.Data.TrainTestSplit(data, testFraction: 0.25, seed: 1);

// FeaturizeText handles tokenization, stop-word removal, and n-gram/TF-IDF featurization in
// one step — turning raw message text into the numeric feature vector the trainer needs.
// SdcaLogisticRegression is a solid, fast default for small-to-medium binary text
// classification problems like this one.
var pipeline = mlContext.Transforms.Text
    .FeaturizeText("Features", nameof(MessageSample.Text))
    .Append(mlContext.BinaryClassification.Trainers.SdcaLogisticRegression(
        labelColumnName: nameof(MessageSample.IsToxic),
        featureColumnName: "Features"));

Console.WriteLine("Training...");
var model = pipeline.Fit(split.TrainSet);

var predictions = model.Transform(split.TestSet);
var metrics = mlContext.BinaryClassification.Evaluate(predictions, labelColumnName: nameof(MessageSample.IsToxic));
Console.WriteLine($"Accuracy: {metrics.Accuracy:P2}  F1: {metrics.F1Score:P2}  AUC: {metrics.AreaUnderRocCurve:P2}");

// A couple of manual sanity checks beyond the formal held-out metrics above.
var predictionEngine = mlContext.Model.CreatePredictionEngine<MessageSample, MessagePrediction>(model);
PrintSample("You are a stupid idiot and everyone hates you.");
PrintSample("Thanks for your help, see you tomorrow!");

void PrintSample(string text)
{
    var result = predictionEngine.Predict(new MessageSample { Text = text });
    Console.WriteLine($"  \"{text}\" -> IsToxic={result.IsToxic} (probability={result.Probability:P1})");
}

// dotnet run's working directory is NOT guaranteed to be this project's own folder — it
// depends on where the command was invoked from. AppContext.BaseDirectory (the actual build
// output folder, e.g. ml/training/bin/Debug/net10.0/) is deterministic regardless of
// invocation directory, so we anchor the path to that instead of Directory.GetCurrentDirectory().
var outputDir = Path.GetFullPath(Path.Combine(
    AppContext.BaseDirectory, "..", "..", "..", "..", "..",
    "backend", "src", "Dialogix.Infrastructure", "MlModels"));
Directory.CreateDirectory(outputDir);
var outputPath = Path.Combine(outputDir, "toxicity-model.zip");
mlContext.Model.Save(model, split.TrainSet.Schema, outputPath);
Console.WriteLine($"Model saved to: {outputPath}");
