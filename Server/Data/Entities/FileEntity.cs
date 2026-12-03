namespace Server.Data.Entities
{
    public class FileEntity
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Path { get; set; } = string.Empty;
        public string FullPath
        {
            get
            {
                return Path + Name;
            }
        }
        private FileEntity() { }
        public long Size { get; set; }
        public string StoragePath { get; set; } = string.Empty;
        public List<TagEntity> Tags { get; set; } = [];
        public List<FileLinkEntity> LinksAsA { get; set; } = [];
        public List<FileLinkEntity> LinksAsB { get; set; } = [];

    }
}
