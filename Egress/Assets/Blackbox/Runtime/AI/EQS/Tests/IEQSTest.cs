namespace Blackbox.Runtime.AI.EQS.Tests {
    /// <summary>
    /// Evaluates a query point. Returns 0 to reject, or a value in [0, 1] to score (multiplied by or with other tests). 
    /// </summary>
    public interface IEQSTest {
        float Evaluate(in QueryPoint point, in EQSContext context);
    }
}