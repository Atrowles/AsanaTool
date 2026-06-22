using Newtonsoft.Json;


namespace AsanaInterface.Models
{

    /// <summary>
    /// Model used to hold a generic Error Item
    /// </summary>
    public class ErrorItem
    {
        [JsonProperty("message")]
        public string Message { get; set; }
        [JsonProperty("help")]
        public string Help { get; set; }
    }
}
