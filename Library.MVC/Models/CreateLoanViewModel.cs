using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Library.MVC.ViewModels
{
    public class CreateLoanViewModel
    {
        [Required]
        [Display(Name = "Loan Date")]
        [DataType(DataType.Date)]
        public DateTime LoanDate { get; set; } = DateTime.Today;

        [Required]
        [Display(Name = "Due Date")]
        [DataType(DataType.Date)]
        public DateTime DueDate { get; set; } = DateTime.Today;

        // [Required]
        [Display(Name = "Returned Date")]
        [DataType(DataType.Date)]
        public DateTime? ReturnedDate { get; set; }
        
        [Required]
        [Display(Name = "Member")]
        public int MemberId { get; set; }

        [Required]
        [Display(Name = "Book")]
        public int BookId { get; set; }

        // [Required]
        // [Range(1, 100000)]
        // public int Quantity { get; set; }

        public List<SelectListItem> Members { get; set; } = new();
        public List<SelectListItem> Books { get; set; } = new();
    }
}