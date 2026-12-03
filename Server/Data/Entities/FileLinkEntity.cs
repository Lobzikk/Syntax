namespace Server.Data.Entities
{
    /// <summary>
    /// Undirected links, FileAId always less than FileBId
    /// </summary>
    public class FileLinkEntity
    {
        public int FileAId { get; set; }
        public FileEntity FileA { get; set; } = null!;

        public int FileBId { get; set; }
        public FileEntity FileB { get; set; } = null!;
        private FileLinkEntity() { }   // for EF Core

        public FileLinkEntity(int first, int second)
        {
            if (first == second)
                throw new ArgumentException("A file cannot link to itself.");

            FileAId = Math.Min(first, second);
            FileBId = Math.Max(first, second);
        }
    }
}
