using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace CinemaApp.Models
{
    public class Admin
    {
        public int Id { get; set; }// Первинний ключ для БД
        public string Login { get; set; }// Логін 
        public string Password { get; set; }// Пароль адміністратора
    }
}