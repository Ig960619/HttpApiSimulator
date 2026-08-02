using System;
using System.Collections.Generic;
using System.Linq;
using HttpApiSimulator.Models;

namespace HttpApiSimulator.Repositories
{
    public class UserRepository
    {
        private readonly List<User> _users;
        private int _nextId;

        public UserRepository()
        {
            _users = new List<User>
            {
                new User
                {
                    Id = 1,
                    Name = "Иван Иванов",
                    Email = "ivan@example.com",
                    Role = "Admin",
                    CreatedAt = DateTime.Now.AddDays(-30)
                },
                new User
                {
                    Id = 2,
                    Name = "Мария Петрова",
                    Email = "maria@example.com",
                    Role = "User",
                    CreatedAt = DateTime.Now.AddDays(-20)
                },
                new User
                {
                    Id = 3,
                    Name = "Алексей Сидоров",
                    Email = "alexey@example.com",
                    Role = "Moderator",
                    CreatedAt = DateTime.Now.AddDays(-15)
                },
                new User
                {
                    Id = 4,
                    Name = "Елена Смирнова",
                    Email = "elena@example.com",
                    Role = "User",
                    CreatedAt = DateTime.Now.AddDays(-10)
                },
                new User
                {
                    Id = 5,
                    Name = "Дмитрий Козлов",
                    Email = "dmitry@example.com",
                    Role = "User",
                    CreatedAt = DateTime.Now.AddDays(-5)
                }
            };

            _nextId = 6;
        }

        public List<User> GetAll()
        {
            return _users.ToList();
        }

        public User GetById(int id)
        {
            return _users.FirstOrDefault(u => u.Id == id);
        }

        public User Create(User user)
        {
            user.Id = _nextId++;
            user.CreatedAt = DateTime.Now;
            _users.Add(user);
            return user;
        }

        public User Update(int id, User user)
        {
            var existingUser = _users.FirstOrDefault(u => u.Id == id);
            if (existingUser == null)
                return null;

            existingUser.Name = user.Name;
            existingUser.Email = user.Email;
            existingUser.Role = user.Role;
            // CreatedAt не обновляется

            return existingUser;
        }

        public bool Delete(int id)
        {
            var user = _users.FirstOrDefault(u => u.Id == id);
            if (user == null)
                return false;

            _users.Remove(user);
            return true;
        }
    }
}
