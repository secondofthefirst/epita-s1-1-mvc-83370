namespace Library.Domain
{
    public class Loan
    {
        public int Id { get; set; }
        public DateTime LoanDate { get; set; } = DateTime.UtcNow;
        public DateTime DueDate { get; set; }
        public DateTime? ReturnedDate { get; set; }

        // FK to Member
        public int MemberId { get; set; }
        public Member? Member { get; set; }
        
        // FK to Book
        public int BookId { get; set; }
        public Book? Book { get; set; }
    }
}