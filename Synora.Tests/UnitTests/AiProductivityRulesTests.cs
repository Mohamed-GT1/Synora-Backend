using System.Reflection;
using Synora.Application.DTOs.Ai;
using Synora.Domain.Enums;
using Synora.Domain.Exceptions;
using Synora.Infrastructure.AI;

namespace Synora.Tests.UnitTests;

public class AiProductivityRulesTests
{
    private static readonly MethodInfo ValidateMethod = typeof(AiConversationService)
        .GetMethod("ValidateAcceptedTasksBatch", BindingFlags.NonPublic | BindingFlags.Static)!;

    private static void Validate(IReadOnlyList<AcceptAiTaskItemDto> tasks)
    {
        try
        {
            ValidateMethod.Invoke(null, [tasks]);
        }
        catch (TargetInvocationException ex) when (ex.InnerException is not null)
        {
            throw ex.InnerException;
        }
    }

    [Fact]
    public async Task NotConfiguredProductivityAiClient_Throws501Exception()
    {
        var client = new NotConfiguredProductivityAiClient();
        var ex = await Assert.ThrowsAsync<FeatureNotConfiguredException>(
            () => client.SendMessageAsync(4, 1, "Plan my exam week", []));
        Assert.Equal(501, ex.StatusCode);
    }

    [Fact]
    public void ValidateAcceptedTasksBatch_AcceptsValidHierarchyAndDates()
    {
        var start = new DateTime(2027, 2, 10, 9, 0, 0);
        var tasks = new List<AcceptAiTaskItemDto>
        {
            new() { Title = "Prepare DB Exam", Priority = TaskPriority.High, StartDate = start, DueDate = start.AddDays(5), EstimatedDuration = 120 },
            new() { Title = "Review Normalization", Priority = TaskPriority.Medium, ParentIndex = 0, EstimatedDuration = 45 },
            new() { Title = "Subtask under existing", Priority = TaskPriority.Low, ExistingParentTaskId = 99 }
        };

        Validate(tasks);
    }

    [Fact]
    public void ValidateAcceptedTasksBatch_RejectsInvalidParentDatesAndDuration()
    {
        var start = new DateTime(2027, 2, 10, 9, 0, 0);

        // Blank title
        Assert.Throws<BadRequestException>(() => Validate([new() { Title = "   " }]));

        // Due before start
        Assert.Throws<BadRequestException>(() => Validate([new() { Title = "A", StartDate = start, DueDate = start.AddMinutes(-1) }]));

        // Non-positive duration
        Assert.Throws<BadRequestException>(() => Validate([new() { Title = "A", EstimatedDuration = 0 }]));

        // Both ExistingParentTaskId and ParentIndex
        Assert.Throws<BadRequestException>(() => Validate([
            new() { Title = "Parent" },
            new() { Title = "Child", ExistingParentTaskId = 1, ParentIndex = 0 }
        ]));

        // Forward or self ParentIndex
        Assert.Throws<BadRequestException>(() => Validate([
            new() { Title = "A", ParentIndex = 0 }
        ]));
        Assert.Throws<BadRequestException>(() => Validate([
            new() { Title = "A", ParentIndex = 1 },
            new() { Title = "B" }
        ]));
        Assert.Throws<BadRequestException>(() => Validate([
            new() { Title = "A", ParentIndex = -1 }
        ]));
    }
}
