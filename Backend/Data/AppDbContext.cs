using Backend.Models;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;


namespace Backend.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options) { }

        public DbSet<ProjectCategory> ProjectCategories { get; set; } = null!;
        public DbSet<Project> Projects { get; set; } = null!;
        public DbSet<Review> Reviews { get; set; } = null!;
        public DbSet<ContactRequest> ContactRequests { get; set; } = null!;
        public DbSet<Admin> Admins { get; set; } = null!;
        public DbSet<ProjectImage> ProjectImages { get; set; }


    }
}
