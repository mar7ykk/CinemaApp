using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace CinemaApp.Models
{
    public class Session
    {
        public int Id { get; set; }          // Первинний ключ для БД
        public string StartTime { get; set; } // Час початку
        public string EndTime { get; set; }   // Час закінчення
        public DateTime Date { get; set; }    // Дата сеансу
        public int? MovieId { get; set; }
        public virtual Movie Movie { get; set; }
        public int? HallId { get; set; }
        public virtual Hall Hall { get; set; }
    }
}