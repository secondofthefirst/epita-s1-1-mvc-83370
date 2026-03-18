using Library.Domain;
using Library.MVC.Data;
using Library.MVC.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NuGet.Protocol;

namespace Library.MVC.Controllers
{
    public class LoansController : Controller
    {
        private readonly ApplicationDbContext _context;

        public LoansController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Loans
        public async Task<IActionResult> Index()
        {
            var Loans = await _context.Loans
                .Include(i => i.Member)
                .Include(i => i.Book)
                .OrderByDescending(i => i.DueDate)
                .ToListAsync();

            return View(Loans);
        }

        // GET: Loans/Create
        public async Task<IActionResult> Create()
        {
            var vm = new CreateLoanViewModel
            {
                LoanDate = DateTime.Today,
                Members = await _context.Members
                    .OrderBy(c => c.FullName)
                    .Select(c => new SelectListItem
                    {
                        Value = c.Id.ToString(),
                        Text = c.FullName
                    })
                    .ToListAsync(),

                Books = await _context.Books
                    .OrderBy(p => p.Title)
                    .Select(p => new SelectListItem
                    {
                        Value = p.Id.ToString(),
                        Text = $"{p.Title} ({p.Author:C})"
                    })
                    .ToListAsync()
            };

            return View(vm);
        }

        // POST: Loans/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateLoanViewModel vm)
        {
            // Repopulate dropdowns if validation fails
            async Task LoadListsAsync()
            {
                vm.Members = await _context.Members
                    .OrderBy(c => c.FullName)
                    .Select(c => new SelectListItem
                    {
                        Value = c.Id.ToString(),
                        Text = c.FullName
                    })
                    .ToListAsync();

                vm.Books = await _context.Books
                    .OrderBy(p => p.Title)
                    .Select(p => new SelectListItem
                    {
                        Value = p.Id.ToString(),
                        Text = $"{p.Title} ({p.Author:C})"
                    })
                    .ToListAsync();
            }

            if (!ModelState.IsValid)
            {
                await LoadListsAsync();
                return View(vm);
            }

            // Check that the member exists
            var customerExists = await _context.Members
                .AnyAsync(c => c.Id == vm.MemberId);

            if (!customerExists)
            {
                ModelState.AddModelError(nameof(vm.MemberId), "Selected customer does not exist.");
                await LoadListsAsync();
                return View(vm);
            }

            // Check that the book exists
            var book = await _context.Books
                .FirstOrDefaultAsync(p => p.Id == vm.BookId);

            if (book == null)
            {
                ModelState.AddModelError(nameof(vm.BookId), "Selected book does not exist.");
                await LoadListsAsync();
                return View(vm);
            }

            // 🔹 Check availability before adding
            if (!book.IsAvailable)
            {
                ModelState.AddModelError(nameof(vm.BookId), "This book is currently not available.");
                await LoadListsAsync();
                return View(vm);
            }

            // Create the loan
            var loan = new Loan
            {
                LoanDate = vm.LoanDate,
                DueDate = vm.DueDate,
                ReturnedDate = vm.ReturnedDate,
                MemberId = vm.MemberId,
                BookId = vm.BookId,
            };

            _context.Loans.Add(loan);
            await _context.SaveChangesAsync();

            // Update availability
            await CalculateAvailability(book);

            return RedirectToAction(nameof(Details), new { id = loan.Id });
        }

        // GET: Loans/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var loan = await _context.Loans
                .Include(i => i.Member)
                .Include(i => i.Book)
                .FirstOrDefaultAsync(i => i.Id == id);

            if (loan == null)
            {
                return NotFound();
            }

            return View(loan);
        }

        // GET: Loans/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var loan = await _context.Loans
                .Include(i => i.Member)
                .Include(i => i.Book)
                .FirstOrDefaultAsync(i => i.Id == id);

            if (loan == null)
            {
                return NotFound();
            }

            loan.ReturnedDate = DateTime.UtcNow;

            return View(loan);
        }

        // POST: Loans/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("ReturnedDate,DueDate")] Loan loanVm)
        {
            var loan = await _context.Loans.FindAsync(id);

            if (loan == null)
                return NotFound();

            // Update only editable fields
            loan.ReturnedDate = loanVm.ReturnedDate;
            loan.DueDate = loanVm.DueDate;

            if (ModelState.IsValid)
            {
                try
                {
                    await _context.SaveChangesAsync();

                    var book = await _context.Books.FindAsync(loan.BookId);
                    if (book != null)
                        await CalculateAvailability(book);
                }
                catch (DbUpdateConcurrencyException)
                {
                    throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(loan);
        }


        private async Task CalculateAvailability(Book book)
        {
            if (book == null) return;

            // Check if any active loan exists for this book
            bool isLoanedOut = await _context.Loans
                .AnyAsync(l => l.BookId == book.Id && l.ReturnedDate == null);

            book.IsAvailable = !isLoanedOut;

            _context.Books.Update(book);
            await _context.SaveChangesAsync();
        }
    }
}