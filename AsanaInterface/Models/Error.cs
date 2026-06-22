using System.Collections.Generic;
using Newtonsoft.Json;


namespace AsanaInterface.Models
{
    /// <summary>
    /// Model used to hold a generic Error return type
    /// </summary>
    public class Error
    {
        [JsonProperty("errors")]
        public List<ErrorItem> Message { get; set; }
    }
}
