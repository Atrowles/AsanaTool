using Newtonsoft.Json;


namespace AsanaInterface.Models
{
    public class NextPage
    {
        [JsonProperty("offset")]
        public string Offset { get; set; }
    }
}