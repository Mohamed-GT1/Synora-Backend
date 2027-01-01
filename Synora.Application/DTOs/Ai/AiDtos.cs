using System.ComponentModel.DataAnnotations;
using Synora.Application.DTOs.Productivity;
using Synora.Domain.Enums;

namespace Synora.Application.DTOs.Ai;

// ==================== Conversations & Messages ====================

public sealed record AiConversationDto(
    long ConversationId,
    long UserId,
    string? Title,
    int MessageCount,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public sealed record AiMessageDto(
    long MessageId,
    long ConversationId,
    MessageSenderType SenderType,
    string MessageContent,
    DateTime CreatedAt);

public sealed class CreateAiConversationRequestDto
{
    [MaxLength(255)]
    public string? Title { get; set; }
}

public sealed class RenameAiConversationRequestDto
{
    [Required, MaxLength(255)]
    public string Title { get; set; } = string.Empty;
}

public sealed class SendAiMessageRequestDto
{
    [Required, MaxLength(4000)]
    public string MessageContent { get; set; } = string.Empty;
}

public sealed record SendAiMessageResponseDto(
    AiMessageDto UserMessage,
    AiMessageDto AssistantMessage,
    IReadOnlyList<SuggestedTaskDto> SuggestedTasks);

public sealed record SuggestedTaskDto(
    string Title,
    string? Description,
    TaskPriority Priority,
    DateTime? StartDate,
    DateTime? DueDate,
    int? EstimatedDuration,
    int? ParentIndex);

public sealed class AiConversationQueryParameters
{
    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 20;
}

public sealed class AiMessageQueryParameters
{
    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 200)]
    public int PageSize { get; set; } = 50;
}

// ==================== Accepting Structured AI Tasks ====================

public sealed class AcceptAiTasksRequestDto
{
    [Required, MinLength(1), MaxLength(50)]
    public List<AcceptAiTaskItemDto> Tasks { get; set; } = [];
}

public sealed class AcceptAiTaskItemDto
{
    [Required, MaxLength(255)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(4000)]
    public string? Description { get; set; }

    public TaskPriority Priority { get; set; } = TaskPriority.Medium;

    public DateTime? StartDate { get; set; }

    public DateTime? DueDate { get; set; }

    [Range(1, int.MaxValue)]
    public int? EstimatedDuration { get; set; }

    /// <summary>
    /// Optional reference to an existing parent task owned by the authenticated student.
    /// Cannot be combined with <see cref="ParentIndex"/>.
    /// </summary>
    public long? ExistingParentTaskId { get; set; }

    /// <summary>
    /// Optional 0-based index of a parent task appearing earlier in the same request batch.
    /// Cannot be combined with <see cref="ExistingParentTaskId"/>.
    /// </summary>
    public int? ParentIndex { get; set; }
}

public sealed record AcceptAiTasksResultDto(
    int CreatedCount,
    IReadOnlyList<TaskItemDto> Tasks);
