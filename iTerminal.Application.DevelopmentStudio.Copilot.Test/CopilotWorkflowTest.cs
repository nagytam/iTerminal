using iTerminal.Application.DevelopmentStudio.Copilot.Workflows;

namespace iTerminal.Application.DevelopmentStudio.Copilot.Test;

[TestClass]
public class CopilotWorkflowTest
{
    private static CopilotWorkflow Workflow(int maxRepairs, string verify = "dotnet build") =>
        new("test", "A test workflow", ["First: {request}", "Second: {request}"], verify, maxRepairs);

    [TestMethod]
    public async Task TheStepsRunInOrderWithTheRequestPutIn()
    {
        var sent = new List<string>();
        var result = await CopilotWorkflowRunner.RunAsync(
            Workflow(maxRepairs: 1, verify: string.Empty),
            "add a cache",
            (prompt, _) => { sent.Add(prompt); return Task.FromResult(true); },
            verify: null,
            report: _ => { });

        CollectionAssert.AreEqual(new[] { "First: add a cache", "Second: add a cache" }, sent.ToArray());
        Assert.IsTrue(result.Succeeded);
        Assert.AreEqual(0, result.Repairs);
        StringAssert.Contains(result.Message, "nothing to check");
    }

    [TestMethod]
    public async Task AFailedCheckIsSentBackToTheAgentUntilItPasses()
    {
        var sent = new List<string>();
        int checks = 0;
        var result = await CopilotWorkflowRunner.RunAsync(
            Workflow(maxRepairs: 3),
            "fix it",
            (prompt, _) => { sent.Add(prompt); return Task.FromResult(true); },
            _ => Task.FromResult(++checks < 3 ? new CopilotVerdict(false, "error CS0103: name missing") : new CopilotVerdict(true, "ok")),
            _ => { });

        Assert.IsTrue(result.Succeeded);
        Assert.AreEqual(2, result.Repairs, "the check failed twice, so two repair turns were sent");
        Assert.AreEqual(4, sent.Count, "two steps and two repairs");
        StringAssert.Contains(sent[2], "The check `dotnet build` failed");
        StringAssert.Contains(sent[2], "error CS0103: name missing", "the agent gets the failure it has to fix");
    }

    [TestMethod]
    public async Task AWorkflowGivesUpAfterItsRepairLimit()
    {
        int sends = 0;
        var result = await CopilotWorkflowRunner.RunAsync(
            Workflow(maxRepairs: 2),
            "fix it",
            (_, _) => { sends++; return Task.FromResult(true); },
            _ => Task.FromResult(new CopilotVerdict(false, "still broken")),
            _ => { });

        Assert.IsFalse(result.Succeeded);
        Assert.AreEqual(2, result.Repairs);
        Assert.AreEqual(4, sends, "two steps, then exactly the two allowed repairs");
        StringAssert.Contains(result.Message, "still fails after 2 repair(s)");
    }

    [TestMethod]
    public async Task AFailedTurnStopsTheWorkflowAtThatStep()
    {
        int sends = 0;
        var result = await CopilotWorkflowRunner.RunAsync(
            Workflow(maxRepairs: 2),
            "x",
            (_, _) => { sends++; return Task.FromResult(sends < 2); },
            _ => Task.FromResult(new CopilotVerdict(true, string.Empty)),
            _ => { });

        Assert.IsFalse(result.Succeeded);
        Assert.AreEqual(2, sends, "the second step's turn failed, so the third is never sent");
        StringAssert.Contains(result.Message, "stopped at step 2");
    }

    [TestMethod]
    public void TheRepairPromptKeepsTheEndOfALongOutput()
    {
        string output = new string('a', 5000) + "THE-END";

        string prompt = CopilotWorkflows.RepairPrompt("dotnet test", output);

        StringAssert.Contains(prompt, "THE-END", "the errors are at the end of the output");
        Assert.IsTrue(prompt.Length < CopilotWorkflows.MaxOutputForRepair + 200, "the output sent back is bounded");
    }

    [TestMethod]
    public void TheBuiltInWorkflowsAreFoundByNameIgnoringCase()
    {
        Assert.IsNotNull(CopilotWorkflows.Find("IMPLEMENT"));
        Assert.IsNotNull(CopilotWorkflows.Find("test-first"));
        Assert.IsNull(CopilotWorkflows.Find("deploy"));
        Assert.IsTrue(CopilotWorkflows.BuiltIn.All(workflow => workflow.Steps.Count > 0));
    }
}
