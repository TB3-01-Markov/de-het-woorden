namespace DeHetWoorden.Tests.Load;

/// <summary>
/// A load test: slow and machine-dependent, so it is skipped unless the environment variable
/// <c>DHW_LOAD_TESTS=1</c> is set. A plain <c>dotnet test</c> and CI never run it.
/// </summary>
public sealed class LoadTestFactAttribute : FactAttribute
{
    public const string Variable = "DHW_LOAD_TESTS";

    public LoadTestFactAttribute()
    {
        if (Environment.GetEnvironmentVariable(Variable) != "1")
        {
            Skip = $"Load test: set {Variable}=1 to run it.";
        }
    }
}
