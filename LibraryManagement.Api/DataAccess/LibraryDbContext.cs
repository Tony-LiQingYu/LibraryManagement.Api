using LibraryManagement.Api.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Api.DataAccess;

public class LibraryDbContext: IdentityDbContext<ApplicationUser>
{
    public LibraryDbContext(DbContextOptions<LibraryDbContext> options): base(options)
    {
        
    }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Author> Authors => Set<Author>();
    public DbSet<Book> Books => Set<Book>();
    public DbSet<Member> Members => Set<Member>();
    public DbSet<Loan> Loans => Set<Loan>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<Book>().HasIndex(b => b.Title);
        builder.Entity<Member>().HasOne<ApplicationUser>().WithOne().HasForeignKey<Member>(m => m.UserId);

        builder.Entity<IdentityRole>().HasData(
            new IdentityRole { Id = "7c030d16-cb7f-4d2b-bd50-cd5d93b241d2", Name = Entities.Roles.Librarian, NormalizedName = Entities.Roles.Librarian.ToUpper(), ConcurrencyStamp = "bb5740cf-f4ac-4248-90ea-45f48dc6855e" },
            new IdentityRole { Id = "11893df4-8edc-49f4-8ec8-5ff2488caad8", Name = Entities.Roles.Member, NormalizedName = Entities.Roles.Member.ToUpper(), ConcurrencyStamp = "f3b2c5e4-1c5e-4b2b-8c5e-4b2c5e4b2c5" }
        );
    }
}
