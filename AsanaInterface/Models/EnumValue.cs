using Newtonsoft.Json;

namespace AsanaInterface.Models
{
    /// <summary>
    /// Model used to hold the enum values linked to a custom field
    /// </summary>
    public class EnumValue
    {
        [JsonProperty("gid")]
        public string Id { get; set; }
        [JsonProperty("name")]
        public string Name { get; set; }

    }
}
