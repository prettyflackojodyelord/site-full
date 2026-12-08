namespace Znanie.Data;

public class BookCoverFile
{
    public string BookId { get; set; } = "";
    public string MediaType { get; set; } = "";
    public byte[] Data { get; set; } = [];
}
