using Newtonsoft.Json;

namespace AsanaInterface.Models
{
    /// <summary>
    /// Model used to hold the base data of a custom field
    /// </summary>
    public class CustomField
    {
        [JsonProperty("gid")]
        public string Id { get; set; }
        [JsonProperty("name")]
        public string Name { get; set; }
        [JsonProperty("display_value")]
        public string DisplayValue { get; set; }
        [JsonProperty("enum_value")]
        public EnumValue EnumValue { get; set; }
    
    }
}
