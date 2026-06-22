using Newtonsoft.Json;

namespace AsanaInterface.Models
{
    /// <summary>
    /// Model used to hold the details of a task
    /// </summary>
    public class TaskItem
    {
        [JsonProperty("data")]
        public TaskCustomFields TaskData { get; set; }
    }
}
