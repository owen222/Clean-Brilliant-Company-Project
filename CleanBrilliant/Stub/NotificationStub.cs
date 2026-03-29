namespace CleanBrilliant.Stub
{
    public class NotificationStub : INotification
    {
        public Task<NotificationResponseDTO> PostEvent(NotificationEventDTO notificationEvent)
        {
            Console.WriteLine($"[NotificationStub] PostEvent called - EventType: {notificationEvent.EventType}, UserId: {notificationEvent.UserId}, Message: {notificationEvent.Message}");

            return Task.FromResult(new NotificationResponseDTO
            {
                Success = true,
                Message = $"[Stub] Event '{notificationEvent.EventType}' posted successfully."
            });
        }

        public Task<List<NotificationDTO>> GetNotifications(int userId, int page, int pageSize)
        {
            Console.WriteLine($"[NotificationStub] GetNotifications called - UserId: {userId}, Page: {page}, PageSize: {pageSize}");

            return Task.FromResult(new List<NotificationDTO>
            {
                new NotificationDTO
                {
                    NotificationId = 1,
                    UserId         = userId,
                    EventType      = "LOW_STOCK",
                    Message        = "[Stub] This is a simulated low stock notification.",
                    IsRead         = false,
                    CreatedAt      = DateTime.UtcNow
                },
                new NotificationDTO
                {
                    NotificationId = 2,
                    UserId         = userId,
                    EventType      = "EXPIRING_SOON",
                    Message        = "[Stub] This is a simulated expiring soon notification.",
                    IsRead         = false,
                    CreatedAt      = DateTime.UtcNow
                }
            });
        }
    }
}