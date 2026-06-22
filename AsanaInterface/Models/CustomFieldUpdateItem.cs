using Newtonsoft.Json;

namespace AsanaInterface.Models
{
    public class CustomFieldUpdateItem
    {
        [JsonProperty("name")]
        public string Name { get; set; }
        [JsonProperty("enabled")]
        public bool Enabled { get; set; }
        [JsonProperty("color")]
        public string Color { get; set; }
    }
}
