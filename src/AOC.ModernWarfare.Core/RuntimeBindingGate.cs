using System;
namespace AOC.ModernWarfare
{
    /// <summary>Fail-closed gate; passing a metadata gate never authorizes game method calls or writes.</summary>
    public static class RuntimeBindingGate
    {
        public static RuntimeBindingDecision Evaluate(RuntimeInventory inventory)
        {
            if (inventory == null) throw new ArgumentNullException(nameof(inventory));
            RuntimeSchemaReport report = RuntimeSchemaValidator.Validate(inventory);
            return new RuntimeBindingDecision
            {
                AllowedToResolveReadOnlyHandles = report.AllPassed,
                AllowedToInvokeGameMethods = false,
                AllowedToWriteGameState = false,
                Report = report
            };
        }
    }
    public sealed class RuntimeBindingDecision
    {
        public bool AllowedToResolveReadOnlyHandles { get; set; }
        public bool AllowedToInvokeGameMethods { get; set; }
        public bool AllowedToWriteGameState { get; set; }
        public RuntimeSchemaReport Report { get; set; }
    }
}