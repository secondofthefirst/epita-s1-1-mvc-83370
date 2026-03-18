using Bogus;
using Library.Domain;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Library.MVC.Data
{
    public static class DataSeeder
    {
        public static async Task SeedAsync(ApplicationDbContext context)
        {
            if (context.Books.Any() || context.Members.Any() || context.Loans.Any())
            {
                // Already seeded
                return;
            }

            var random = new Random();

            // 1️⃣ Seed Books
            var bookFaker = new Faker<Book>()
                .RuleFor(b => b.Title, f => f.Lorem.Sentence(3, 5))
                .RuleFor(b => b.Author, f => f.Name.FullName())
                .RuleFor(b => b.Category, f => f.Commerce.Categories(1)[0])
                .RuleFor(b => b.Isbn, f => f.Random.Replace("###-#-##-######-#"))
                .RuleFor(b => b.IsAvailable, true);

            var books = bookFaker.Generate(20);
            await context.Books.AddRangeAsync(books);

            // 2️⃣ Seed Members
            var memberFaker = new Faker<Member>()
                .RuleFor(m => m.FullName, f => f.Name.FullName())
                .RuleFor(m => m.Email, f => f.Internet.Email());

            var members = memberFaker.Generate(10);
            await context.Members.AddRangeAsync(members);

            await context.SaveChangesAsync();

            // 3️⃣ Seed Loans
            var loanFaker = new Faker<Loan>()
                .RuleFor(l => l.LoanDate, f => f.Date.Past(1))
                .RuleFor(l => l.DueDate, (f, l) => l.LoanDate.AddDays(14))
                .RuleFor(l => l.MemberId, f => f.PickRandom(members).Id)
                .RuleFor(l => l.BookId, f => f.PickRandom(books).Id)
                .RuleFor(l => l.ReturnedDate, (f, l) =>
                {
                    var chance = f.Random.Int(0, 2);
                    if (chance == 0) return null; // active loan
                    if (chance == 1) return l.LoanDate.AddDays(f.Random.Int(1, 30)); // returned
                    return null; // leave overdue loans without returned date
                });

            var loans = loanFaker.Generate(15);

            // Update book availability based on loans
            foreach (var loan in loans)
            {
                if (loan.ReturnedDate == null)
                {
                    var book = books.First(b => b.Id == loan.BookId);
                    book.IsAvailable = false;
                }
            }

            await context.Loans.AddRangeAsync(loans);
            await context.SaveChangesAsync();
        }
    }
}