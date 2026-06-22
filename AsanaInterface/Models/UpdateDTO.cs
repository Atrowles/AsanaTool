namespace AsanaInterface.Models
{

    /// <summary>
    /// Model used to hold the update details of a task
    /// </summary>
    public class UpdateDTO
    {
        public string TaskId { get; set; }
        public string Gid { get; set; }
        public string NewValue { get; set; }
        public string FieldType { get; set; }
    }
}
