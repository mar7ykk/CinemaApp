using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Remoting.Metadata.W3cXsd2001;
using System.Web;

namespace CinemaApp.Models
{
    public class Ticket
    {
        public int Id { get; set; }        // Первинний ключ для БД
        public string Name { get; set; }   // Назва / опис квитка
        public bool IsPaid { get; set; }   // Статус оплати (оплачено чи ні)
        public bool IsCancelled { get; set; }   // Статус оплати (оплачено чи ні)
        public decimal Price { get; set; }     // Ціна
        public int? SessionId { get; set; } // ідентифікатор
        public virtual Session Session { get; set; } //доступ
        public int? SeatId { get; set; }
        public virtual Seat Seat { get; set; }
        public int? UserId { get; set; }
        public virtual User User { get; set; }
    }
}