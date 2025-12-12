using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ManagerStudentAdmin.Models
{
    public class Notification
    {
        [Key]
public int NotificationId { get; set; }

    [Required]
   public string Title { get; set; } = string.Empty;

        [Required]
        public string Message { get; set; } = string.Empty;

     public string? Link { get; set; }

        [Required]
        public string Type { get; set; } = "Info"; // Info, Success, Warning, Error

        public bool IsRead { get; set; } = false;

        public DateTime CreatedDate { get; set; } = DateTime.Now;

 // File đính kèm (nếu có)
        public string? AttachmentPath { get; set; }
        public string? AttachmentName { get; set; }

        // User nhận thông báo
        [Required]
        public string UserId { get; set; } = string.Empty;

        [ForeignKey("UserId")]
        public virtual ApplicationUser? User { get; set; }

      // User gửi thông báo (optional)
        public string? SenderUserId { get; set; }

        [ForeignKey("SenderUserId")]
        public virtual ApplicationUser? Sender { get; set; }
    }
}
