using Newtonsoft.Json;


namespace AsanaInterface.Models
{
    /// <summary>
    /// Model used to hold a generic Asana return type
    /// </summary>
    public class DataItem
    {
        [JsonProperty("gid")]
        public string Id { get; set; }
        [JsonProperty("name")]
        public string Name { get; set; }
        [JsonProperty("resource_type")]
        public string ResourceType { get; set; }
    }
}
