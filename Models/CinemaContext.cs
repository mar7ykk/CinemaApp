using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Data.Entity;
using CinemaApp.Models;

namespace CinemaApp.Models
{
    public class CinemaContext : DbContext
    {
        // Конструктор, який передає назву підключення до бази даних
        public CinemaContext() : base("CinemaDBConnection")
        {
            Database.SetInitializer<CinemaContext>(null);
        }

        // Набори даних (відповідають таблицям у базі даних)
        public DbSet<User> Users { get; set; }
        public DbSet<Movie> Movies { get; set; }
        public DbSet<Ticket> Tickets { get; set; }
        public DbSet<Seat> Seats { get; set; }
        public DbSet<Session> Sessions { get; set; }
        public DbSet<Admin> Admins { get; set; }
        public DbSet<Hall> Halls { get; set; }
    }
}