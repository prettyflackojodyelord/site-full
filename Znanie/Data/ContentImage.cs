namespace Znanie.Data;

public class ContentImage
{
    public int ContentItemId { get; set; }
    public string MediaType { get; set; } = "";
    public byte[] Data { get; set; } = [];
}
