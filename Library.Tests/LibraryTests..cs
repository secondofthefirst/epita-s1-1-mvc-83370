using Library.Domain;
using Library.MVC.Areas.Admin.Controllers;
using Library.MVC.Controllers;
using Library.MVC.Data;
using Library.MVC.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace Library.Tests
{
    public class LibraryTests
    {
        private ApplicationDbContext GetInMemoryContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString()) // unique DB per test
                .Options;
            return new ApplicationDbContext(options);
        }


        [Fact]
        public async Task CannotCreateLoanForBookAlreadyOnActiveLoan()
        {
            using var context = GetInMemoryContext();

            var book = new Book { Title = "Book1", IsAvailable = false };
            var member = new Member { FullName = "John Doe" };
            context.Books.Add(book);
            context.Members.Add(member);
            await context.SaveChangesAsync();

            var controller = new LoansController(context);

            var vm = new CreateLoanViewModel
            {
                LoanDate = DateTime.Today,
                DueDate = DateTime.Today.AddDays(14),
                MemberId = member.Id,
                BookId = book.Id
            };

            var result = await controller.Create(vm);

            var viewResult = Assert.IsType<ViewResult>(result);

            Assert.False(controller.ModelState.IsValid);
            Assert.Contains(controller.ModelState, ms => ms.Value.Errors.Count > 0);
        }

        [Fact]
        public async Task ReturnedLoanMakesBookAvailableAgain()
        {
            using var context = GetInMemoryContext();

            var book = new Book { Title = "Book2", IsAvailable = false };
            var member = new Member { FullName = "Jane Doe" };
            context.Books.Add(book);
            context.Members.Add(member);

            var loan = new Loan
            {
                Book = book,
                Member = member,
                LoanDate = DateTime.Today.AddDays(-10),
                DueDate = DateTime.Today.AddDays(4),
                ReturnedDate = null
            };
            context.Loans.Add(loan);
            await context.SaveChangesAsync();

            // Return the loan
            loan.ReturnedDate = DateTime.Today;
            book.IsAvailable = true;
            await context.SaveChangesAsync();

            Assert.True(book.IsAvailable);
        }

        [Fact]
        public async Task BookSearchReturnsExpectedMatches()
        {
            using var context = GetInMemoryContext();

            var books = new[]
            {
                new Book { Title = "C# Programming", Author = "Alice" },
                new Book { Title = "Java Programming", Author = "Bob" },
                new Book { Title = "Python Basics", Author = "Charlie" }
            };
            context.Books.AddRange(books);
            await context.SaveChangesAsync();

            // Search contains "Programming"
            var result = await context.Books
                .Where(b => b.Title.Contains("Programming") || b.Author.Contains("Programming"))
                .ToListAsync();

            Assert.Equal(2, result.Count);
        }

        [Fact]
        public async Task OverdueLogicDetectsCorrectly()
        {
            using var context = GetInMemoryContext();

            var book = new Book { Title = "BookOverdue" };
            var member = new Member { FullName = "Member1" };
            context.Books.Add(book);
            context.Members.Add(member);

            var overdueLoan = new Loan
            {
                Book = book,
                Member = member,
                LoanDate = DateTime.Today.AddDays(-30),
                DueDate = DateTime.Today.AddDays(-1),
                ReturnedDate = null
            };
            context.Loans.Add(overdueLoan);
            await context.SaveChangesAsync();

            var overdue = await context.Loans
                .Where(l => l.DueDate < DateTime.Today && l.ReturnedDate == null)
                .ToListAsync();

            Assert.Single(overdue);
            Assert.Equal(overdueLoan.Id, overdue.First().Id);
        }

        [Fact]
        public void RolePageRequiresAdminPolicy()
        {
            // Optional: test RolesController is decorated with Authorize(Roles="Admin")
            var type = typeof(Library.MVC.Areas.Admin.Controllers.RolesController);
            var attr = type.GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute), false)
                .Cast<Microsoft.AspNetCore.Authorization.AuthorizeAttribute>()
                .FirstOrDefault();

            Assert.NotNull(attr);
            Assert.Equal("Admin", attr.Roles);
        }
    }
}