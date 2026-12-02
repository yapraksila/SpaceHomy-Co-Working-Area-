using System;
using System.Linq;
using System.Collections.Generic;
using ourwebpage.Models;

namespace ourwebpage.Services
{
    public class NotificationService : INotificationService
    {
        // Get user notifications
        public IEnumerable<Notification> GetByRoleId(int roleId)
        {
            using (var db = new ApplicationDbContext())
            {
                return db.Notifications
                    .Where(n => n.RoleId == roleId)
                    .OrderByDescending(n => n.Date)
                    .ThenByDescending(n => n.Time)
                    .ToList();
            }
        }

        // Create notification
        public void CreateNotification(int roleId,
            string title, string message)
        {
            using (var db = new ApplicationDbContext())
            {
                var notification = new Notification
                {
                    RoleId = roleId,
                    Title = title,
                    Message = message,
                    Date = DateTime.Today,
                    Time = DateTime.Now.TimeOfDay,
                    Status = "Unread"
                };

                db.Notifications.Add(notification);
                db.SaveChanges();
            }
        }

        // Mark notification as read
        public void MarkAsRead(int notificationId)
        {
            using (var db = new ApplicationDbContext())
            {
                var notification =
                    db.Notifications.Find(notificationId);

                if (notification != null)
                {
                    notification.Status = "Read";
                    db.SaveChanges();
                }
            }
        }
    }
}