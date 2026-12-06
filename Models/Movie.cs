using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace CinemaApp.Models
{
    public class Movie
    {
        public int Id { get; set; }        // Первинний ключ для БД
        public string Title { get; set; }   // Назва фільму
        public int Duration { get; set; }   // Тривалість у хвилинах
        public string Genre { get; set; }   // Жанр
    }
}