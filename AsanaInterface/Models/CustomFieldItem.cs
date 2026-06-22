using Newtonsoft.Json;

namespace AsanaInterface.Models
{
    /// <summary>
    /// Model used to hold the options of a singular custom field
    /// </summary>
    public class CustomFieldItem
    {
        [JsonProperty("data")]
        public EnumOptions EnumItems { get; set; }
    }
}
