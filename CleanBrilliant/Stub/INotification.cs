using CleanBrilliant.Domain.BoundaryInterface;
 
namespace CleanBrilliant.Stub
{
    public interface INotification
    {
        Task<NotificationResponseDTO> PostEvent(NotificationEventDTO notificationEvent);
        Task<List<NotificationDTO>> GetNotifications(int userId, int page, int pageSize);
    }
}