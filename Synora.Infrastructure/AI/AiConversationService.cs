using Microsoft.EntityFrameworkCore;
using Synora.Application.DTOs.Ai;
using Synora.Application.DTOs.Common;
using Synora.Application.DTOs.Productivity;
using Synora.Application.Interfaces;
using Synora.Domain.Entities;
using Synora.Domain.Enums;
using Synora.Domain.Exceptions;
using Synora.Infrastructure.Persistence;
using Synora.Infrastructure.Productivity;
using DomainTaskStatus = Synora.Domain.Enums.TaskStatus;

namespace Synora.Infrastructure.AI;

public sealed class AiConversationService(
    AppDbContext dbContext,
    IProductivityAiClient aiClient,
    IDateTimeProvider dateTimeProvider) : IAiConversationService
{
    private const int MaxAcceptedTasksPerBatch = 50;

    public async Task<AiConversationDto> CreateAsync(
        long userId,
        CreateAiConversationRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var now = dateTimeProvider.UnspecifiedUtcNow;
        var title = string.IsNullOrWhiteSpace(request.Title) ? null : request.Title.Trim();

        var conversation = new AiConversation
        {
            UserId = userId,
            Title = title,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.AiConversations.Add(conversation);
        await dbContext.SaveChangesAsync(cancellationToken);

        return ToDto(conversation, messageCount: 0);
    }

    public async Task<PagedResultDto<AiConversationDto>> GetMyConversationsAsync(
        long userId,
        AiConversationQueryParameters query,
        CancellationToken cancellationToken = default)
    {
        var q = dbContext.AiConversations
            .AsNoTracking()
            .Where(c => c.UserId == userId);

        var total = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderByDescending(c => c.UpdatedAt)
            .ThenByDescending(c => c.ConversationId)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(c => new AiConversationDto(
                c.ConversationId,
                c.UserId,
                c.Title,
                c.Messages.Count,
                c.CreatedAt,
                c.UpdatedAt))
            .ToListAsync(cancellationToken);

        return new PagedResultDto<AiConversationDto>(items, query.Page, query.PageSize, total);
    }

    public async Task<AiConversationDto> GetByIdAsync(
        long conversationId,
        long userId,
        CancellationToken cancellationToken = default)
    {
        var conversation = await dbContext.AiConversations
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.ConversationId == conversationId, cancellationToken)
            ?? throw new NotFoundException($"AI conversation with ID {conversationId} was not found.");

        if (conversation.UserId != userId)
            throw new ForbiddenException("You can only access your own AI conversations.");

        var messageCount = await dbContext.AiMessages
            .CountAsync(m => m.ConversationId == conversationId, cancellationToken);

        return ToDto(conversation, messageCount);
    }

    public async Task<AiConversationDto> RenameAsync(
        long conversationId,
        long userId,
        RenameAiConversationRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var title = request.Title.Trim();
        if (string.IsNullOrWhiteSpace(title))
            throw new BadRequestException("Conversation title is required.");

        var conversation = await dbContext.AiConversations
            .FirstOrDefaultAsync(c => c.ConversationId == conversationId, cancellationToken)
            ?? throw new NotFoundException($"AI conversation with ID {conversationId} was not found.");

        if (conversation.UserId != userId)
            throw new ForbiddenException("You can only modify your own AI conversations.");

        conversation.Title = title;
        conversation.UpdatedAt = dateTimeProvider.UnspecifiedUtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        var messageCount = await dbContext.AiMessages
            .CountAsync(m => m.ConversationId == conversationId, cancellationToken);

        return ToDto(conversation, messageCount);
    }

    public async Task DeleteAsync(
        long conversationId,
        long userId,
        CancellationToken cancellationToken = default)
    {
        var conversation = await dbContext.AiConversations
            .FirstOrDefaultAsync(c => c.ConversationId == conversationId, cancellationToken)
            ?? throw new NotFoundException($"AI conversation with ID {conversationId} was not found.");

        if (conversation.UserId != userId)
            throw new ForbiddenException("You can only delete your own AI conversations.");

        // ai_message.conversation_id FK uses NO ACTION, so delete messages and conversation atomically.
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        await dbContext.AiMessages
            .Where(m => m.ConversationId == conversationId)
            .ExecuteDeleteAsync(cancellationToken);

        dbContext.AiConversations.Remove(conversation);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<PagedResultDto<AiMessageDto>> GetMessagesAsync(
        long conversationId,
        long userId,
        AiMessageQueryParameters query,
        CancellationToken cancellationToken = default)
    {
        var conversation = await dbContext.AiConversations
            .AsNoTracking()
            .Select(c => new { c.ConversationId, c.UserId })
            .FirstOrDefaultAsync(c => c.ConversationId == conversationId, cancellationToken)
            ?? throw new NotFoundException($"AI conversation with ID {conversationId} was not found.");

        if (conversation.UserId != userId)
            throw new ForbiddenException("You can only access your own AI conversations.");

        var q = dbContext.AiMessages
            .AsNoTracking()
            .Where(m => m.ConversationId == conversationId);

        var total = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderBy(m => m.CreatedAt)
            .ThenBy(m => m.MessageId)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(m => new AiMessageDto(
                m.MessageId,
                m.ConversationId,
                m.SenderType,
                m.MessageContent,
                m.CreatedAt))
            .ToListAsync(cancellationToken);

        return new PagedResultDto<AiMessageDto>(items, query.Page, query.PageSize, total);
    }

    public async Task<SendAiMessageResponseDto> SendMessageAsync(
        long conversationId,
        long userId,
        SendAiMessageRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var content = request.MessageContent.Trim();
        if (string.IsNullOrWhiteSpace(content))
            throw new BadRequestException("Message content cannot be empty.");

        var conversation = await dbContext.AiConversations
            .FirstOrDefaultAsync(c => c.ConversationId == conversationId, cancellationToken)
            ?? throw new NotFoundException($"AI conversation with ID {conversationId} was not found.");

        if (conversation.UserId != userId)
            throw new ForbiddenException("You can only send messages in your own AI conversations.");

        // Pass only minimal conversation history to the external AI service.
        var history = await dbContext.AiMessages
            .AsNoTracking()
            .Where(m => m.ConversationId == conversationId)
            .OrderBy(m => m.CreatedAt)
            .ThenBy(m => m.MessageId)
            .Select(m => new AiConversationHistoryItem(m.SenderType, m.MessageContent, m.CreatedAt))
            .ToListAsync(cancellationToken);

        // Call external AI BEFORE persisting so unconfigured (501) or failed calls leave no orphaned user messages.
        var aiResponse = await aiClient.SendMessageAsync(
            userId,
            conversationId,
            content,
            history,
            cancellationToken);

        if (string.IsNullOrWhiteSpace(aiResponse.ReplyMessage))
            throw new BadRequestException("AI service returned an empty response.");

        var now = dateTimeProvider.UnspecifiedUtcNow;
        var assistantTime = now;

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var userMessage = new AiMessage
        {
            ConversationId = conversationId,
            SenderType = MessageSenderType.User,
            MessageContent = content,
            CreatedAt = now
        };

        var assistantMessage = new AiMessage
        {
            ConversationId = conversationId,
            SenderType = MessageSenderType.Assistant,
            MessageContent = aiResponse.ReplyMessage.Trim(),
            CreatedAt = assistantTime
        };

        conversation.UpdatedAt = assistantTime;
        dbContext.AiMessages.AddRange(userMessage, assistantMessage);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new SendAiMessageResponseDto(
            ToDto(userMessage),
            ToDto(assistantMessage),
            aiResponse.SuggestedTasks ?? []);
    }

    public async Task<AcceptAiTasksResultDto> AcceptTasksAsync(
        long conversationId,
        long userId,
        AcceptAiTasksRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var conversation = await dbContext.AiConversations
            .FirstOrDefaultAsync(c => c.ConversationId == conversationId, cancellationToken)
            ?? throw new NotFoundException($"AI conversation with ID {conversationId} was not found.");

        if (conversation.UserId != userId)
            throw new ForbiddenException("You can only accept tasks in your own AI conversations.");

        if (request.Tasks is null || request.Tasks.Count == 0)
            throw new BadRequestException("At least one task is required.");

        if (request.Tasks.Count > MaxAcceptedTasksPerBatch)
            throw new BadRequestException($"Cannot accept more than {MaxAcceptedTasksPerBatch} tasks in a single batch.");

        // Validate every item before writing anything.
        ValidateAcceptedTasksBatch(request.Tasks);

        var existingParentIds = request.Tasks
            .Where(t => t.ExistingParentTaskId.HasValue)
            .Select(t => t.ExistingParentTaskId!.Value)
            .Distinct()
            .ToList();

        if (existingParentIds.Count > 0)
        {
            var foundParents = await dbContext.Tasks
                .AsNoTracking()
                .Where(t => existingParentIds.Contains(t.TaskId))
                .Select(t => new { t.TaskId, t.StudentId })
                .ToListAsync(cancellationToken);

            var foundMap = foundParents.ToDictionary(p => p.TaskId, p => p.StudentId);
            foreach (var parentId in existingParentIds)
            {
                if (!foundMap.TryGetValue(parentId, out var ownerId))
                    throw new NotFoundException($"Parent task with ID {parentId} was not found.");

                if (ownerId != userId)
                    throw new ForbiddenException("Parent task must belong to you.");
            }
        }

        var now = dateTimeProvider.UnspecifiedUtcNow;
        var created = new List<TaskItem>(request.Tasks.Count);
        var childCounts = new int[request.Tasks.Count];

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        for (var i = 0; i < request.Tasks.Count; i++)
        {
            var item = request.Tasks[i];
            var startDate = item.StartDate.HasValue
                ? ProductivityHelpers.ToUnspecified(item.StartDate.Value)
                : (DateTime?)null;
            var dueDate = item.DueDate.HasValue
                ? ProductivityHelpers.ToUnspecified(item.DueDate.Value)
                : (DateTime?)null;

            var entity = new TaskItem
            {
                StudentId = userId,
                Title = item.Title.Trim(),
                Description = string.IsNullOrWhiteSpace(item.Description) ? null : item.Description.Trim(),
                SourceType = TaskSourceType.AI,
                Priority = item.Priority,
                Status = DomainTaskStatus.Pending,
                StartDate = startDate,
                DueDate = dueDate,
                EstimatedDuration = item.EstimatedDuration,
                CreatedAt = now,
                CompletedAt = null,
                UpdatedAt = now
            };

            if (item.ExistingParentTaskId.HasValue)
            {
                entity.ParentTaskId = item.ExistingParentTaskId.Value;
            }
            else if (item.ParentIndex.HasValue)
            {
                entity.ParentTask = created[item.ParentIndex.Value];
                childCounts[item.ParentIndex.Value]++;
            }

            created.Add(entity);
            dbContext.Tasks.Add(entity);
        }

        conversation.UpdatedAt = now;
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var dtos = created
            .Select((entity, idx) => ProductivityHelpers.ToDto(entity, childCounts[idx]))
            .ToList();

        return new AcceptAiTasksResultDto(dtos.Count, dtos);
    }

    internal static void ValidateAcceptedTasksBatch(IReadOnlyList<AcceptAiTaskItemDto> tasks)
    {
        for (var i = 0; i < tasks.Count; i++)
        {
            var item = tasks[i];
            if (string.IsNullOrWhiteSpace(item.Title))
                throw new BadRequestException($"Task at index {i}: title is required.");

            if (!Enum.IsDefined(item.Priority))
                throw new BadRequestException($"Task at index {i}: invalid priority.");

            if (item.EstimatedDuration is <= 0)
                throw new BadRequestException($"Task at index {i}: estimated duration must be greater than zero.");

            var start = item.StartDate.HasValue
                ? ProductivityHelpers.ToUnspecified(item.StartDate.Value)
                : (DateTime?)null;
            var due = item.DueDate.HasValue
                ? ProductivityHelpers.ToUnspecified(item.DueDate.Value)
                : (DateTime?)null;

            if (start.HasValue && due.HasValue && due.Value < start.Value)
                throw new BadRequestException($"Task at index {i}: due date must not precede start date.");

            if (item.ExistingParentTaskId.HasValue && item.ParentIndex.HasValue)
            {
                throw new BadRequestException(
                    $"Task at index {i}: cannot specify both existingParentTaskId and parentIndex.");
            }

            if (item.ParentIndex.HasValue && (item.ParentIndex.Value < 0 || item.ParentIndex.Value >= i))
            {
                throw new BadRequestException(
                    $"Task at index {i}: parentIndex must reference an earlier task in the batch (0..{i - 1}).");
            }
        }
    }

    private static AiConversationDto ToDto(AiConversation c, int messageCount) => new(
        c.ConversationId,
        c.UserId,
        c.Title,
        messageCount,
        c.CreatedAt,
        c.UpdatedAt);

    private static AiMessageDto ToDto(AiMessage m) => new(
        m.MessageId,
        m.ConversationId,
        m.SenderType,
        m.MessageContent,
        m.CreatedAt);
}
