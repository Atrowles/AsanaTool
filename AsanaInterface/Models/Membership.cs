using Newtonsoft.Json;

namespace AsanaInterface.Models
{
    /// <summary>
    /// Model used to hold the details of a membership
    /// </summary>
    public class Membership
    {
        [JsonProperty("project")]
        public Project Project { get; set; }
        [JsonProperty("section")]
        public DataItem Section { get; set; }
    }
}
