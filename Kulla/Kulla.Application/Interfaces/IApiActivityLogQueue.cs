using Kulla.Application.DTOs.General;

namespace Kulla.Application.Interfaces;

public interface IApiActivityLogQueue
{
    bool TryEnqueue(ApiActivityLogEntry entry);
}
