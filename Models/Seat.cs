using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace CinemaApp.Models
{
    public class Seat
    {
        public int Id { get; set; }          // Первинний ключ для БД
        public int Row { get; set; }         // Ряд
        public int Number { get; set; }      //Номер місця
        public int? HallId { get; set; }
        public virtual Hall Hall { get; set; }
    }
}