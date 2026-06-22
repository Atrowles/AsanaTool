using Newtonsoft.Json;

namespace AsanaInterface.Models
{
    public class CustomFieldUpdateData
    {
        [JsonProperty("data")]
        public CustomFieldUpdateItem CustomField { get; set; }
    }
}
